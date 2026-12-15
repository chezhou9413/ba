using BANWlLib.mainUI.Images;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.StudentEquipment;

//装备成长结算覆盖整个弹窗，同批装备共用蓄光、横向闪光、横幅和音效。
internal sealed class EquipmentGrowthResult
{
    private readonly RectTransform root, stage, materials, banner, subtitle;
    private readonly Image shade, white;
    private readonly Text description;
    private readonly Button dismiss;
    private readonly AudioSource sound;
    private readonly EquipmentGrowthLights back, front;
    private readonly RectTransform[] items = new RectTransform[4];
    private readonly Image[] icons = new Image[4], lettering = new Image[4];
    private readonly Text[] tiers = new Text[4];
    private float start, exit;
    private bool soundPlayed;
    private int count;
    internal bool Playing => root.gameObject.activeSelf;

    //使用学生升级的金色字样和神秘解放的横幅底图，保留各自原有的动画控制器。
    internal EquipmentGrowthResult(RectTransform window, RectTransform materials, AudioSource sound)
    {
        this.materials = materials;
        this.sound = sound;
        sound.playOnAwake = false;
        root = Box(window, "装备成长结算", 0, 0, 0, 0);
        Fill(root);
        root.gameObject.SetActive(false);
        shade = Paint(root, Color.clear, true);
        dismiss = root.gameObject.AddComponent<Button>();
        dismiss.targetGraphic = shade;
        dismiss.transition = Selectable.Transition.None;
        dismiss.onClick.AddListener(Dismiss);

        stage = Middle(root, "演出", 1920, 1080);
        back = LightLayer(false);
        var levelUp = UiMapData.bundle.LoadAsset<GameObject>("StudentLevelEffects")
            .transform.Find("Stage/Arrival/LevelUp/Lettering").GetComponent<Image>().sprite;
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i] = Middle(stage, "升阶装备" + i, 400, 400);
            icons[i] = Picture(Middle(item, "成品", 244, 220, 24));
            lettering[i] = Picture(Middle(item, "升级", levelUp.rect.width, levelUp.rect.height, -89));
            lettering[i].sprite = levelUp;
            var badge = Middle(item, "阶级变化", 252, 56, -149);
            var plate = Paint(badge, new Color(.79f, .86f, .94f, 1f));
            BAUIImageCache.SetImmediateImage(plate, "1.7/UIAssets/WeaponGrowth/神名碎片数量框");
            tiers[i] = Label(Middle(badge, "阶级", 224, 55), "", 39, color: Color.white, style: FontStyle.BoldAndItalic);
            FitLine(tiers[i], 29);
        }
        front = LightLayer(true);
        banner = Band("成长横幅", -296, 104);
        var light = Paint(Middle(banner, "横幅高光", 1450, 104), Color.white);
        light.sprite = UiMapData.bundle.LoadAsset<GameObject>("StudentStarUpResult")
            .transform.Find("Stage/Banner/Light").GetComponent<Image>().sprite;
        Label(Middle(banner, "标题", 820, 104), "装备成长！", 69, color: new Color32(46, 104, 177, 255));
        subtitle = Band("完成横幅", -386, 53);
        description = Label(Middle(subtitle, "说明", 800, 53), "", 38, color: Color.white, style: FontStyle.BoldAndItalic);
        var veil = Box(root, "退场白幕", 0, 0, 0, 0);
        Fill(veil);
        white = Paint(veil, Color.clear);
    }

    //舞台上的图标和文字以中心为基准，向上为正。
    private static RectTransform Middle(Transform parent, string name, float width, float height, float y = 0)
    {
        var rect = Box(parent, name, 0, 0, width, height);
        Center(rect);
        rect.anchoredPosition = new Vector2(0, y);
        return rect;
    }

    //横幅两端一直延伸到屏幕边缘。
    private RectTransform Band(string name, float y, float height)
    {
        var rect = Middle(stage, name, 0, height, y);
        rect.anchorMin = new Vector2(0, .5f);
        rect.anchorMax = new Vector2(1, .5f);
        Paint(rect, new Color32(47, 73, 105, 255));
        return rect;
    }

    //光晕在图标后方，扫光和星芒从图标前方穿过。
    private EquipmentGrowthLights LightLayer(bool foreground)
    {
        var area = Box(stage, foreground ? "扫光" : "蓄光", 0, 0, 0, 0);
        Fill(area);
        var layer = area.gameObject.AddComponent<EquipmentGrowthLights>();
        layer.raycastTarget = false;
        layer.Foreground = foreground;
        return layer;
    }

    //根据实际升阶的槽位排队，跨多阶也只展示起始阶和最终阶。
    internal void Play(EquipmentGrowthPlan plan, bool batch)
    {
        count = 0;
        for (int slot = 0; slot < plan.Start.Length; slot++)
        {
            var gear = plan.Start[slot];
            int target = plan.Targets[slot];
            if (gear == null || target <= gear.tier) continue;
            BAUIImageCache.SetImmediateImage(icons[count], gear.series.At(target).iconPath);
            tiers[count].text = $"T{gear.tier} → T{target}";
            count++;
        }
        for (int i = 0; i < items.Length; i++) items[i].gameObject.SetActive(i < count);
        description.text = batch ? "一次成长完成" : "装备成长完成";
        back.Count = front.Count = count;
        exit = -1f;
        soundPlayed = false;
        white.color = Color.clear;
        stage.gameObject.SetActive(true);
        root.gameObject.SetActive(true);
        dismiss.Select();
        start = Time.unscaledTime;
        Draw(0f);
    }

    //完成横幅出现后接受一次点击，早按不会误关成长页。
    private void Dismiss()
    {
        if (exit < 0f && Time.unscaledTime - start >= 1.94f) exit = Time.unscaledTime;
    }

    //白幕完全覆盖画面的那一帧通知成长页刷新，淡出期间继续拦截点击。
    internal bool Advance()
    {
        float now = Time.unscaledTime;
        if (stage.gameObject.activeSelf) Draw(now - start);
        if (exit < 0f) return false;
        float age = now - exit;
        float alpha = Mathf.SmoothStep(0, 1, age / .15f) * Mathf.SmoothStep(1, 0, (age - .31f) / .26f);
        white.color = new Color(1, 1, 1, alpha);
        bool refresh = age >= .15f && stage.gameObject.activeSelf;
        if (refresh)
        {
            shade.color = Color.clear;
            stage.gameObject.SetActive(false);
        }
        if (age >= .57f) Stop();
        return refresh;
    }

    //按实际材料区对齐蓄光框，屏幕比例变化时仍保持装备与光圈同心。
    private void Draw(float time)
    {
        var size = root.rect.size;
        if (size.x <= 0f || size.y <= 0f) return;
        float scale = Mathf.Min(size.x / 1920f, size.y / 1080f);
        stage.sizeDelta = size / scale;
        stage.localScale = new Vector3(scale, scale, 1f);
        shade.color = new Color(0, 0, 0, Mathf.SmoothStep(0, .70f, (time - .14f) / .13f));
        if (time < 1.2f)
        {
            Vector2 min = stage.InverseTransformPoint(materials.TransformPoint(materials.rect.min));
            Vector2 max = stage.InverseTransformPoint(materials.TransformPoint(materials.rect.max));
            back.Materials = new Rect(min, max - min);
        }
        back.Elapsed = front.Elapsed = time;
        //音效的冲击峰在起音后约 0.88 秒，对齐横向光束最亮的一帧。
        if (!soundPlayed && time >= .25f)
        {
            soundPlayed = true;
            LoopBGMManager.PlayUiOneShot(sound, "equip_levelup");
        }
        float lift = Mathf.SmoothStep(0, 1.18f, (time - 1.28f) / .12f) - Mathf.SmoothStep(0, .18f, (time - 1.40f) / .13f);
        for (int i = 0; i < count; i++)
        {
            float age = time - EquipmentGrowthLights.EntryTime(i);
            float pop = Mathf.SmoothStep(0, 1.08f, age / .14f) - Mathf.SmoothStep(0, .08f, (age - .14f) / .12f);
            items[i].anchoredPosition = EquipmentGrowthLights.Seat(i, count) + Vector2.down * (1f - pop) * 40f;
            items[i].localScale = Vector3.one * pop;
            lettering[i].rectTransform.localScale = Vector3.one * lift;
        }
        banner.localScale = new Vector3(1f, Mathf.SmoothStep(0, 1, (time - 1.61f) / .17f), 1f);
        subtitle.localScale = new Vector3(1f, Mathf.SmoothStep(0, 1, (time - 1.80f) / .14f), 1f);
    }

    //窗口被提前关闭时也一并释放遮罩和图片引用。
    internal void Stop() => root.gameObject.SetActive(false);
}
