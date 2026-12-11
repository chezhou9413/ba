using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentEquipment;

//每条装备行用自己的预览色条、设计图光轨和升阶落点。
internal sealed class EquipmentGrowthFeedback
{
    //剪辑第 31 帧发射，第 79 帧在新装备上爆开。
    private const float LaunchAt = 31f / 60f, ImpactAt = 79f / 60f, FlightTime = ImpactAt - LaunchAt;
    private const float FillTime = .30f, ImpactTime = .42f;
    private const float PopupTime = .76f;
    private const float ArcBend = 240f;
    internal const float Duration = ImpactAt + PopupTime;
    private readonly RectTransform track, frame, icon, materialFx, gearFx, ribbon, starTrail;
    private readonly Animator particles;
    private readonly EquipmentChargeFlash charge;
    private readonly Vector3 frameScale, ribbonScale;
    private readonly Image current, preview, wake, comet, ring, flash, edgeGlint;
    private readonly Image[] stars;
    private readonly Text tierUp;
    private readonly Color tierUpColor;
    private float previewFrom, previewTarget, previewAt, startFill;
    private float delay, sampledAt;
    private RectTransform source;
    private Vector2 origin;
    private bool lightsSource, landed;
    internal bool Playing => track.gameObject.activeSelf;

    //光轨与弹窗同尺寸，飞行位置可直接对齐滚动区和目标装备。
    internal EquipmentGrowthFeedback(RectTransform row, RectTransform track)
    {
        this.track = track;
        frame = (RectTransform)row.Find("Frame");
        icon = (RectTransform)frame.Find("Icon");
        frameScale = frame.localScale;
        var bar = row.Find("Band/TierProgress");
        current = bar.Find("Current").GetComponent<Image>();
        preview = bar.Find("Preview").GetComponent<Image>();
        var art = track.Find("Particles");
        particles = art.GetComponent<Animator>();
        //同一游标驱动序列帧和动态飞行落点，批量升阶时各槽可以错开。
        particles.enabled = false;
        materialFx = (RectTransform)art.Find("Material");
        charge = new EquipmentChargeFlash(materialFx, particles);
        gearFx = (RectTransform)art.Find("Equipment");
        ribbon = (RectTransform)art.Find("Ribbon");
        ribbonScale = ribbon.localScale;
        ribbon.pivot = new Vector2(1f, .5f);
        starTrail = (RectTransform)track.Find("TrailStars");
        stars = starTrail.GetComponentsInChildren<Image>(true);
        wake = track.Find("Wake").GetComponent<Image>();
        wake.rectTransform.pivot = ribbon.pivot;
        comet = track.Find("Comet").GetComponent<Image>();
        ring = track.Find("Ring").GetComponent<Image>();
        flash = track.Find("Flash").GetComponent<Image>();
        edgeGlint = track.Find("EdgeGlint").GetComponent<Image>();
        tierUp = track.Find("TierUp").GetComponent<Text>();
        tierUpColor = tierUp.color;
    }

    //连续改选时从眼下的长度过渡，重开弹窗时直接显示当前方案。
    internal void SetTiers(int tier, int target, int limit, bool snap)
    {
        current.fillAmount = (float)tier / limit;
        float goal = (float)target / limit;
        if (!snap && goal == previewTarget) return;
        if (snap) preview.fillAmount = goal;
        previewFrom = preview.fillAmount;
        previewTarget = goal;
        previewAt = Time.unscaledTime;
    }

    //蓝色预览条只在目标发生变化时移动。
    internal void UpdatePreview()
    {
        if (preview.fillAmount == previewTarget) return;
        float t = (Time.unscaledTime - previewAt) / .20f;
        preview.fillAmount = t >= 1f ? previewTarget : Mathf.SmoothStep(previewFrom, previewTarget, t);
    }

    //按已扣除的设计图准备飞行图标，材料蓄光和落点星芒使用学生升级页的序列帧。
    internal void Play(RectTransform source, WarehouseItemDef blueprint, float delay, Image chargeFace)
    {
        this.source = source;
        this.delay = delay;
        sampledAt = 0f;
        startFill = current.fillAmount;
        lightsSource = chargeFace != null;
        landed = false;
        materialFx.gameObject.SetActive(false);
        gearFx.gameObject.SetActive(false);
        EquipmentView.Icon(comet.transform, blueprint);
        ShowFlight(false);
        ring.gameObject.SetActive(false);
        flash.gameObject.SetActive(false);
        var band = flash.rectTransform;
        band.SetParent(current.rectTransform, false);
        band.anchorMin = new Vector2(startFill, 0f);
        band.anchorMax = new Vector2(startFill, 1f);
        band.sizeDelta = Vector2.zero;
        band.anchoredPosition = Vector2.zero;
        edgeGlint.gameObject.SetActive(false);
        tierUp.gameObject.SetActive(false);
        track.gameObject.SetActive(true);
        if (lightsSource) charge.Attach(chargeFace);
        particles.Play("EquipmentTierTransfer", 0, 0f);
        particles.Update(0f);
    }

    //抵达时同步更换图标、显示升阶字样，并推进金色进度条。
    internal bool Advance(float elapsed)
    {
        UpdatePreview();
        elapsed -= delay;
        if (elapsed < 0f) return false;
        float playhead = Mathf.Min(elapsed, Duration);
        if (playhead > sampledAt)
        {
            particles.Update(playhead - sampledAt);
            sampledAt = playhead;
        }
        if (elapsed < ImpactAt)
        {
            origin = CenterInTrack(source);
            if (lightsSource)
            {
                materialFx.anchoredPosition = origin;
                if (!materialFx.gameObject.activeSelf) materialFx.gameObject.SetActive(true);
                charge.Draw(elapsed);
            }
            if (elapsed >= LaunchAt)
            {
                if (!comet.gameObject.activeSelf) ShowFlight(true);
                DrawFlight(elapsed - LaunchAt);
            }
            return false;
        }
        bool reveal = !landed;
        if (reveal)
        {
            landed = true;
            ShowFlight(false);
            charge.Stop();
            materialFx.gameObject.SetActive(false);
            gearFx.gameObject.SetActive(true);
            ring.gameObject.SetActive(true);
            flash.gameObject.SetActive(true);
            edgeGlint.gameObject.SetActive(true);
            tierUp.gameObject.SetActive(true);
        }
        float age = elapsed - ImpactAt;
        DrawImpact(age);
        Vector2 center = CenterInTrack(icon);
        gearFx.anchoredPosition = center;
        DrawTierUp(age, center);
        return reveal;
    }

    //设计图与装备图标都从自身矩形换算到光轨坐标。
    private Vector2 CenterInTrack(RectTransform rect) => track.InverseTransformPoint(rect.TransformPoint(rect.rect.center));

    //按金色条的真实边缘定位，让分辨率和空槽重排都不会改变落点。
    private Vector2 FillEdge(float amount)
    {
        var rect = current.rectTransform;
        var box = rect.rect;
        return track.InverseTransformPoint(rect.TransformPoint(box.xMin + box.width * amount, box.center.y, 0f));
    }

    //光点与尾迹按同一时间曲线起步和减速。
    private static float FlightProgress(float elapsed) => Mathf.SmoothStep(0f, 1f, elapsed / FlightTime);

    //沿起点与落点之间的浅弧线取样。
    private Vector2 FlightPoint(Vector2 end, float progress) =>
        Vector2.Lerp(origin, end, progress) + Vector2.up * (ArcBend * progress * (1f - progress));

    //飞行阶段的设计图、流光和星屑一起显隐。
    private void ShowFlight(bool visible)
    {
        comet.gameObject.SetActive(visible);
        wake.gameObject.SetActive(visible);
        ribbon.gameObject.SetActive(visible);
        starTrail.gameObject.SetActive(visible);
    }

    //飞行的设计图带着流光前进，星屑按先后经过同一段弧线。
    private void DrawFlight(float elapsed)
    {
        Vector2 end = FillEdge(startFill);
        float progress = FlightProgress(elapsed);
        Vector2 head = FlightPoint(end, progress);
        Vector2 forward = (end - origin + Vector2.up * (ArcBend * (1f - 2f * progress))).normalized;
        float t = Mathf.Clamp01(elapsed / FlightTime);
        comet.rectTransform.anchoredPosition = head;
        comet.rectTransform.localScale = Vector3.one * (.62f + .50f * Mathf.Sin(Mathf.PI * t));
        DrawRibbon(elapsed, end, head, forward);
        Vector2 normal = new(-forward.y, forward.x);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (t - .84f) / .16f);
        for (int i = 0; i < stars.Length; i++)
        {
            float behind = elapsed - (i + 1) * .034f;
            float spread = Mathf.Sin(Mathf.PI * Mathf.Clamp01(behind / FlightTime));
            float offset = (i % 2 == 0 ? 1f : -1f) * (8f + i * 2f) * spread;
            var rect = stars[i].rectTransform;
            Vector2 point = FlightPoint(end, FlightProgress(behind)) + normal * offset;
            rect.anchoredPosition = point;
            //整颗星屑都落到光点后方才渐显，避免起步和收尾时从前方探出。
            Vector2 size = rect.rect.size;
            float extent = .5f * (Mathf.Abs(forward.x) * size.x + Mathf.Abs(forward.y) * size.y);
            float clearance = Vector2.Dot(head - point, forward) - extent;
            float appear = Mathf.SmoothStep(0f, 1f, clearance / extent);
            stars[i].color = new Color(1f, 1f, 1f, spread * fade * appear);
        }
    }

    //两层尾光都以光点为前缘，沿当前切线向后铺到最近走过的位置。
    private void DrawRibbon(float elapsed, Vector2 end, Vector2 head, Vector2 forward)
    {
        var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg);
        Vector2 wakeTail = FlightPoint(end, FlightProgress(elapsed - .055f));
        float wakeLength = Mathf.Max(0f, Vector2.Dot(head - wakeTail, forward));
        var glow = wake.rectTransform;
        glow.anchoredPosition = head;
        glow.localRotation = rotation;
        glow.sizeDelta = new Vector2(wakeLength, Mathf.Min(18f, wakeLength));

        Vector2 ribbonTail = FlightPoint(end, FlightProgress(elapsed - .18f));
        float length = Vector2.Dot(head - ribbonTail, forward);
        if (length < 1f)
        {
            ribbon.gameObject.SetActive(false);
            return;
        }
        ribbon.anchoredPosition = head;
        ribbon.localRotation = rotation;
        //缩放裁剪框及其内容，保留每一帧在图集里的取样区域。
        Vector2 cell = ribbon.rect.size;
        float diameter = comet.rectTransform.rect.height * comet.rectTransform.localScale.y;
        float thickness = Mathf.Min(length * .5f, diameter * .65f);
        ribbon.localScale = new Vector3(Mathf.Min(ribbonScale.x, length / cell.x),
            Mathf.Min(ribbonScale.y, thickness / cell.y), ribbonScale.z);
        ribbon.gameObject.SetActive(true);
    }

    //光圈在落点扩散，金色高光随进度前进，装备图标轻轻放大后复位。
    private void DrawImpact(float age)
    {
        float t = Mathf.Clamp01(age / ImpactTime);
        current.fillAmount = age >= FillTime ? previewTarget : Mathf.SmoothStep(startFill, previewTarget, age / FillTime);
        Vector2 edge = FillEdge(current.fillAmount);
        ring.rectTransform.anchoredPosition = FillEdge(startFill);
        ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(.46f, 1.38f, t);
        ring.color = new Color(1f, 1f, 1f, 1f - t);
        flash.rectTransform.anchorMax = new Vector2(current.fillAmount, 1f);
        flash.rectTransform.anchoredPosition = Vector2.zero;
        flash.color = new Color(1f, .94f, .70f, 1f - t);
        edgeGlint.rectTransform.anchoredPosition = edge;
        edgeGlint.color = new Color(1f, .88f, .58f, 1f - t);
        frame.localScale = frameScale * (1f + .09f * Mathf.Sin(Mathf.PI * t));
    }

    //字样从图标中央弹起，回落到正常字号后向上淡出。
    private void DrawTierUp(float age, Vector2 center)
    {
        const float popEnd = .16f, settleEnd = .30f, fadeStart = .43f;
        float pop = Mathf.SmoothStep(0f, 1f, age / popEnd);
        float settle = Mathf.SmoothStep(0f, 1f, (age - popEnd) / (settleEnd - popEnd));
        float fade = Mathf.SmoothStep(0f, 1f, (age - fadeStart) / (PopupTime - fadeStart));

        var rect = tierUp.rectTransform;
        rect.anchoredPosition = center + Vector2.up * (4f + 23f * pop + 16f * fade);
        float scale = Mathf.Lerp(.68f, 1.16f, pop);
        rect.localScale = Vector3.one * Mathf.Lerp(scale, 1f, settle);
        var ink = tierUpColor;
        ink.a *= Mathf.SmoothStep(0f, 1f, age / .09f) * (1f - fade);
        tierUp.color = ink;
    }

    //提前返回与自然播完共用复位逻辑。
    internal void Stop()
    {
        charge.Stop();
        flash.gameObject.SetActive(false);
        track.gameObject.SetActive(false);
        frame.localScale = frameScale;
    }
}
