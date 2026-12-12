using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using System;
using System.Collections.Generic;
using System.Linq;
using RimUnity;
using global::UnityEngine.Profiling;
using RimUnity.UI;
using Verse;

namespace BANWlLib.mainUI.Images
{
    //统一管理可见 UI 图片的引用与闲置缓存，所有 Unity 对象操作均在主线程执行。
    public static class BAUIImageCache
    {
        private static readonly Dictionary<string, BAUIImageEntry> entries = new Dictionary<string, BAUIImageEntry>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<BAUIImageBinding> bindings = new HashSet<BAUIImageBinding>();
        private static readonly LinkedList<BAUIImageEntry> idleEntries = new();
        private static long idleBytes;
        private static int loadFrame = -1;
        private static long loadTicks;

        //为图片控件绑定资源路径，控件显示、滚动与关闭时自动管理引用。
        public static void SetImage(Image image, string path) => SetImage(image, path, Vector4.zero);

        //伸缩面板可指定原图的九宫格边距，和普通图片共用底层纹理。
        internal static void SetImage(Image image, string path, Vector4 border, BAUIImageLoadMode mode = BAUIImageLoadMode.Visible)
        {
            if (image == null) return;
            BAUIImageCacheDriver.Ensure();
            BAUIImageBinding binding = image.GetComponent<BAUIImageBinding>() ?? image.gameObject.AddComponent<BAUIImageBinding>();
            bindings.Add(binding);
            binding.Configure(image, path, mode, border);
        }

        //虚拟列表已限定卡片数量，预留行提前加载图片，不再逐张轮询视口。
        internal static void SetPooledImage(Image image, string path) =>
            SetImage(image, path, Vector4.zero, BAUIImageLoadMode.Pooled);

        //装备图标和作为遮罩的物品框要在第一次绘制前取得精灵。
        internal static void SetImmediateImage(Image image, string path) =>
            SetImage(image, path, Vector4.zero, BAUIImageLoadMode.Immediate);

        //普通图片与虚拟列表共享约两毫秒的每帧解码预算，缓存命中和必须立即显示的图不排队。
        internal static bool TryAcquire(string path, string key, bool immediate, out BAUIImageEntry entry)
        {
            if (entries.TryGetValue(key, out entry))
            {
                Retain(entry);
                return true;
            }
            if (loadFrame != Time.frameCount)
            {
                loadFrame = Time.frameCount;
                loadTicks = 0;
            }
            if (!immediate && loadTicks >= System.Diagnostics.Stopwatch.Frequency / 500) return false;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                entry = Load(path, key);
                entries.Add(key, entry);
                Retain(entry);
            }
            catch (Exception ex)
            {
                entry = null;
                Log.Error("[BA UI图片] 加载失败：" + path + "\n" + ex);
            }
            loadTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
            return true;
        }

        //优先读取专用 AB，缺包或未收录时读取散图，再查询原版共享贴图。
        private static BAUIImageEntry Load(string path, string key)
        {
            BAUIImageRecord record = BAUIImageCatalog.Find(key);
            Texture2D texture = null;
            string bundle = null;
            bool borrowed = false;
            if (record != null && !record.Shared)
            {
                texture = BAUIImageBundles.Load(record);
                if (texture != null) bundle = record.Bundle;
            }
            string nativePath = BAUIImagePath.NativePath(key);
            //共享图标先交给原版查找，避免同一张技能或物品贴图出现两份内存副本。
            if (texture == null && nativePath != null)
            {
                var nativeTexture = ContentFinder<global::UnityEngine.Texture2D>.Get(nativePath, false);
                texture = nativeTexture != null ? Texture2D.FromNative(nativeTexture.CoreTexture) : null;
                borrowed = texture != null;
            }
            if (texture == null)
            {
                string file = BAUIImagePath.FindLoose(path, key);
                if (file != null) texture = BAUILooseTextureReader.Read(file);
            }
            if (texture == null) throw new System.IO.FileNotFoundException("AB 与散图均未找到图片", path);
            try
            {
                return new BAUIImageEntry
                {
                    Key = key, Texture = texture, Bundle = bundle, Borrowed = borrowed,
                    Transient = record?.Transient == true || key.IndexOf("/ManuaUI/Live/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        key.IndexOf("/ManuaUI/Bg/", StringComparison.OrdinalIgnoreCase) >= 0
                        ,
                    Sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f),
                    Bytes = texture.storageSizeBytes
                };
            }
            catch
            {
                if (bundle != null) BAUIImageBundles.Release(bundle, texture);
                else if (!borrowed) Engine.Object.Destroy(texture);
                throw;
            }
        }

        //再次使用时直接取下对应的闲置节点，同一图片的多份引用只计一次内存。
        private static void Retain(BAUIImageEntry entry)
        {
            if (entry.IdleNode?.List != null) RemoveIdle(entry);
            entry.References++;
        }

        //归还最后一份显示引用时，大图立即释放，小图按归还顺序排到队尾。
        internal static void Release(BAUIImageEntry entry)
        {
            if (entry == null) return;
            entry.References--;
            if (entry.References != 0) return;
            if (entry.Transient)
            {
                Evict(entry);
                return;
            }
            entry.LastUse = Time.realtimeSinceStartup;
            entry.IdleNode ??= new LinkedListNode<BAUIImageEntry>(entry);
            idleEntries.AddLast(entry.IdleNode);
            idleBytes += entry.Bytes;
            Trim(false);
        }

        //取用和淘汰都同步扣除闲置内存，节点保留给下次归还复用。
        private static void RemoveIdle(BAUIImageEntry entry)
        {
            idleEntries.Remove(entry.IdleNode);
            idleBytes -= entry.Bytes;
        }

        //队首最早归还，未超限且队首还没过期时无需扫描其余图片。
        public static void Trim(bool allIdle)
        {
            float now = Time.realtimeSinceStartup;
            while (idleEntries.First != null)
            {
                BAUIImageEntry entry = idleEntries.First.Value;
                if (!allIdle && idleBytes <= BAUIImageCatalog.IdleBytes && now - entry.LastUse < BAUIImageCatalog.IdleSeconds) break;
                RemoveIdle(entry);
                Evict(entry);
            }
        }

        //成对释放包装精灵和自有纹理，原版共享纹理只释放包装对象。
        private static void Evict(BAUIImageEntry entry)
        {
            entries.Remove(entry.Key);
            Engine.Object.Destroy(entry.Sprite);
            if (entry.Bundle != null) BAUIImageBundles.Release(entry.Bundle, entry.Texture);
            else if (!entry.Borrowed) Engine.Object.Destroy(entry.Texture);
        }

        //控件销毁时移除跟踪，防止静态集合保留已销毁的界面。
        internal static void Forget(BAUIImageBinding binding)
        {
            bindings.Remove(binding);
        }

        //重建或离开存档时先断开界面引用，再释放全部自有图片和索引。
        public static void Reset()
        {
            foreach (BAUIImageBinding binding in bindings.ToArray())
                if (binding != null) binding.Clear();
            bindings.Clear();
            Trim(true);
            BAUIImageCatalog.Reset();
        }

        //汇总实际已加载的纹理内存，区分可回收缓存与借用的原版图标。
        public static string Describe()
        {
            long active = entries.Values.Where(e => e.References > 0 && !e.Borrowed).Sum(e => e.Bytes);
            long idle = entries.Values.Where(e => e.References == 0 && !e.Borrowed).Sum(e => e.Bytes);
            long shared = entries.Values.Where(e => e.Borrowed).Sum(e => e.Bytes);
            return $"[BA UI内存] 图片 {entries.Count}，显示引用 {entries.Values.Sum(e => e.References)}，专用包 {BAUIImageBundles.Count}\n" +
                $"自有显示纹理 {active / 1048576f:F2} MiB，闲置纹理 {idle / 1048576f:F2} MiB，共享纹理 {shared / 1048576f:F2} MiB\n" +
                $"闲置上限 {BAUIImageCatalog.IdleBytes / 1048576} MiB，闲置期限 {BAUIImageCatalog.IdleSeconds} 秒。共享纹理生命周期由游戏管理。";
        }
    }
}
