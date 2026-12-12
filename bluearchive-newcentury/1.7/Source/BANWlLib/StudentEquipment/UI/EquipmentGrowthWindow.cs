using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.MonoComp;
using BANWlLib.mainUI.pojo;
using BANWlLib.Warehouse;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.StudentEquipment.EquipmentView;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.StudentEquipment;

//装备成长弹窗保留本次选择，去商店补货后可直接回来继续。
internal sealed class EquipmentGrowthWindow : MonoBehaviour
{
    private RectTransform body;
    private EquipmentItemList materials;
    private readonly Dictionary<WarehouseItemDef, (RectTransform icon, Image face)> materialCards = new();
    private readonly RectTransform[] equippedRows = new RectTransform[4];
    private readonly GameObject[] emptyRows = new GameObject[4];
    private readonly EquipmentGrowthFeedback[] feedback = new EquipmentGrowthFeedback[4];
    private readonly Button[] minus = new Button[4], plus = new Button[4], maximum = new Button[4];
    private ScrollRect materialScroll;
    private AudioSource resultSound;
    private Button confirm;
    private Text balance, fee;
    private EquipmentGrowthModeToggle modeToggle;
    private EquipmentGrowthPlan plan;
    private bool batch = true, shortagesOnly, dirty, inputLocked;
    private int shopIndex = -1, creditBalance;
    private float? resultStartedAt;
    private float resultDuration;

    //遮罩平铺画布，窗口始终保持原图比例。
    internal static EquipmentGrowthWindow Create(GameObject equipmentPage)
    {
        var shade = EquipmentView.Create("EquipmentGrowthWindow", UiMapData.mainUI.transform);
        var window = shade.gameObject.AddComponent<EquipmentGrowthWindow>();
        window.body = (RectTransform)shade.Find("Dialog");
        //升阶尾音比弹窗动画稍长，挂在下层装备页上让它自然播完。
        window.resultSound = equipmentPage.AddComponent<AudioSource>();
        window.Build();
        return window;
    }

    //四个槽和材料滚动区都取自预制体。
    private void Build()
    {
        var template = (RectTransform)body.Find("FeedbackTrack");
        for (int i = 0; i < equippedRows.Length; i++)
        {
            int slot = i;
            var seat = body.Find("EquipmentRows/Slot" + i);
            var row = equippedRows[i] = (RectTransform)seat.Find("Equipped");
            emptyRows[i] = seat.Find("Empty").gameObject;
            var track = i == 0 ? template : RimUnity.Object.Instantiate(template, body, false);
            feedback[i] = new EquipmentGrowthFeedback(row, track);
            minus[i] = EditButton(row, "Minus", () => Adjust(slot, -1));
            plus[i] = EditButton(row, "Plus", () => Adjust(slot, 1));
            maximum[i] = EditButton(row, "Maximum", () => { plan.Maximize(slot, batch); Refresh(); });
        }
        materialScroll = body.Find("Materials").GetComponent<ScrollRect>();
        materials = new EquipmentItemList(materialScroll.content, (RectTransform)body.Find("MaterialTemplate"), null, Shop);
        EditButton(body, "Close", GoBack);
        var mode = EditButton(body, "Mode", ChangeMode);
        modeToggle = new EquipmentGrowthModeToggle(mode.transform);
        EditButton(body, "Filter", () => { shortagesOnly = !shortagesOnly; Refresh(); });
        confirm = EditButton(body, "Confirm", ConfirmGrowth);
        balance = Text(body, "Credits");
        fee = Text(body, "CreditBar/Cost");
        LayoutCredits();
    }

    //将材料列表与状态提示之间的空间分给余额和消耗，避免两行互相覆盖。
    private void LayoutCredits()
    {
        var bar = (RectTransform)body.Find("CreditBar");
        bar.anchoredPosition = new Vector2(837, -624);
        bar.sizeDelta = new Vector2(404, 88);
        ((RectTransform)bar.Find("Ticket")).anchoredPosition = new Vector2(46, -44);
        balance.rectTransform.sizeDelta = new Vector2(298, 56);
        balance.rectTransform.anchoredPosition = new Vector2(1071, -653);
        FitBalance(balance, 44);
        fee.rectTransform.anchoredPosition = new Vector2(234, -71);
        FitLine(fee, 14);
    }

    //结算时拦住鼠标和键盘操作，让其余按钮保持当前颜色。
    private Button EditButton(Transform parent, string path, Action action)
        => Button(parent, path, action, () => !inputLocked);

    //从装备栏打开时直接列出下一阶费用，从商店返回时沿用原方案。
    internal void Open(StudentData student, EquipmentSlot selectedSlot, int targetTier)
    {
        plan = new EquipmentGrowthPlan(student);
        if (targetTier > 0) plan.Set((int)selectedSlot, targetTier, true);
        else plan.PreviewNext(selectedSlot);
        batch = true;
        shortagesOnly = false;
        OpenLayer(gameObject);
        materialScroll.verticalNormalizedPosition = 1f;
    }

    //返回本页时恢复原有页面层级，并读取购买后的实际余额。
    private void OnEnable()
    {
        if (shopIndex >= 0)
        {
            UiMapData.mainUI.transform.Find("shangdian").SetSiblingIndex(shopIndex);
            UiMapData.isOpenShop = false;
            shopIndex = -1;
        }
        WarehouseStock.Current.Changed += MarkDirty;
        Refresh(true);
    }

    //离开时清除光轨与输入锁，已确认的装备由库存结算保留。
    private void OnDisable()
    {
        WarehouseStock.Current.Changed -= MarkDirty;
        foreach (var effect in feedback) effect.Stop();
        resultStartedAt = null;
        inputLocked = false;
    }

    //合并同一帧内的多笔库存变化。
    private void MarkDirty() => dirty = true;

    //暂停游戏也会播放升阶反馈，预览期间随仓库变化刷新费用。
    private void LateUpdate()
    {
        if (resultStartedAt.HasValue)
        {
            float elapsed = Time.unscaledTime - resultStartedAt.Value;
            for (int i = 0; i < equippedRows.Length; i++)
                if (feedback[i].Playing && feedback[i].Advance(elapsed))
                    ShowGear(i, plan.Start[i].series.At(plan.Targets[i]), plan.Targets[i]);
            if (elapsed >= resultDuration && MonoComp_BackButton.instance.backObj == gameObject) GoBack();
            return;
        }
        if (dirty) Refresh();
        foreach (var effect in feedback) effect.UpdatePreview();
    }

    //单件模式只保留一条目标，批量模式允许同时为四格选阶。
    private void ChangeMode()
    {
        batch = !batch;
        if (!batch)
        {
            int slot = Array.FindIndex(plan.Start, g => g != null && plan.Targets[(int)g.series.slot] > g.tier);
            if (slot >= 0) plan.Set(slot, plan.Targets[slot], false);
        }
        Refresh();
    }

    //左右箭头仅修改预览，允许查看买不起的下一阶。
    private void Adjust(int slot, int delta)
    {
        plan.Set(slot, plan.Targets[slot] + delta, batch);
        Refresh();
    }

    //装备行按当前方案预览阶数，底部按整份方案计算支付状态。
    private void Refresh(bool snap = false)
    {
        dirty = false;
        RefreshBalance();
        for (int i = 0; i < equippedRows.Length; i++) RefreshRow(i, snap);
        modeToggle.Set(batch);
        body.Find("Filter/Tick").gameObject.SetActive(shortagesOnly);
        BindMaterials();
        int cost = plan.Credits;
        fee.text = $"消耗 {cost:N0} 信用点";
        fee.color = creditBalance < cost ? new Color32(255, 147, 140, 255) : new Color32(206, 227, 242, 255);
        bool missingDesigns = plan.Materials.Any(p => WarehouseStock.Current.Count(p.Key) < p.Value);
        confirm.interactable = plan.HasChanges && !missingDesigns && creditBalance >= cost;
        Text(body, "Confirm/Caption").text = batch ? "一次成长" : "确认成长";
        string status = missingDesigns ? "仓库设计图不足" : "";
        if (creditBalance < cost)
            status += (missingDesigns ? "，" : "") + $"信用点还差 {cost - creditBalance:N0}";
        Text(body, "Status").text = status;
    }

    //打开面板和结算后都显示仓库中的信用点余额。
    private void RefreshBalance()
    {
        creditBalance = WarehouseStock.Current.CreditBalance;
        balance.text = creditBalance.ToString("N0");
    }

    //槽框始终占据原位，空槽只显示居中的 Empty，已穿戴的槽才绑定升阶控件。
    private void RefreshRow(int index, bool snap)
    {
        var gear = plan.Start[index];
        equippedRows[index].gameObject.SetActive(gear != null);
        emptyRows[index].SetActive(gear == null);
        if (gear == null) return;

        int current = gear.tier;
        int target = plan.Targets[index];
        int limit = gear.series.tiers.Count;
        ShowGear(index, gear, target);
        feedback[index].SetTiers(current, target, limit, snap);
        minus[index].interactable = target > current;
        plus[index].interactable = target < limit;
        maximum[index].interactable = current < limit;
    }

    //预览和光束抵达后都从同一件装备读取成品图、名称和阶标。
    private void ShowGear(int index, WarehouseItemDef gear, int target)
    {
        var row = equippedRows[index];
        var frame = row.Find("Frame");
        Icon(frame, gear);
        Text(frame, "TierBadge/Label").text = $"T{gear.tier}";
        Text(row, "Name").text = gear.label;
        Text(row, "Category").text = gear.series.label;
        int limit = gear.series.tiers.Count;
        Text(row, "Target").text = gear.tier == limit ? $"T{gear.tier}（满阶）" :
            target > gear.tier ? $"T{gear.tier} → T{target}" : $"T{gear.tier} / T{limit}";
    }

    //按稀有度显示卡框和实有数量，四列以外的材料可滚动查看。
    private void BindMaterials()
    {
        materialCards.Clear();
        int index = 0;
        foreach (var pair in plan.Materials.OrderBy(p => p.Key.defName, StringComparer.Ordinal))
        {
            var material = pair.Key;
            int have = WarehouseStock.Current.Count(material);
            bool missing = have < pair.Value;
            if (shortagesOnly && !missing) continue;
            var cell = materials.Bind(index++, material, missing);
            var gold = cell.Find("Gold").GetComponent<Image>();
            var purple = cell.Find("Purple").GetComponent<Image>();
            gold.gameObject.SetActive(material.frame == WarehouseFrame.Gold);
            purple.gameObject.SetActive(material.frame == WarehouseFrame.Purple);
            Icon(cell, material);
            var face = material.frame switch
            {
                WarehouseFrame.Gold => gold,
                WarehouseFrame.Purple => purple,
                _ => cell.GetComponent<Image>()
            };
            materialCards.Add(material, ((RectTransform)cell.Find("Icon"), face));
            var amount = Text(cell, "Amount");
            amount.text = $"{have:N0} / {pair.Value:N0}";
            amount.color = missing ? new Color32(255, 136, 127, 255) : new Color32(255, 226, 112, 255);
        }
        materials.Finish(index);
        Text(body, "MaterialCount").text = plan.Materials.Count > 0 ? "持有 / 所需" : "";
        var empty = Text(body, "EmptyMessage");
        empty.gameObject.SetActive(index == 0);
        if (index > 0) return;
        if (plan.Materials.Count > 0) empty.text = "所需设计图已备齐";
        else if (plan.Start.Any(EquipmentGrowthPlan.CanUpgrade)) empty.text = "点装备右侧的箭头，查看下一阶所需材料";
        else empty.text = plan.Start.Any(gear => gear != null) ? "已穿戴的装备均已满阶" : "请先给学生穿戴装备";
    }

    //点击时按整份方案复核缺口，材料仍不足才打开对应商品。
    private void Shop(WarehouseItemDef item)
    {
        if (inputLocked || WarehouseStock.Current.Count(item) >= plan.Materials.GetValueOrDefault(item)) return;
        BAUiClick.Play();
        if (!shotlord.ShowProduct(item.defName))
        {
            Text(body, "Status").text = "商店暂无此材料";
            return;
        }
        var shop = UiMapData.mainUI.transform.Find("shangdian");
        shopIndex = shop.GetSiblingIndex();
        shop.SetSiblingIndex(UiMapData.mainUI.transform.Find("cangku").GetSiblingIndex());
        gameObject.SetActive(false);
    }

    //先锁定提交并核实付款，只有成交的行才播放升阶反馈。
    private void ConfirmGrowth()
    {
        inputLocked = true;
        try
        {
            if (plan.Confirm()) { PlayResult(); return; }
            if (!StudentLoadout.Owned(plan.Student)) { GoBack(); return; }
            if (plan.MatchesWornEquipment()) { Refresh(); return; }
            plan = new EquipmentGrowthPlan(plan.Student);
            Refresh(true);
            Text(body, "Status").text = "穿戴装备已变化，请重新选择目标阶数";
        }
        finally { inputLocked = resultStartedAt.HasValue; }
    }

    //整批升阶共用一次音效，各槽依次发射设计图，同一张材料卡只亮一次。
    private void PlayResult()
    {
        resultStartedAt = Time.unscaledTime;
        LoopBGMManager.PlayUiOneShot(resultSound, "equip_levelup");
        RefreshBalance();
        materialScroll.StopMovement();
        var litSources = new HashSet<Image>();
        float delay = 0f;
        for (int i = 0; i < equippedRows.Length; i++)
        {
            var gear = plan.Start[i];
            int target = plan.Targets[i];
            if (gear == null || target <= gear.tier) continue;
            var costs = gear.series.tiers[target - 1].GetModExtension<EquipmentUpgradeCost>().items;
            var (source, face, blueprint) = MaterialSource(costs.Keys);
            feedback[i].Play(source, blueprint, delay, litSources.Add(face) ? face : null);
            resultDuration = delay + EquipmentGrowthFeedback.Duration;
            delay += .10f;
        }
        Text(body, "Confirm/Caption").text = "升阶成功";
    }

    //材料被筛掉或滚出视口时，从玩家刚点过的确认按钮发出光束。
    private (RectTransform source, Image face, WarehouseItemDef blueprint) MaterialSource(IEnumerable<WarehouseItemDef> costs)
    {
        var viewport = materialScroll.viewport;
        foreach (var material in costs)
        {
            if (!materialCards.TryGetValue(material, out var card)) continue;
            var icon = card.icon;
            if (viewport.rect.Contains(viewport.InverseTransformPoint(icon.TransformPoint(icon.rect.center))))
                return (icon, card.face, material);
        }
        return (confirm.image.rectTransform, confirm.image, costs.First());
    }
}
