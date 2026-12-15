using System;
using RimUnity;
using RimUnity.Assets;
using BANWlLib.mainUI.Gaka.MonoComp;
using newpro;

namespace BANWlLib.mainUI.Gaka
{
    //在主界面加载期准备演出，抽取时只绑定本次奖励。
    public static partial class Gakalord
    {
        //单独记录演出加载错误，避免影响主页、商店和学生手册。
        internal static void PreloadPresentation()
        {
            if (GakaMapData.presentationAssetsLoaded) return;
            try
            {
                var bundle = UiMapData.bundle;
                GakaMapData.GakaAnimationPofab = bundle.LoadAsset<GameObject>("Assets/Scenes/Resources/GakaObj/GakaAnimation.prefab");
                GakaMapData.ResultList = bundle.LoadAsset<GameObject>("Assets/Scenes/Resources/GakaObj/ResultList.prefab");
                GachaAssets.Load();
                GakaMapData.srFrame = AssetLoader.LoadDirectory<GameObject>(GachaDirector.Directory, "Frame/SR");
                GakaMapData.ssrFrame = AssetLoader.LoadDirectory<GameObject>(GachaDirector.Directory, "Frame/SSR");
                GachaCardGraphic.Load();
                GakaMapData.presentationAssetsLoaded = true;
            }
            catch (Exception error)
            {
                GakaMapData.ReleasePresentationAssets();
                Verse.Log.Error("[抽卡UI] 预载抽卡演出失败，本次界面无法招募。\n" + error);
            }
        }

        //在扣费之前创建过场、设置排序并绑定控件，失败时清理本次实例。
        private static MonoComp_GakaAnimationPofab PrepareAnimation(bool tenGacha)
        {
            if (!GakaMapData.presentationAssetsLoaded)
                throw new InvalidOperationException("抽卡演出预载失败，请查看 Player.log 中的预载错误。");
            //隐藏预备实例，结算成功后再派发演出生命周期。
            GameObject game;
            using (RimUnity.Runtime.NativeRuntime.DeferLifecycle())
            {
                game = GameObject.Instantiate(GakaMapData.GakaAnimationPofab);
                game.SetActive(false);
            }
            try
            {
                game.GetComponent<Canvas>().worldCamera = UiMapData.mainUI.GetComponent<Canvas>().worldCamera;
                game.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceCamera;
                BANWlLib.mainUI.Initialization.BAFullscreenLayout.ConfigureGacha(game);
                MonoComp_GakaAnimationPofab animation = game.AddComponent<MonoComp_GakaAnimationPofab>();
                animation.Initialize(tenGacha);
                return animation;
            }
            catch
            {
                game.SetActive(false);
                GameObject.Destroy(game);
                throw;
            }
        }
    }
}
