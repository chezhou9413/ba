using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.StudentEquipment;
using BANWlLib.Tool;
using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.StudentEquipment.EquipmentView;

namespace BANWlLib.StudentGrowth;

//绑定学生详情的升级页，预览和动效只展示项目实际的经验、属性与结算结果。
internal sealed class StudentLevelPanel : MonoBehaviour
{
    private readonly ReportSelection selection = new();
    private readonly Button[] books = new Button[4];
    private readonly Text[] owned = new Text[4], counts = new Text[4];
    private readonly Text[] stats = new Text[3], nextStats = new Text[3];
    private readonly GameObject[] marked = new GameObject[4], minus = new GameObject[4];
    private Text levelLabel, nextLevelLabel, expLabel, fee, hint;
    private Image currentFill, previewFill;
    private Button confirm, auto;
    private GameObject shortcut;
    private StudentData student;
    private GrowthStats attributes;
    private BaStudentDef reserveVoice;
    private Action refreshPortrait;
    private StudentLevelFeedback feedback;
    private decimal from, to;
    private bool dirty, submitting, landed;
    private string status;

    //控件、字号、点击区域、卡片和动效轨道都由预制体提供。
    internal static StudentLevelPanel Create(RectTransform parent, int index, StudentData student, Action refreshPortrait)
    {
        var rect = EquipmentView.Create("StudentLevelPanel", parent);
        rect.SetSiblingIndex(index);
        var page = rect.gameObject.AddComponent<StudentLevelPanel>();
        page.student = student;
        page.refreshPortrait = refreshPortrait;
        page.levelLabel = Text(rect, "Level");
        page.nextLevelLabel = Text(rect, "NextLevel");
        page.expLabel = Text(rect, "Experience/Value");
        page.currentFill = rect.Find("Experience/Current").GetComponent<Image>();
        page.previewFill = rect.Find("Experience/Preview").GetComponent<Image>();
        page.fee = Text(rect, "Fee");
        page.hint = Text(rect, "Hint");
        page.shortcut = rect.Find("Confirm/Shortcut").gameObject;
        page.confirm = Button(rect, "Confirm", page.Confirm);
        page.auto = Button(rect, "Auto", page.AutoSelect);
        page.LayoutCredits(rect);
        for (int i = 0; i < page.books.Length; i++)
        {
            int n = i;
            var card = rect.Find("Book" + i);
            page.books[i] = card.GetComponent<Button>();
            card.gameObject.AddComponent<ReportCardInput>().Select = amount => page.Add(n, amount);
            page.owned[i] = Text(card, "Owned");
            page.counts[i] = Text(card, "Count");
            //斜体末位会伸出右对齐边界，向卡内留白并允许笔画越过文字框。
            page.owned[i].rectTransform.anchoredPosition += new Vector2(-16, -4);
            page.owned[i].verticalOverflow = VerticalWrapMode.Overflow;
            WarehouseWidgets.FitLine(page.owned[i], 14);
            WarehouseWidgets.FitLine(page.counts[i], 16);
            page.marked[i] = card.Find("Selected").gameObject;
            page.minus[i] = Button(card, "Minus", () => page.Remove(n)).gameObject;
        }
        //第二行左侧显示治愈力，沿用预制体中的标签。
        Text(rect, "Stat2/Label").text = Text(rect, "Stat3/Label").text;
        rect.Find("Stat3").gameObject.SetActive(false);
        for (int i = 0; i < page.stats.Length; i++)
        {
            page.stats[i] = Text(rect, "Stat" + i + "/Value");
            page.nextStats[i] = Text(rect, "Stat" + i + "/Next");
        }
        return page;
    }

    //余额由顶栏显示，底栏在信用点图标旁单行显示所选报告书的总费用。
    private void LayoutCredits(RectTransform panel)
    {
        panel.Find("Balance").gameObject.SetActive(false);
        var band = (RectTransform)panel.Find("SilverBand");
        band.sizeDelta = new Vector2(400, 98);
        band.anchoredPosition = new Vector2(221, -730);
        panel.Find("Ticket").GetComponent<RectTransform>().anchoredPosition = new Vector2(68, -730);
        fee.rectTransform.sizeDelta = new Vector2(296, 56);
        fee.rectTransform.anchoredPosition = new Vector2(252, -730);
        WarehouseWidgets.FitBalance(fee, 44);
        auto.GetComponent<RectTransform>().anchoredPosition = new Vector2(494, -730.5f);
        var button = confirm.GetComponent<RectTransform>();
        button.sizeDelta = new Vector2(256, 115);
        button.anchoredPosition = new Vector2(695, -730.5f);
    }

    //切换到另一位学生时清除原选择和原学生的动效。
    internal void Bind(StudentData value)
    {
        if (value != student)
        {
            feedback?.Stop();
            selection.Counts.Clear();
            status = "";
        }
        student = value;
        if (gameObject.activeInHierarchy && feedback?.Playing != true) Reload();
    }

    //重新进入面板时读取当前库存与学生装备。
    private void OnEnable()
    {
        WarehouseStock.Current.Changed += InventoryChanged;
        Reload();
    }

    //库存通知可能来自本页结算，下一帧再读取最终余额。
    private void InventoryChanged()
    {
        dirty = true;
        status = "";
    }

    //离开面板时结束输入与演出，保留游戏已确认的进度。
    private void OnDisable()
    {
        WarehouseStock.Current.Changed -= InventoryChanged;
        if (feedback?.Playing == true) { feedback.Stop(); refreshPortrait(); }
        selection.Counts.Clear();
        status = "";
    }

    //销毁附在主画布上的特效对象。
    private void OnDestroy() => feedback?.Destroy();

    //重新计算玩家能使用的报告及自身的成长属性。
    private void Reload()
    {
        dirty = false;
        StudentRosterUtility.SyncStudentRuntimeState(StudentRosterUtility.GetTracker(), student);
        selection.Bind(student);
        attributes = student != null && StudentIdentityUtility.TryGetStudentDef(student.DefName, out var def)
            ? new GrowthStats(student, def) : null;
        Refresh();
    }

    //从仓库进入时预选一本对应报告书，消耗仍由本页确认。
    internal void PreviewReport(WarehouseItemDef item)
    {
        int index = Array.IndexOf(selection.Reports, item);
        if (index >= 0) Add(index, 1);
    }

    //用户调整材料后立即更新绿框、数量和经验预览。
    private bool Add(int index, int amount)
    {
        if (submitting || feedback?.Playing == true || !selection.Add(index, amount)) return false;
        status = "";
        Refresh();
        if (confirm.interactable) confirm.Select();
        return true;
    }

    //单击减号撤回一本。
    private void Remove(int index)
    {
        if (submitting || feedback?.Playing == true) return;
        selection.Remove(index);
        status = "";
        Refresh();
        if (confirm.interactable) confirm.Select();
    }

    //通过库存按高到低选书，保留选中状态给玩家确认。
    private void AutoSelect()
    {
        if (submitting || feedback?.Playing == true) return;
        selection.Auto();
        status = selection.Counts.Count == 0 && Enumerable.Range(0, books.Length).Any(i => selection.Room(i) > 0)
            ? "信用点不足，无法自动投入报告书。" : "";
        Refresh();
        if (confirm.interactable) confirm.Select();
    }

    //锁定输入后调用原有使用入口，只对成功入账的种类播放转移特效。
    private void Confirm()
    {
        if (submitting || feedback?.Playing == true || selection.Counts.Count == 0) return;
        submitting = true;
        try
        {
            feedback ??= new StudentLevelFeedback((RectTransform)transform);
            var used = selection.Use(student, out from, out to, out status);
            if (!used.Any(success => success)) { Reload(); return; }
            SetConfirmAvailable(false);
            landed = false;
            bool gainedLevel = StudentExperience.Level(to) > StudentExperience.Level(from);
            //清单会复用当前卡片，升级入账后立即通知它更新等级和排序。
            if (gainedLevel) StudentManualEvents.RaiseRefresh();
            reserveVoice = gainedLevel && student.StudentPawn?.Spawned != true &&
                StudentIdentityUtility.TryGetStudentDef(student.DefName, out var def) ? def : null;
            feedback.Play(used, gainedLevel);
        }
        finally { submitting = false; }
    }

    //确认后的数值变化与预制体中的汇聚、爆闪同步。
    private void Update()
    {
        if (feedback?.Playing == true)
        {
            float t = feedback.Progress();
            //两秒剪辑中的第 79 帧击中经验条，随后 15 帧播完入账。
            const float clipFrames = 120f, arrival = 79f / clipFrames;
            if (t >= arrival)
            {
                float part = Math.Clamp((t - arrival) * (clipFrames / 15f), 0f, 1f);
                decimal shown = from + (to - from) * (decimal)part;
                DrawExperience(shown, shown);
                if (!landed && part >= 1f)
                {
                    landed = true;
                    DrawStats(to, to);
                    refreshPortrait();
                    if (reserveVoice != null) StudentLevelFeedback.PlayReserveVoice(reserveVoice);
                }
            }
            if (t >= 1f) { feedback.Stop(); Reload(); }
            return;
        }
        if (dirty) Reload();
    }

    //绿条显示未提交的经验；跨级时显示目标等级内的进度。
    private void DrawExperience(decimal current, decimal target)
    {
        int before = StudentExperience.Level(current), after = StudentExperience.Level(target);
        levelLabel.text = attributes == null ? "—" : "Lv." + before;
        nextLevelLabel.text = after > before ? "→  Lv." + after : "";
        float actual = StudentExperience.Bar(current, out _);
        float preview = StudentExperience.Bar(target, out string caption);
        currentFill.fillAmount = attributes == null || after != before ? 0f : actual;
        previewFill.fillAmount = attributes == null ? 0f : preview;
        expLabel.text = attributes == null ? "—" : caption;
    }

    //只在跨级时显示对应装备与成长配置计算出的绿色新值。
    private void DrawStats(decimal current, decimal target)
    {
        int before = StudentExperience.Level(current), after = StudentExperience.Level(target);
        var oldValues = attributes?.At(before);
        var newValues = after == before ? null : attributes?.At(after);
        for (int i = 0; i < stats.Length; i++)
        {
            stats[i].text = oldValues?[i] ?? "—";
            nextStats[i].text = newValues == null ? "" : "→  " + newValues[i];
        }
    }

    //按钮状态同时控制底图颜色和空格提示。
    private void SetConfirmAvailable(bool available)
    {
        confirm.interactable = available;
        shortcut.SetActive(available);
    }

    //保持底栏、书卡与当前学生的仓库选择一致。
    private void Refresh()
    {
        int creditBalance = WarehouseStock.Current.CreditBalance;
        bool anyRoom = false;
        bool canAuto = false;
        for (int i = 0; i < books.Length; i++)
        {
            var report = selection.Reports[i];
            int selected = selection.Counts.GetValueOrDefault(report);
            books[i].interactable = selection.Room(i) > 0;
            anyRoom |= books[i].interactable;
            if ((books[i].interactable || selected > 0) && ReportSelection.UnitCost(report) <= creditBalance)
                canAuto = true;
            counts[i].text = selected.ToString();
            owned[i].text = "×" + (WarehouseStock.Current.Count(report) - selected);
            marked[i].SetActive(selected > 0);
            minus[i].SetActive(selected > 0);
        }
        bool ready = selection.Counts.Count > 0;
        int cost = selection.Credits;
        bool affordable = creditBalance >= cost;
        auto.interactable = canAuto;
        SetConfirmAvailable(ready && affordable);
        fee.text = cost.ToString("N0");
        fee.color = affordable ? Color.white : new Color32(255, 147, 140, 255);
        hint.text = !string.IsNullOrEmpty(status) ? status : student == null ? "尚未招募这名学生" :
            !affordable ? $"信用点不足，还差 {cost - creditBalance:N0}" :
            selection.Current >= StudentExperience.Limit ? "已达等级上限" : !anyRoom && !ready ? "没有可用的活动报告书" :
            ready ? $"本次经验  +{StudentExperience.Points(selection.Gain):N0} EXP" : "";
        hint.color = !affordable || !string.IsNullOrEmpty(status) ? new Color32(160, 68, 66, 255) : new Color32(64, 92, 108, 255);
        DrawExperience(selection.Current, selection.Target);
        DrawStats(selection.Current, selection.Target);
    }
}
