using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.comp;
using BANWlLib.StudentEquipment;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimUnity;
using Verse;
using Verse.Sound;

namespace BANWlLib.StudentGrowth;

//全画布遮罩阻挡重复确认，卡片和经验条动效对齐到详情面板。
internal sealed class StudentLevelFeedback
{
    private readonly RectTransform root, stage, panel;
    private readonly Animator animator;
    private readonly AudioSource sound;
    internal bool Playing => root.gameObject.activeSelf;

    //从原生预制体取得特效与真实时间动画控制器。
    internal StudentLevelFeedback(RectTransform panel)
    {
        this.panel = panel;
        root = EquipmentView.Create("StudentLevelEffects", UiMapData.mainUI.transform);
        stage = (RectTransform)root.Find("Stage");
        animator = root.GetComponent<Animator>();
        sound = root.gameObject.AddComponent<AudioSource>();
    }

    //每批报告共用一次投入音效，跨级文字仅在实际等级变化时启用。
    internal void Play(bool[] used, bool gainedLevel)
    {
        for (int i = 0; i < used.Length; i++) stage.Find("Source" + i).gameObject.SetActive(used[i]);
        stage.Find("Arrival/LevelUp").gameObject.SetActive(gainedLevel);
        root.SetAsLastSibling();
        root.gameObject.SetActive(true);
        Align();
        animator.Play("ReportTransfer", 0, 0f);
        animator.Update(0f);
        LoopBGMManager.PlayUiOneShot(sound, "upgrade_sfx_norm");
    }

    //分辨率或画布缩放变化时，让飞行落点与右栏经验条保持重合。
    private void Align()
    {
        stage.position = panel.position;
        Vector3 parentScale = root.lossyScale, scale = panel.lossyScale;
        stage.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, 1f);
    }

    //经验条入账段跟随剪辑播放进度。
    internal float Progress()
    {
        Align();
        return animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
    }

    //待命学生没有地图上的升级组件，在经验到账的爆闪处播放该学生配置的语音。
    internal static void PlayReserveVoice(BaStudentDef student)
    {
        var kind = student.kindDef;
        var voices = kind.GetModExtension<PawnProgressBarKindExtension>()?.levelUpSounds;
        if (voices.NullOrEmpty()) voices = kind.race.GetCompProperties<LevelVisualCompPropertie>()?.levelAudio;
        if (voices.NullOrEmpty() || Find.CurrentMap == null) return;
        var sound = DefDatabase<SoundDef>.GetNamed(voices.RandomElement());
        if (sound.subSounds.Any(s => s.onCamera)) sound.PlayOneShotOnCamera();
        else sound.PlayOneShot(SoundInfo.InMap(new TargetInfo(Find.CameraDriver.MapPosition, Find.CurrentMap)));
    }

    //退出页面或剪辑结束时立即释放遮罩。
    internal void Stop() => root.gameObject.SetActive(false);

    //特效位于主画布，详情销毁时一并释放。
    internal void Destroy() => RimUnity.Object.Destroy(root.gameObject);
}
