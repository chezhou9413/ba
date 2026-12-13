using BANWlLib.BaDef;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.Images;
using BANWlLib.StudentEquipment;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentGrowth;

//在学生手册画布顶层播放原包粒子、立绘转场、横幅和逐星点亮动画。
internal sealed class StudentStarUpResult
{
    //前奏峰值约为 -14.8 dB，尾音约为 -19 dB，补偿后与升级音效一样保留约 3 dB 余量。
    private const float IntroGain = 4f, StarGain = 6.3f;
    private readonly RectTransform root, stage;
    private readonly Animator animator;
    private readonly AudioSource sound;
    private readonly Image portrait;
    private readonly Vector2 portraitSize, portraitPosition;
    private readonly Text subtitle;
    private float start;
    private string starTail;
    internal bool Playing => root.gameObject.activeSelf;

    //全屏按钮接管这段演出，关闭后回到同一位学生的详情。
    internal StudentStarUpResult()
    {
        root = EquipmentView.Create("StudentStarUpResult", UiMapData.mainUI.transform);
        stage = (RectTransform)root.Find("Stage");
        portrait = stage.Find("Portrait/Art").GetComponent<Image>();
        portraitSize = portrait.rectTransform.sizeDelta;
        portraitPosition = portrait.rectTransform.anchoredPosition;
        subtitle = EquipmentView.Text(stage, "Subtitle/Text");
        animator = root.GetComponent<Animator>();
        sound = root.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        BAUiClick.Bind(root.GetComponent<Button>(), Stop, () => Time.unscaledTime - start >= 4.34f);
    }

    //专武和学生各自持有演出实例，共用光柱、闪光、逐星点亮与音效时间轴。
    internal static StudentStarUpResult ForWeapon()
    {
        var result = new StudentStarUpResult();
        result.portrait.rectTransform.anchoredPosition = new Vector2(0, 150);
        result.portrait.rectTransform.sizeDelta = new Vector2(1040, 490);
        EquipmentView.Text(result.stage, "Banner/Title").text = "极限解放！";
        var icons = result.stage.Find("Stars/Grid/Icons");
        for (int i = 0; i < 5; i++)
        {
            var star = icons.Find("Star" + i);
            BAUIImageCache.SetImmediateImage(star.Find("Basic").GetComponent<Image>(), WeaponGrowthView.BlueStar);
            BAUIImageCache.SetImmediateImage(star.Find("Critical").GetComponent<Image>(), WeaponGrowthView.BlueStar);
        }
        return result;
    }

    //每次从预制体原始布局计算，只调整立绘子图，保留父节点的入场动画。
    internal void PlayStudent(int rank, Sprite art, BaStudentUI ui)
    {
        portrait.rectTransform.sizeDelta = portraitSize * ui.StarUpPortraitScale;
        portrait.rectTransform.anchoredPosition = portraitPosition +
            new Vector2(ui.StarUpPortraitOffsetX, ui.StarUpPortraitOffsetY);
        Play(rank, art, $"已提升至 {rank} 星");
    }

    //旧星使用普通粒子，最新一颗使用原版强化光环和拖尾。
    internal void Play(int rank, Sprite art, string description)
    {
        portrait.sprite = art;
        portrait.enabled = art != null;
        subtitle.text = description;
        var grid = stage.Find("Stars/Grid");
        for (int i = 0; i < 5; i++)
        {
            var star = (RectTransform)grid.Find("Star" + i);
            var icons = (RectTransform)grid.Find("Icons/Star" + i);
            bool visible = i < rank;
            bool newest = i == rank - 1;
            star.gameObject.SetActive(visible);
            icons.gameObject.SetActive(visible);
            if (!visible) continue;
            //图标最后绘制，后一颗星的拖尾不会遮住已经点亮的星。
            var position = new Vector2((i - (rank - 1) / 2f) * 150f, 0f);
            star.anchoredPosition = icons.anchoredPosition = position;
            star.Find("Effects/Basic").gameObject.SetActive(!newest);
            star.Find("Effects/Critical").gameObject.SetActive(newest);
            icons.Find("Basic").gameObject.SetActive(!newest);
            icons.Find("Critical").gameObject.SetActive(newest);
        }
        starTail = $"{rank}star_tail";
        start = Time.unscaledTime;
        root.SetAsLastSibling();
        root.gameObject.SetActive(true);
        root.GetComponent<Button>().Select();
        Resize();
        animator.Play("MysticUnlock", 0, 0f);
        animator.Update(0f);
        LoopBGMManager.PlayUiOneShot(sound, "升星前音效", IntroGain);
    }

    //按动画实际进度接入对应星级的尾音，逐星点亮的节奏已包含在音频中。
    internal void Tick()
    {
        Resize();
        if (starTail == null) return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.normalizedTime * state.length < 2.08f) return;
        LoopBGMManager.PlayUiOneShot(sound, starTail, StarGain);
        starTail = null;
    }

    //舞台宽度跟随窗口，前景按原演出高度缩放，背景通过拉伸锚点覆盖四边。
    private void Resize()
    {
        Vector2 viewport = root.rect.size;
        if (viewport.x <= 0f || viewport.y <= 0f) return;
        const float designHeight = 1440f;
        float scale = viewport.y / designHeight;
        stage.sizeDelta = new Vector2(viewport.x / scale, designHeight);
        stage.localScale = new Vector3(scale, scale, scale);
    }

    //释放顶层点击遮罩和正在播放的声音。
    internal void Stop()
    {
        starTail = null;
        root.gameObject.SetActive(false);
    }

    //手册关闭时回收附在总画布上的预制体。
    internal void Destroy() => RimUnity.Object.Destroy(root.gameObject);
}
