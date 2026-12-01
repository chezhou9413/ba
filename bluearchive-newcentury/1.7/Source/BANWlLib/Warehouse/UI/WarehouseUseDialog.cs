using System;
using System.Collections.Generic;
using BANWlLib.BaDef;
using BANWlLib.mainUI.Images;
using BANWlLib.mainUI.MonoComp;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using newpro;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.Warehouse;

//选择一名已招募的适用学生，然后一次结算确认的道具数量。
internal sealed class WarehouseUseDialog
{
    private const int StudentStep = 86;
    private readonly GameObject overlay, picker;
    private readonly Text name, balance, hint, targetLabel;
    private readonly Image icon, frame;
    private readonly Button min, minus, plus, max, cancel, confirm;
    private readonly WarehouseInput input;
    private readonly ScrollRect studentsScroll;
    private readonly RectTransform studentsContent;
    private readonly List<(StudentData data, BaStudentDef def)> students = new();
    private readonly List<(RectTransform rect, Button button, Text label, Text status)> choices = new();
    private readonly Action<string> completed;
    private WarehouseItemDef item;
    private int target, start;

    //建立遮罩、数量栏、目标选择和确认按钮。
    internal WarehouseUseDialog(RectTransform page, Action<string> completed)
    {
        this.completed = completed;
        var shade = Box(page, "使用道具", 0, 0, 0, 0);
        Fill(shade);
        overlay = shade.gameObject;
        var scrim = UiMapData.goumaiMack.GetComponent<Image>().color;
        Paint(shade, scrim, true);
        var body = ShopWindow(shade, "使用道具", 1f, GoBack);
        var band = Box(body, "道具资料", 35, 119, 742, 157);
        ShopItemBand(band);
        frame = Picture(Box(band, "物品框", 6, 8, 174, 141));
        icon = ItemIcon(frame.rectTransform);
        name = Label(band, "", 198, 21, 524, 62, 36, TextAnchor.MiddleLeft);
        FitLine(name, 23);
        balance = Label(band, "", 198, 89, 524, 47, 27, TextAnchor.MiddleLeft);

        Label(body, "使用数量", 52, 298, 151, 62, 30, TextAnchor.MiddleLeft);
        min = IconButton(body, "min", 205, 298, 83, 60, () => SetAmount(1));
        minus = IconButton(body, "－", 294, 298, 65, 60, () => SetAmount(Math.Max(1, Requested() - 1)));
        input = WarehouseInput.Create(Box(body, "输入数量", 365, 299, 224, 58), "", 24, true);
        input.Field.onValueChanged.AddListener(_ => RefreshBalance());
        plus = IconButton(body, "+1", 595, 298, 65, 60, () => SetAmount((int)Math.Min((long)Requested() + 1, Available)));
        max = IconButton(body, "max1", 666, 298, 83, 60, () => SetAmount(Available));
        Label(body, "使用对象", 52, 373, 151, 64, 30, TextAnchor.MiddleLeft);
        var choose = Box(body, "使用对象", 205, 373, 544, 64);
        Click(Paint(choose, Color.clear), OpenPicker);
        targetLabel = Label(choose, "", 0, 0, 345, 64, 32, TextAnchor.MiddleLeft, DetailBlue);
        FitLine(targetLabel, 22);
        ShopAction(choose, "quxiao", "选择学生", 360, 2, 184, OpenPicker);
        hint = Label(body, "", 40, 445, 732, 60, 27, style: FontStyle.Normal);
        cancel = ShopAction(body, "quxiao", "取消", 35, 517.5f, 357, GoBack);
        confirm = ShopAction(body, "goumai", "确认", 420, 517.5f, 357, Confirm);

        var selectLayer = Box(shade, "学生列表", 0, 0, 0, 0);
        Fill(selectLayer);
        picker = selectLayer.gameObject;
        var backdrop = Box(selectLayer, "遮罩", 0, 0, 0, 0);
        Fill(backdrop);
        Click(Paint(backdrop, scrim), GoBack);
        var panel = ShopWindow(selectLayer, "选择学生", .84f, GoBack);
        var view = Box(panel, "学生列表视口", 44, 111, 724, 532);
        Paint(view, Paper);
        studentsScroll = Scroll(view, out studentsContent);
        for (int i = 0; i < Math.Ceiling(view.rect.height / StudentStep) + 1; i++)
        {
            int slot = i;
            var row = Box(studentsContent, "学生", 4, 0, 690, 82);
            var button = Click(Paint(row, Color.clear), () => Pick(start + slot));
            var tab = Box(row, "姓名页签", 5, 2, 280, 78);
            button.targetGraphic = Picture(tab);
            var label = Label(tab, "", 17, 0, 246, 78, 28, style: FontStyle.Italic);
            FitLine(label, 18);
            var status = Label(row, "", 302, 0, 365, 82, 26, TextAnchor.MiddleRight);
            choices.Add((row, button, label, status));
        }
        studentsScroll.onValueChanged.AddListener(_ => DrawStudents());
        picker.SetActive(false);
        overlay.SetActive(false);
    }

    private int Available => WarehouseStock.Current.Count(item);

    //打开时重新从名册挑选学生，已满的目标仍可在列表中看到。
    internal void Open(WarehouseItemDef chosen)
    {
        item = chosen;
        students.Clear();
        var roster = StudentRosterUtility.GetTracker();
        foreach (var data in roster.HaveStudent)
            if (WarehouseUse.Applies(item, data, out var def)) students.Add((data, def));
        students.Sort((a, b) => StringComparer.CurrentCulture.Compare(a.def.LabelCap.ToString(), b.def.LabelCap.ToString()));
        target = students.FindIndex(s => WarehouseUse.Capacity(item, s.data, s.def) > 0);
        name.text = item.LabelCap;
        Skin(frame, item.FrameImage);
        BAUIImageCache.SetImage(icon, item.iconPath);
        picker.SetActive(false);
        OpenLayer(overlay);
        SetAmount(1);
        cancel.Select();
    }

    //超出整数范围的输入按当前整数上限处理，空白允许用户继续输入。
    private int Requested() => long.TryParse(input.Field.text, out long n) ? (int)Math.Clamp(n, 0, int.MaxValue) : 0;

    //快捷键和数量两端都即时刷新所用图像。
    private void SetAmount(int n)
    {
        input.Field.SetTextWithoutNotify(n.ToString());
        RefreshBalance();
    }

    //保留用户选择的总量，在确认前显示受学生上限约束的实际消耗。
    internal void RefreshBalance()
    {
        if (!overlay.activeSelf || item == null) return;
        int requested = Requested(), available = Available;
        int capacity = target < 0 ? 0 : WarehouseUse.Capacity(item, students[target].data, students[target].def);
        balance.text = "持有数量  " + available;
        targetLabel.text = target < 0 ? "暂无可用学生" : students[target].def.LabelCap.ToString();
        State(min, requested > 1, "min", "min2");
        State(minus, requested > 1, "－", "－2");
        State(plus, requested < available, "+1", "+");
        State(max, available > 0 && requested != available, "max1", "max");
        confirm.interactable = requested > 0 && requested <= available && capacity > 0;
        int actual = Math.Min(capacity, requested);
        hint.text = requested > available ? "库存不足，请重新选择数量。" : requested == 0 ? "请输入使用数量。" :
            capacity == 0 ? "没有可使用该道具的目标。" : "本次消耗 " + actual + "，使用后库存 " + (available - actual);
    }

    //切换到素材自带的彩色或灰色状态。
    private static void State(Button button, bool enabled, string on, string off)
    {
        button.interactable = enabled;
        Skin((Image)button.targetGraphic, enabled ? on : off);
    }

    //将可滚动的目标名单定位到当前学生。
    private void OpenPicker()
    {
        OpenLayer(picker);
        float viewport = studentsScroll.viewport.rect.height;
        float height = Math.Max(viewport, students.Count * StudentStep);
        studentsContent.sizeDelta = new Vector2(studentsContent.sizeDelta.x, height);
        studentsContent.anchoredPosition = new Vector2(0, Math.Clamp(Math.Max(0, target) * StudentStep, 0, height - viewport));
        studentsScroll.StopMovement();
        DrawStudents();
        if (target >= 0) choices[target - start].button.Select();
    }

    //即使有上百名学生，也只绑定视口中的姓名行。
    private void DrawStudents()
    {
        start = Math.Max(0, (int)(studentsContent.anchoredPosition.y / StudentStep));
        for (int i = 0; i < choices.Count; i++)
        {
            var row = choices[i];
            int index = start + i;
            row.rect.gameObject.SetActive(index < students.Count);
            if (index >= students.Count) continue;
            var s = students[index];
            row.rect.anchoredPosition = new Vector2(4, -index * StudentStep);
            row.button.interactable = WarehouseUse.Capacity(item, s.data, s.def) > 0;
            row.label.text = s.def.LabelCap;
            row.status.text = (s.data.isGoing ? "出击中" : "待命") + (row.button.interactable ? "" : "　已满");
            ShopButtonPage.ApplyTabStyle((Image)row.button.targetGraphic, row.label, index == target);
        }
    }

    //改换对象时保留输入数量，重新计算实际消耗。
    private void Pick(int index)
    {
        target = index;
        GoBack();
        RefreshBalance();
    }

    //只在玩家确认时提交，失败时把具体原因留在窗口内。
    private void Confirm()
    {
        if (target < 0) return;
        if (!WarehouseUse.TryUse(item, students[target].data, Requested(), out string message))
        {
            RefreshBalance();
            hint.text = message;
            return;
        }
        GoBack();
        completed(message);
    }
}
