using System;
using System.IO;
using BANWlLib.mainUI.Gaka;
using BANWlLib.mainUI.Mission;
using BANWlLib.mainUI.StudentManual;
using MyCoolMusicMod.MyCoolMusicMod;
using global::newpro;
using RimUnity;
using RimUnity.EventSystems;
using RimWorld;
using Verse;

namespace BANWlLib.mainUI.Initialization;

//按初始化依赖顺序执行，每个成功完成的步骤对应一段可见进度。
internal sealed class BAUIInitialization : IDisposable
{
    private static readonly (string Label, Action Load)[] Steps =
    {
        ("准备界面资源", PrepareResources),
        ("载入什亭之匣主页", LoadHome),
        ("载入学生招募", UICoreStart.InitializeRecruitmentUI),
        ("预载抽卡演出", Gakalord.PreloadPresentation),
        ("整理商店商品", UICoreStart.InitializeShopUI),
        ("请求界面音效", LoopBGMManager.EnsureAudioLoaded),
        ("整理学生手册", ManualLord.lord),
        ("载入任务面板", MissionUIlord.lord)
    };

    private readonly BAUIInitializationTiming timing = new("整套界面");
    private int completed;
    internal bool IsComplete => completed == Steps.Length;
    internal float Progress => (float)completed / Steps.Length;
    internal string Status => IsComplete ? "什亭之匣已就绪" : Steps[completed].Label;

    //在主线程执行当前步骤，出错时保留阶段名称和原始异常。
    internal bool RunNext()
    {
        var step = Steps[completed];
        try
        {
            step.Load();
            timing.Mark(step.Label);
            completed++;
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"[抽卡UI] 初始化 BA UI 核心失败（{step.Label}）。\n{ex}");
            Messages.Message($"BA 界面加载失败（{step.Label}），详细原因见 Player.log。", MessageTypeDefOf.RejectInput, false);
            return false;
        }
    }

    //建立资源索引和界面依赖的事件系统。
    private static void PrepareResources()
    {
        UiMapData.modRootPath ??= LoadedModManager.GetMod<BANWlLib.newpro>().Content.RootDir;
        UiMapData.UIraceimg = Path.Combine(UiMapData.modRootPath, UiMapData.ContentVersion, "Defs", "GameDefs", "raceimg");
        if (UiMapData.ImagraceMap == null || UiMapData.ImagraceMap.Count == 0)
            UiMapData.ImagraceMap = imgcvT2d.GetPngMap(UiMapData.UIraceimg);

        UiMapData.uiclose = false;
        if (EventSystem.current == null)
            new GameObject("EventSystem").AddComponent<EventSystem>();
    }

    //保持节点可供后续步骤绑定，加载期间隐藏画布和地图入口。
    private static void LoadHome()
    {
        if (!UICoreStart.InitializeHomeUI()) throw new InvalidOperationException("主 UI 资源加载失败。");
        UiMapData.mainUI.GetComponent<Canvas>().enabled = false;
        UiMapData.showUI.SetActive(false);
    }

    //进度页关闭时开放完整的界面入口，中途退出则清理本次创建的对象。
    public void Dispose()
    {
        timing.Dispose();
        if (IsComplete)
        {
            UiMapData.mainUI.SetActive(false);
            UiMapData.mainUI.GetComponent<Canvas>().enabled = true;
            UiMapData.showUI.SetActive(true);
        }
        else
        {
            UiMapData.Reset();
            ManualMapData.Reset();
        }
    }
}
