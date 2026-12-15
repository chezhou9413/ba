using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using RimUnity;
using RimUnity.Assets;

namespace BANWlLib.mainUI.Gaka;

//加载页准备各场次的只读资源，抽取时只实例化本次会播放的镜头。
internal static class GachaAssets
{
    internal static readonly Dictionary<string, (GameObject Template, GachaMotion Motion)> Stages = new();
    internal static readonly Dictionary<string, AudioClip> Sounds = new();
    internal static Shader Display { get; private set; }
    internal static GameObject Stroke { get; private set; }
    internal static GachaSignature.Settings Signature { get; private set; }

    //按抽卡目录清单预载模型、材质、时间轴和声音，并把贴图上传到显存。
    internal static void Load()
    {
        string directory = GachaDirector.Directory;
        using var catalog = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(directory, "catalog.json")));
        foreach (var asset in catalog.RootElement.GetProperty("assets").EnumerateArray())
        {
            string path = asset.GetProperty("path").GetString();
            switch (asset.GetProperty("type").GetString())
            {
                case "Texture2D":
                    var texture = AssetLoader.LoadDirectory<Texture2D>(directory, path);
                    if (!texture.NativeTexture.EnsureResident())
                        throw new InvalidOperationException("抽卡纹理上传失败：" + path);
                    break;
                case "AudioClip":
                    Sounds.Add(asset.GetProperty("name").GetString(), AssetLoader.LoadDirectory<AudioClip>(directory, path));
                    break;
                case "Prefab" when path.StartsWith("Stage/", StringComparison.Ordinal):
                    string name = path["Stage/".Length..];
                    var template = AssetLoader.LoadDirectory<GameObject>(directory, path);
                    Stages.Add(name, (template, GachaMotion.Read(directory, name)));
                    break;
            }
        }
        Display = AssetLoader.LoadDirectory<Shader>(directory, "Display");
        Stroke = AssetLoader.LoadDirectory<GameObject>(directory, "Stroke");
        Signature = JsonSerializer.Deserialize<GachaSignature.Settings>(
            File.ReadAllBytes(Path.Combine(directory, "Motion", "Signature.json")),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            ?? throw new InvalidDataException("抽卡签名参数为空。");
        PrepareSkinShaders();
    }

    //RimUnity 的蒙皮程序按原生着色器缓存，普通预制体加载只编译未蒙皮的版本。
    private static void PrepareSkinShaders()
    {
        var variants = typeof(SkinnedMeshRenderer).Assembly.GetType("RimUnity.Rendering.SkinnedShaderVariants", true);
        var method = variants.GetMethod("Get", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingMethodException(variants.FullName, "Get");
        var prepare = method.CreateDelegate<Func<Waylith.Rendering.Shader, Shader>>();
        var seen = new HashSet<Waylith.Rendering.Shader>();
        foreach (var stage in Stages.Values)
        foreach (var renderer in stage.Template.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        foreach (var material in renderer.sharedMaterials)
        for (int i = 0; i < material.passCount; i++)
        {
            var shader = material.GetNativePass(i).Shader;
            if (seen.Add(shader)) prepare(shader);
        }
    }

    //跨地图重建界面时释放动画数据，模板和着色器由 RimUnity 管理。
    internal static void Clear()
    {
        Stages.Clear();
        Sounds.Clear();
        Display = null;
        Stroke = null;
        Signature = null;
    }
}
