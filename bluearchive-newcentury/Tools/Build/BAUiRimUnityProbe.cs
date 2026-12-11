using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using RimUnity.Editor;
using RimUnity.Serialization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

//通过正式导出器检查现有 UI，诊断副产物不进入模组发布目录。
public static class BAUiRimUnityProbe
{
    private const string Mod = "E:/RimModDev/bluearchive-newcentury/bluearchive-newcentury";
    private const string WarehouseCellGuid = "7d8c5f9bf6371df448dbe0576f98b075";
    private static readonly BindingFlags Internal = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly List<object> Results = new List<object>();
    private static readonly List<object> Issues = new List<object>();
    private static readonly Dictionary<string, int> Types = new Dictionary<string, int>();
    private static string output;

    //发布键供游戏加载，源文件通过 Unity GUID 定位。
    private static Dictionary<string, string> ReadExportSources()
    {
        var sources = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in File.ReadLines(Path.Combine(Mod, "Tools/Build/UIExportAssets.txt")))
        {
            string[] row = line.Split('\t');
            if (row.Length != 2) throw new InvalidDataException("UI 导出条目缺少发布键或 GUID：" + line);
            string path = AssetDatabase.GUIDToAssetPath(row[1]);
            if (string.IsNullOrEmpty(path)) throw new FileNotFoundException("Unity 找不到导出资源：" + line);
            sources.Add(row[0], path);
        }
        return sources;
    }

    //将手动保存的仓库物品格和它的贴图导出到模组。
    [MenuItem("碧蓝档案/仓库/导出列表元素到模组")]
    public static void ExportWarehouseItemCell()
    {
        string path = AssetDatabase.GUIDToAssetPath(WarehouseCellGuid);
        var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null && stage.assetPath == path && stage.scene.isDirty)
            throw new InvalidOperationException("请先保存正在编辑的仓库列表元素。");
        var cell = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        PrefabExporter.Export(Mod, new ExportRequest { asset = cell, path = "Prefabs/WarehouseItemCell" });
    }

    //仅刷新主画布的相机绘制变体，其余已完成入口保持原有清单。
    public static void RefreshMain()
    {
        string root = Environment.GetEnvironmentVariable("BA_RIMUNITY_UI_OUTPUT");
        if (string.IsNullOrWhiteSpace(root)) throw new InvalidOperationException("需要 BA_RIMUNITY_UI_OUTPUT 指定已有导出目录。");
        string oldTool = EditorPrefs.GetString("RimUnity.ShaderTool", ""), oldGame = EditorPrefs.GetString("RimUnity.GameRoot", "");
        try
        {
            EditorPrefs.SetString("RimUnity.ShaderTool", "E:/RimModDev/RimUnity/Tools/bin/ShaderTool/RimUnity.ShaderTool.exe");
            EditorPrefs.SetString("RimUnity.GameRoot", "E:/steam/steamapps/common/RimWorld");
            PrefabExporter.Export(root, new ExportOptions { cameraUi = true }, new ExportRequest
            { asset = AssetDatabase.LoadAssetAtPath<GameObject>(ReadExportSources()["Assets/Scenes/Resources/UI/mainUI.prefab"]), path = "Prefabs/mainUI" });
            BAAssetPublish.Prepare(root, ImageExportDirectory());
        }
        finally
        {
            EditorPrefs.SetString("RimUnity.ShaderTool", oldTool); EditorPrefs.SetString("RimUnity.GameRoot", oldGame);
        }
    }

    //合并本次两个工程各自生成的资源。
    public static void Export()
    {
        string images = ImageExportDirectory();
        ExportUi();
        BAAssetPublish.Prepare(output, images);
    }

    //图片工程的批处理导出和界面发布共用同一个本次输出路径。
    private static string ImageExportDirectory()
    {
        string path = Environment.GetEnvironmentVariable("BA_RIMUNITY_IMAGE_OUTPUT");
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(Path.Combine(path, "1.7/Data/RimUnity/catalog.json")))
            throw new DirectoryNotFoundException("BA_RIMUNITY_IMAGE_OUTPUT 需要指向本次图片导出的目录。");
        return path;
    }

    //从当前工程完整导出界面资源，报告随本次结果独立保存。
    public static void ExportUi()
    {
        output = Environment.GetEnvironmentVariable("BA_RIMUNITY_UI_OUTPUT");
        if (string.IsNullOrWhiteSpace(output))
            output = "E:/ModdevMics/Outputs/BlueArchive/RimUnityProbe-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        if (Directory.Exists(output)) throw new IOException("本次全量导出需要新的目录：" + output);
        Results.Clear();
        Issues.Clear();
        Types.Clear();
        Directory.CreateDirectory(output + "/About");
        File.Copy(Mod + "/About/About.xml", output + "/About/About.xml");
        string oldTool = EditorPrefs.GetString("RimUnity.ShaderTool", "");
        string oldGame = EditorPrefs.GetString("RimUnity.GameRoot", "");
        try
        {
            EditorPrefs.SetString("RimUnity.ShaderTool", "E:/RimModDev/RimUnity/Tools/bin/ShaderTool/RimUnity.ShaderTool.exe");
            EditorPrefs.SetString("RimUnity.GameRoot", "E:/steam/steamapps/common/RimWorld");
            var sources = ReadExportSources();
            const string atlas = "Assets/Scenes/Resources/Gaka/abImage/card.spriteatlas";
            const string digits = "Assets/Scenes/Resources/Cost/CostDigitsAtlas.png";
            foreach (var entry in sources)
            {
                string path = entry.Key;
                if (path == atlas)
                {
                    TryExport(AssetDatabase.LoadMainAssetAtPath(entry.Value), path, "Atlases/card");
                    continue;
                }
                if (!path.EndsWith(".prefab"))
                {
                    TryExport(AssetDatabase.LoadAssetAtPath<Texture2D>(entry.Value), path, "Texture2D/" + path);
                    foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(entry.Value).OfType<Sprite>())
                    {
                        string logical = path == digits ? "Sprites/Cost/" + sprite.name : "Sprite/" + path + "/" + sprite.name;
                        TryExport(sprite, path + "/" + sprite.name, logical);
                    }
                    continue;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.Value);
                TryExport(prefab, path, "Prefabs/" + Path.GetFileNameWithoutExtension(path));
                if (prefab != null) InspectComponents(prefab, entry.Value, UsesUiCamera(path));
                Save();
            }
            Save();
            if (Results.Any(r => (string)r.GetType().GetProperty("status").GetValue(r) != "exported"))
                throw new InvalidOperationException("导出仍有失败项，详情见 " + output + "/report.json");
            Debug.Log("BA_RIMUNITY_PROBE_COMPLETE " + output);
        }
        finally
        {
            EditorPrefs.SetString("RimUnity.ShaderTool", oldTool);
            EditorPrefs.SetString("RimUnity.GameRoot", oldGame);
        }
    }

    //单项失败只写报告，成功资源仍由正式导出器提交有效清单。
    private static void TryExport(Object asset, string source, string logical)
    {
        try
        {
            if (asset == null) throw new FileNotFoundException("源资源不存在：" + source);
            PrefabExporter.Export(output, new ExportOptions { cameraUi = UsesUiCamera(source) }, new ExportRequest { asset = asset, path = logical });
            Results.Add(new { source, status = "exported" });
        }
        catch (Exception e) { Results.Add(new { source, status = "failed", error = Unwrap(e).ToString() }); }
    }

    //正式导出和组件诊断使用同一套 UI 相机粒子设置。
    private static bool UsesUiCamera(string key) => key.Contains("/GakaObj/") || key.Contains("/MissionGameObj/")
        || key.EndsWith("/StudentStarUpResult.prefab")
        || key.EndsWith("/lizi.prefab") || key.EndsWith("/mainUI.prefab");

    //沿用正式导出器的对象编号与组件转换，继续收集首个失败之后的独立阻塞点。
    private static void InspectComponents(GameObject prefab, string path, bool cameraUi)
    {
        Assembly assembly = typeof(PrefabExporter).Assembly;
        Type prefabWriter = assembly.GetType("RimUnity.Editor.PrefabWriter", true);
        Type resourceWriter = assembly.GetType("RimUnity.Editor.ResourceWriter", true);
        Type valueWriter = assembly.GetType("RimUnity.Editor.ValueWriter", true);
        MethodInfo write = assembly.GetType("RimUnity.Editor.ComponentWriter", true).GetMethod("Write", Internal);
        string directory = output + "/diagnostics/" + prefab.name;
        Directory.CreateDirectory(directory);
        object resources = Activator.CreateInstance(resourceWriter, Internal, null,
            new object[] { directory, "diagnostics/" + prefab.name, new Dictionary<string, AssetRecord>(), new ExportOptions { cameraUi = cameraUi } }, null);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var objects = new Dictionary<Object, string>();
            prefabWriter.GetMethod("Collect", Internal).Invoke(null, new object[] { root.transform, "root", objects });
            object writer = Activator.CreateInstance(valueWriter, Internal, null, new object[] { objects, resources }, null);
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                string location = path + "/" + AnimationUtility.CalculateTransformPath(node, root.transform);
                foreach (Component component in node.GetComponents<Component>())
                {
                    if (component == null) { Issues.Add(new { path = location, type = "MissingScript", error = "源预制体有丢失脚本" }); continue; }
                    if (component is Transform || component is CanvasRenderer || component is UnityEngine.EventSystems.StandaloneInputModule) continue;
                    string type = component.GetType().FullName;
                    Types[type] = Types.TryGetValue(type, out int n) ? n + 1 : 1;
                    try { write.Invoke(null, new[] { (object)component, objects[component], writer, location + "/" + type, node == root.transform }); }
                    catch (Exception e) { Issues.Add(new { path = location, type, error = Unwrap(e).ToString() }); }
                }
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    //移除反射调用包装，保留资源转换器给出的实际原因。
    private static Exception Unwrap(Exception e)
    {
        while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
        return e;
    }

    //每个预制体完成后保存进度，意外退出时仍能读取已完成部分。
    private static void Save() => File.WriteAllText(output + "/report.json",
        JsonConvert.SerializeObject(new { output, results = Results, componentTypes = Types, componentIssues = Issues }, Formatting.Indented), new UTF8Encoding(false));
}
