using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimUnity;
using RimUnity.UI;
using UnityEngine.Experimental.Rendering;
using Object = RimUnity.Object;

namespace BANWlLib.mainUI.Gaka;

//在独立图层用原包镜头渲染，界面只负责显示离屏画面和接收签名确认。
internal sealed class GachaDirector : IDisposable
{
    private enum Phase { Logo, Arona, Intro, Wait, Confirm, Result }

    internal static string Directory => Path.Combine(global::newpro.UiMapData.modRootPath, global::newpro.UiMapData.ContentVersion, "Data", "Gacha");
    private readonly List<GachaStage> stages = new();
    private readonly GameObject scene = new("GachaDirecting");
    private readonly RawImage screen;
    private readonly Button confirm;
    private RenderTexture target;
    private Material display;
    private GachaSignature signature;
    private Phase phase;
    private float elapsed;
    private float lastSkipTime = -1;
    private bool confirmed;

    //演出节点独立于画布，防止三维粒子被当成界面粒子提交。
    internal GachaDirector(RawImage screen, Button confirm)
    {
        this.screen = screen;
        this.confirm = confirm;
        scene.SetActive(false);
        scene.transform.position = new Vector3(0, -256, 0);
        confirm.onClick.AddListener(() => confirmed = true);
    }

    //单抽和十连共享签名镜头，含三星时切换原版的彩色演出。
    internal void Prepare(int[] ranks)
    {
        if (ranks.Any(rank => rank is < 1 or > 3))
            throw new InvalidDataException("抽卡演出只支持一至三星。");
        string solo = ranks.Length == 1 ? "_Solo" : "";
        string ten = ranks.Length == 10 ? "_10" : "";
        string ssr = ranks.Contains(3) ? "_SSR" : "";
        string[] names = { "FX" + solo, "Arona" + ten + ssr, "Signature_Intro" + ssr,
            "Signature_Waitkey" + ssr, "Signature_ConFirm" + ssr, "Result" + solo + ssr };
        target = new RenderTexture(Screen.width, Screen.height, 24, (int)GraphicsFormat.R16G16B16A16_SFloat);
        display = new Material(GachaAssets.Display);
        screen.material = display;
        screen.texture = target;
        foreach (string name in names)
            stages.Add(new GachaStage(name, scene.transform, ranks, target));
        signature = new GachaSignature(stages[(int)Phase.Wait], stages[(int)Phase.Confirm], ssr.Length > 0);
        //十连按各卡位的子时间轴发光，不额外开启贯穿两排档案的拖尾。普通单抽保留对应的背景。
        if (solo.Length != 0 && ssr.Length == 0)
        {
            string rarity = ranks[0] == 2 ? "SR" : "R";
            stages[(int)Phase.Result].Root.transform.Find("Cam/Main Camera/BG/Trails/Spark_" + rarity).gameObject.SetActive(true);
        }
    }

    //结算成功后才启动首帧和第一组音效。
    internal void Play()
    {
        scene.SetActive(true);
        Enter(Phase.Logo);
    }

    //切换当前镜头和粒子，挂在演出根节点上的跨镜头音效继续播放。
    private void Enter(Phase next)
    {
        stages[(int)phase].Root.SetActive(false);
        phase = next;
        elapsed = 0;
        confirm.gameObject.SetActive(next == Phase.Wait);
        var stage = stages[(int)next];
        stage.Root.SetActive(true);
        stage.Sample(0, display);
    }

    //双击或连按 Esc 跳到签名入场。等待页循环，确认后播放翻转和逐张落卡。
    internal bool Advance()
    {
        if (phase < Phase.Intro && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(UnityEngine.KeyCode.Escape)))
        {
            float now = Time.unscaledTime;
            if (now - lastSkipTime <= .3f)
            {
                //即使在阿罗娜举起档案后才跳过，也不把拍出声带到签名页。
                foreach (var source in scene.GetComponents<AudioSource>()) source.Stop();
                Enter(Phase.Intro);
                return false;
            }
            lastSkipTime = now;
        }

        var current = stages[(int)phase];
        elapsed += Time.unscaledDeltaTime;
        if (phase == Phase.Wait)
        {
            elapsed %= current.Duration;
            current.Sample(elapsed, display);
            if (signature.Update(confirmed))
            {
                signature.Transfer();
                Enter(Phase.Confirm);
            }
            return false;
        }
        current.Sample(Math.Min(elapsed, current.Duration), display);
        if (elapsed < current.Duration) return false;
        if (phase == Phase.Result) return true;
        Enter(phase + 1);
        return false;
    }

    //结果页不再占用模型实例、相机和全屏浮点附件。
    public void Dispose()
    {
        scene.SetActive(false);
        screen.texture = null;
        screen.material = null;
        foreach (var stage in stages) stage.ReleaseMaterials();
        Object.Destroy(scene);
        Object.Destroy(display);
        Object.Destroy(target);
    }
}
