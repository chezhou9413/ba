using BANWlLib.StudentEquipment;
using newpro;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentGrowth;

//在学生手册画布顶层播放原包粒子、立绘转场、横幅和逐星点亮动画。
internal sealed class StudentStarUpResult
{
    private readonly RectTransform root, stage;
    private readonly Animator animator;
    private readonly AudioSource[] cues = new AudioSource[3];
    private readonly Image portrait;
    private readonly Text subtitle;
    private float start, lastStarTime;
    private int cue;
    internal bool Playing => root.gameObject.activeSelf;

    //全屏按钮接管这段演出，关闭后回到同一位学生的详情。
    internal StudentStarUpResult()
    {
        root = EquipmentView.Create("StudentStarUpResult", UiMapData.mainUI.transform);
        stage = (RectTransform)root.Find("Stage");
        portrait = stage.Find("Portrait/Art").GetComponent<Image>();
        subtitle = EquipmentView.Text(stage, "Subtitle/Text");
        animator = root.GetComponent<Animator>();
        for (int i = 0; i < cues.Length; i++) cues[i] = root.Find("Sound" + i).GetComponent<AudioSource>();
        root.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (Time.unscaledTime - start >= 4.34f) Stop();
        });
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
        lastStarTime = new[] { 2.2833f, 2.4667f, 2.6167f, 2.7833f, 2.95f }[rank - 1];
        cue = 1;
        start = Time.unscaledTime;
        root.SetAsLastSibling();
        root.gameObject.SetActive(true);
        root.GetComponent<Button>().Select();
        Resize();
        animator.Play("MysticUnlock", 0, 0f);
        animator.Update(0f);
        cues[0].Play();
    }

    //随真实时间触发转场与点星音效，暂停游戏时仍可观看。
    internal void Tick()
    {
        Resize();
        float elapsed = Time.unscaledTime - start;
        if (cue == 1 && elapsed >= 2.08f) { cues[1].Play(); cue++; }
        if (cue == 2 && elapsed >= lastStarTime) { cues[2].Play(); cue++; }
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
        foreach (var source in cues) source.Stop();
        root.gameObject.SetActive(false);
    }

    //手册关闭时回收附在总画布上的预制体。
    internal void Destroy() => RimUnity.Object.Destroy(root.gameObject);
}
