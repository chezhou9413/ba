using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.mainUI.Images
{
    //普通图片按可见性加载，虚拟列表分帧加载，装备和物品框在启用时绑定。
    internal enum BAUIImageLoadMode { Visible, Pooled, Immediate }

    //让单个 Image 的可见性控制图片引用，滚动出视口或关闭页面即归还资源。
    public sealed class BAUIImageBinding : MonoBehaviour
    {
        private Image target;
        private string path;
        private BAUIImageEntry entry;
        private Vector4 spriteBorder;
        private Sprite slicedSprite;
        private ScrollRect[] scrolls;
        private CanvasGroup[] groups;
        private Canvas[] canvases;
        private readonly Vector3[] corners = new Vector3[4];
        private float nextCheck;
        private int earliestFrame;
        private bool failed;
        private BAUIImageLoadMode mode;

        //替换控件的资源路径，只有按可见性加载的图片需要等待布局。
        internal void Configure(Image image, string resourcePath, BAUIImageLoadMode loadMode, Vector4 border)
        {
            if (target == image && path == resourcePath && mode == loadMode && spriteBorder == border && !failed) return;
            ReleaseImage();
            target = image;
            target.sprite = null;
            path = resourcePath;
            spriteBorder = border;
            mode = loadMode;
            failed = false;
            RefreshParents();
            earliestFrame = Time.frameCount + (mode == BAUIImageLoadMode.Visible ? 1 : 0);
            nextCheck = 0;
            if (mode != BAUIImageLoadMode.Visible && target.isActiveAndEnabled) LoadEnabledImage();
        }

        //恢复显示时安排可见性检查，不立即加载尚未完成布局的列表图片。
        private void OnEnable()
        {
            earliestFrame = Time.frameCount + (mode == BAUIImageLoadMode.Visible ? 1 : 0);
            nextCheck = 0;
            RefreshParents();
            if (mode != BAUIImageLoadMode.Visible && target != null) LoadEnabledImage();
        }

        //随父节点改变更新裁剪和透明度依赖。
        private void OnTransformParentChanged()
        {
            RefreshParents();
            nextCheck = 0;
        }

        //保存可能影响可见性的父控件，避免每次检查重新扫描层级。
        private void RefreshParents()
        {
            if (mode != BAUIImageLoadMode.Visible) return;
            scrolls = GetComponentsInParent<ScrollRect>(true);
            groups = GetComponentsInParent<CanvasGroup>(true);
            canvases = GetComponentsInParent<Canvas>(true);
        }

        //使用真实时间检查显示状态，游戏暂停时仍能释放闲置图片。
        private void LateUpdate()
        {
            if (Time.frameCount <= earliestFrame || Time.realtimeSinceStartup < nextCheck) return;
            if (mode != BAUIImageLoadMode.Visible)
            {
                LoadEnabledImage();
                return;
            }
            nextCheck = Time.realtimeSinceStartup + 0.15f;
            bool visible = IsVisible();
            if (!visible) ReleaseImage();
            else if (entry == null && !failed && !string.IsNullOrWhiteSpace(path))
            {
                entry = BAUIImageCache.Acquire(path);
                failed = entry == null;
                if (entry != null)
                {
                    if (spriteBorder != Vector4.zero)
                    {
                        var original = entry.Sprite;
                        slicedSprite = Sprite.Create(original.texture, original.rect, new Vector2(.5f, .5f),
                            original.pixelsPerUnit, border: spriteBorder);
                    }
                    target.sprite = slicedSprite ?? entry.Sprite;
                }
            }
        }

        //装备立即绑定现有纹理，头像等虚拟列表仍按每帧预算加载。
        private void LoadEnabledImage()
        {
            if (entry == null && !failed && !string.IsNullOrWhiteSpace(path))
            {
                if (mode == BAUIImageLoadMode.Immediate) entry = BAUIImageCache.Acquire(path);
                else if (!BAUIImageCache.TryAcquirePooled(path, out entry))
                {
                    nextCheck = 0;
                    return;
                }
                failed = entry == null;
                if (entry != null) target.sprite = entry.Sprite;
            }
            nextCheck = float.PositiveInfinity;
        }

        //只为启用且与所有滚动视口相交的控件保留图片引用。
        private bool IsVisible()
        {
            if (target == null || !target.isActiveAndEnabled || target.color.a <= 0) return false;
            foreach (Canvas canvas in canvases)
                if (canvas != null && !canvas.enabled) return false;
            foreach (CanvasGroup group in groups)
            {
                if (group == null || !group.isActiveAndEnabled) continue;
                if (group.alpha <= 0) return false;
                if (group.ignoreParentGroups) break;
            }
            target.rectTransform.GetWorldCorners(corners);
            foreach (ScrollRect scroll in scrolls)
            {
                if (scroll == null) continue;
                RectTransform viewport = scroll.viewport != null ? scroll.viewport : scroll.GetComponent<RectTransform>();
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 max = new Vector2(float.MinValue, float.MinValue);
                foreach (Vector3 corner in corners)
                {
                    Vector2 point = viewport.InverseTransformPoint(corner);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
                if (!viewport.rect.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y))) return false;
            }
            return true;
        }

        //控件或页面关闭时归还显示引用。
        private void OnDisable()
        {
            ReleaseImage();
        }

        //控件销毁时归还引用并解除静态跟踪。
        private void OnDestroy()
        {
            ReleaseImage();
            BAUIImageCache.Forget(this);
        }

        //清除资源路径，供全局 UI 重建使用。
        internal void Clear()
        {
            ReleaseImage();
            path = null;
            failed = false;
        }

        //先解除图片控件的对象引用，再允许缓存卸载底层纹理。
        private void ReleaseImage()
        {
            if (entry == null) return;
            if (target != null && target.sprite == (slicedSprite ?? entry.Sprite)) target.sprite = null;
            if (slicedSprite != null)
            {
                Engine.Object.Destroy(slicedSprite);
                slicedSprite = null;
            }
            BAUIImageCache.Release(entry);
            entry = null;
        }
    }
}
