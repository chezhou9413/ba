using System;
using System.Collections.Generic;
using BANWlLib.mainUI.MonoComp;
using BANWlLib.mainUI.StudentManual;
using BANWlLib.StudentEquipment;
using newpro;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.Warehouse;

//只有多个适用学生时才显示选择窗口，数量与结算交由学生页面处理。
internal sealed class WarehouseUseDialog
{
    private const int StudentStep = 86;
    private readonly RectTransform page, content;
    private readonly GameObject picker;
    private readonly ScrollRect scroll;
    private readonly Action<string> showNotice;
    private readonly List<(RectTransform rect, Button button, Text label, Text status)> rows = new();
    private List<WarehouseStudentTarget> targets;
    private WarehouseItemDef item;
    private int start;

    //复用商店窗口样式和可滚动的学生列表。
    internal WarehouseUseDialog(RectTransform page, Action<string> showNotice)
    {
        this.page = page;
        this.showNotice = showNotice;
        var shade = Box(page, "选择使用道具的学生", 0, 0, 0, 0);
        Fill(shade);
        picker = shade.gameObject;
        var backdrop = Box(shade, "遮罩", 0, 0, 0, 0);
        Fill(backdrop);
        Click(Paint(backdrop, UiMapData.goumaiMack.GetComponent<Image>().color), GoBack);
        var panel = ShopWindow(shade, "选择学生", .84f, GoBack);
        var view = Box(panel, "学生列表视口", 44, 111, 724, 532);
        Paint(view, Paper);
        scroll = Scroll(view, out content);
        for (int i = 0; i < Math.Ceiling(view.rect.height / StudentStep) + 1; i++)
        {
            int slot = i;
            var row = Box(content, "学生", 4, 0, 690, 82);
            var button = Click(Paint(row, Color.clear), () => Pick(start + slot));
            var tab = Box(row, "姓名页签", 5, 2, 280, 78);
            var face = Picture(tab);
            button.targetGraphic = face;
            var label = TabLabel(tab, "", 28);
            FitLine(label, 18);
            ShopButtonPage.ApplyTabStyle(face, label, false);
            var status = Label(row, "", 302, 0, 365, 82, 26, TextAnchor.MiddleRight);
            FitLine(status, 18);
            rows.Add((row, button, label, status));
        }
        scroll.onValueChanged.AddListener(_ => DrawStudents());
        picker.SetActive(false);
    }

    //唯一适用学生直接打开详情，多人共用的道具先让玩家选择。
    internal void Open(WarehouseItemDef chosen)
    {
        item = chosen;
        if (!ReadTargets()) return;
        if (targets.Count == 1) { Navigate(targets[0]); return; }
        OpenLayer(picker);
        scroll.StopMovement();
        content.anchoredPosition = Vector2.zero;
        Layout();
        rows[0].button.Select();
    }

    //选择窗口内的名单也随库存变化，缺货时返回仓库原位置。
    internal void RefreshVisible()
    {
        if (picker.activeSelf && ReadTargets()) Layout();
    }

    //点选前重新核对道具和名册，避免已离开的学生继续显示。
    private bool ReadTargets()
    {
        targets = WarehouseStudentTarget.Find(item, out string hint);
        if (WarehouseStock.Current.Count(item) == 0) hint = "该道具已用完。";
        if (hint.Length == 0) return true;
        if (picker.activeSelf) GoBack();
        showNotice(hint);
        return false;
    }

    //按照实际人数收缩滚动范围，并保留仍然可见的位置。
    private void Layout()
    {
        float viewport = scroll.viewport.rect.height;
        float height = Math.Max(viewport, targets.Count * StudentStep);
        content.sizeDelta = new Vector2(content.sizeDelta.x, height);
        content.anchoredPosition = new Vector2(0, Math.Clamp(content.anchoredPosition.y, 0, height - viewport));
        DrawStudents();
    }

    //仅绘制视口附近的姓名和使用目标。
    private void DrawStudents()
    {
        if (!picker.activeInHierarchy || targets == null) return;
        start = Math.Max(0, (int)(content.anchoredPosition.y / StudentStep));
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            int index = start + i;
            row.rect.gameObject.SetActive(index < targets.Count);
            if (index >= targets.Count) continue;
            var target = targets[index];
            row.rect.anchoredPosition = new Vector2(4, -index * StudentStep);
            row.label.text = target.Definition.LabelCap;
            row.status.text = target.Upgrade is { } gear
                ? (StudentLoadout.Worn(target.Student, gear.series.slot)?.series == gear.series
                    ? $"{gear.series.label} → T{gear.tier}" : $"前往穿戴{gear.series.label}")
                : (target.Student.isGoing ? "出击中" : "待命");
        }
    }

    //按学生身份复核刚点的行，列表变化时不会误开另一名学生。
    private void Pick(int index)
    {
        var chosen = targets[index];
        if (!ReadTargets()) return;
        var current = targets.Find(t => t.Student == chosen.Student && t.Upgrade?.series == chosen.Upgrade?.series);
        if (current == null) { Layout(); return; }
        Navigate(current);
    }

    //收起仓库后进入手册，保留仓库的搜索条件、选中物品和滚动位置。
    private void Navigate(WarehouseStudentTarget chosen)
    {
        if (picker.activeSelf) GoBack();
        page.gameObject.SetActive(false);
        StudentDetailsLord.OpenWarehouseItem(chosen.Definition, item, chosen.Upgrade);
    }
}
