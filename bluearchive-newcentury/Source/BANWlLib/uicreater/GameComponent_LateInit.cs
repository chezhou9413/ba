using BANWlLib.mainUI.Initialization;
using BANWlLib.mainUI.StudentManual;
using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.IO;
using RimUnity;
using Verse;
namespace newpro
{
    //游戏级 UI 初始化组件在地图可用后延迟创建 BA 主界面，并在读档或新游戏时清理旧 UI 缓存。
    public class GameComponent_LateInit : GameComponent
    {
        private bool initializationStarted;
        private bool needReinitUI;
        //由游戏创建当前存档的 UI 初始化状态。
        public GameComponent_LateInit(Game game) { }
        public static GameObject uiInstance = null;

        public List<string> UIheads;
        public List<string> UIbodys;
        public string UIimgPath;
        //保存和读取 UI 初始化组件的运行状态。
        public override void ExposeData()
        {
            base.ExposeData();
        }
        //游戏初始化完成回调，保留给后续需要在存档加载后补充初始化的逻辑。
        public override void FinalizeInit()
        {
            base.FinalizeInit();
        }
        //在进入地图并结束原版加载后打开进度页，暂停开局也能初始化。
        public override void GameComponentUpdate()
        {
            if (initializationStarted && !needReinitUI) return;
            if (Current.ProgramState != ProgramState.Playing || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;

            if (needReinitUI)
            {
                needReinitUI = false;
                UiMapData.Reset();
                ManualMapData.Reset();
            }

            initializationStarted = true;
            Find.WindowStack.Add(new BAUILoadingWindow());
        }

        //打开 BA 全屏界面时维持正常游戏速度。
        public override void GameComponentTick()
        {
            if (UiMapData.uiclose && Find.TickManager != null && Find.TickManager.CurTimeSpeed != TimeSpeed.Normal)
            {
                Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
            }
        }
        //同步初始化入口与开局加载页共用同一组步骤。
        public static bool InitializeGachaUI()
        {
            using var initialization = new BAUIInitialization();
            while (!initialization.IsComplete)
                if (!initialization.RunNext()) return false;
            return true;
        }
        //获取UI图片路径
        private static string GetUIImagePath()
        {
            return Path.Combine(
                LoadedModManager.GetMod<BANWlLib.newpro>().Content.RootDir,
                "Common", "Textures"
            );
        }


        [HarmonyPatch(typeof(UIRoot), "UIRootOnGUI")]
        //Harmony 补丁在 BA 全屏 UI 打开时拦截基础 UIRoot 的 OnGUI。
        public static class PatchDisableUIRootOnGUI
        {
            //Prefix 根据 BA UI 是否接管输入决定是否继续执行原版 OnGUI。
            [HarmonyPrefix]
            public static bool prefix()
            {
                if (UiMapData.uiclose)
                {
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UIRoot), "UIRootUpdate")]
        //Harmony 补丁在 BA 全屏 UI 打开时拦截基础 UIRoot 的 Update。
        public static class PatchDisableUIRootUpdate
        {
            //Prefix 根据 BA UI 是否接管输入决定是否继续执行原版 Update。
            [HarmonyPrefix]
            public static bool prefix()
            {
                if (UiMapData.uiclose)
                {
                    return false;

                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UIRoot_Entry), "UIRootOnGUI")]
        //Harmony 补丁在 BA 全屏 UI 打开时拦截入口界面的 OnGUI。
        public static class PatchDisableUIRootOnGUIE
        {
            //Prefix 根据 BA UI 是否接管输入决定是否继续执行入口界面 OnGUI。
            [HarmonyPrefix]
            public static bool prefix()
            {
                if (UiMapData.uiclose)
                {
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UIRoot_Entry), "UIRootUpdate")]
        //Harmony 补丁在 BA 全屏 UI 打开时拦截入口界面的 Update。
        public static class PatchDisableUIRootUpdateE
        {
            //Prefix 根据 BA UI 是否接管输入决定是否继续执行入口界面 Update。
            [HarmonyPrefix]
            public static bool prefix()
            {
                if (UiMapData.uiclose)
                {
                    return false;

                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UIRoot_Play), "UIRootOnGUI")]
        //Harmony 补丁在 BA 全屏 UI 打开时拦截游戏内界面的 OnGUI。
        public static class PatchDisableUIRootOnGUIP
        {
            //Prefix 根据 BA UI 是否接管输入决定是否继续执行游戏内界面 OnGUI。
            [HarmonyPrefix]
            public static bool prefix()
            {
                if (UiMapData.uiclose)
                {
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UIRoot_Play), "UIRootUpdate")]
        //Harmony 补丁在 BA 全屏 UI 打开时拦截游戏内界面的 Update。
        public static class PatchDisableUIRootUpdateP
        {
            //Prefix 根据 BA UI 是否接管输入决定是否继续执行游戏内界面 Update。
            [HarmonyPrefix]
            public static bool prefix()
            {
                if (UiMapData.uiclose)
                {
                    return false;

                }
                return true;
            }
        }
    }
}

namespace newpro
{
    //新游戏创建补丁在创建新存档时标记 BA UI 需要重建。
    [HarmonyPatch(typeof(Game), "InitNewGame")]
    public static class Patch_GameInitNewGame
    {
        //Postfix 在新游戏初始化后通知 UI 组件清理旧缓存。
        [HarmonyPostfix]
        public static void Postfix()
        {
            if (Current.Game != null)
            {
                var gameComponent = Current.Game.GetComponent<GameComponent_LateInit>();
                if (gameComponent != null)
                {
                    var field = typeof(GameComponent_LateInit).GetField("needReinitUI", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        field.SetValue(gameComponent, true);
                    }
                }
            }
        }
    }
}

namespace newpro
{
    //存档加载补丁在读档后标记 BA UI 需要重建。
    [HarmonyPatch(typeof(Game), "LoadGame")]
    public static class Patch_GameLoadGame
    {
        //Postfix 在读档完成后通知 UI 组件清理旧缓存。
        [HarmonyPostfix]
        public static void Postfix()
        {
            if (Current.Game != null)
            {
                var gameComponent = Current.Game.GetComponent<GameComponent_LateInit>();
                if (gameComponent != null)
                {
                    var field = typeof(GameComponent_LateInit).GetField("needReinitUI", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        field.SetValue(gameComponent, true);
                    }
                }
            }
        }
    }
}
