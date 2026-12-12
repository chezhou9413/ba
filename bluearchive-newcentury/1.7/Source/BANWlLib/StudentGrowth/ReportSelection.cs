using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using BANWlLib.Warehouse;

namespace BANWlLib.StudentGrowth;

//保留本次选书数量，预览只读库存，确认时才扣款。
internal sealed class ReportSelection
{
    internal readonly WarehouseItemDef[] Reports = { WarehouseItemDef.Named("BANW_Huodongbaogao_A"),
        WarehouseItemDef.Named("BANW_Huodongbaogao_B"), WarehouseItemDef.Named("BANW_Huodongbaogao_C"),
        WarehouseItemDef.Named("BANW_Huodongbaogao_D") };
    internal readonly Dictionary<WarehouseItemDef, int> Counts = new();
    internal decimal Current;
    private readonly bool[] applicable = new bool[4];
    internal decimal Gain => Counts.Sum(p => p.Value * (decimal)p.Key.experience);
    internal decimal Target => Math.Min(StudentExperience.Limit, Current + Gain);
    internal int Credits => Counts.Sum(p => checked(p.Value * UnitCost(p.Key)));

    //按整本计价，最后一本超出经验上限的部分不影响单价。
    internal static int UnitCost(WarehouseItemDef report) =>
        WarehouseStock.Current.UpgradeCreditCost(UpgradeCreditCostDef.Current.reportCosts[report]);

    //换人或库存变化后按实际持有量和等级上限重新约束选择。
    internal void Bind(StudentData student)
    {
        Current = StudentExperience.Read(student);
        var previous = Reports.Select(r => Counts.GetValueOrDefault(r)).ToArray();
        Counts.Clear();
        for (int i = 0; i < Reports.Length; i++)
        {
            applicable[i] = student != null && WarehouseUse.Applies(Reports[i], student, out _);
            Add(i, previous[i]);
        }
    }

    //允许最后一本填满经验，避免整本都用不到的报告被扣除。
    internal int Room(int index)
    {
        var report = Reports[index];
        decimal gap = StudentExperience.Limit - Current - Gain;
        if (!applicable[index] || gap <= 0) return 0;
        decimal xp = (decimal)report.experience;
        decimal smallest = Counts.Keys.Aggregate(xp, (min, r) => Math.Min(min, (decimal)r.experience));
        int useful = (int)Math.Ceiling((gap + smallest) / xp) - 1;
        return Math.Max(0, Math.Min(WarehouseStock.Current.Count(report) - Counts.GetValueOrDefault(report), useful));
    }

    //点选和长按走同一条数量限制。
    internal bool Add(int index, int amount)
    {
        int added = Math.Min(Room(index), amount);
        if (added <= 0) return false;
        var report = Reports[index];
        Counts[report] = Counts.GetValueOrDefault(report) + added;
        return true;
    }

    //扣掉最后一本时也撤销这张卡的选中状态。
    internal void Remove(int index)
    {
        var report = Reports[index];
        int count = Counts.GetValueOrDefault(report);
        if (count <= 1) Counts.Remove(report);
        else Counts[report] = count - 1;
    }

    //优先选整本可用的高级报告，再用最低面额补齐最后差额。
    internal void Auto()
    {
        Counts.Clear();
        int balance = WarehouseStock.Current.CreditBalance;
        for (int i = Reports.Length - 1; i >= 0; i--)
        {
            int whole = (int)((StudentExperience.Limit - Target) / (decimal)Reports[i].experience);
            int price = UnitCost(Reports[i]);
            if (price > 0) whole = Math.Min(whole, (balance - Credits) / price);
            Add(i, whole);
        }
        for (int i = 0; i < Reports.Length && Target < StudentExperience.Limit; i++)
            if (balance - Credits >= UnitCost(Reports[i]) && Add(i, 1)) break;
    }

    //确认时核对整组数量，报告书和信用点一起结算。
    internal bool[] Use(StudentData student, out decimal before, out decimal after, out string message)
    {
        int[] requested = Reports.Select(r => Counts.GetValueOrDefault(r)).ToArray();
        var used = new bool[Reports.Length];
        var tracker = StudentRosterUtility.GetTracker();
        StudentRosterUtility.SyncStudentRuntimeState(tracker, student);
        Bind(student);
        before = after = Current;
        message = "";
        if (student == null || !tracker.HaveStudent.Contains(student) || !StudentIdentityUtility.TryGetStudentDef(student.DefName, out var def) ||
            !requested.SequenceEqual(Reports.Select(r => Counts.GetValueOrDefault(r))))
        {
            message = "可用数量已变化，请重新确认。";
            return used;
        }
        decimal gain = Gain;
        int cost = Credits;
        var stock = WarehouseStock.Current;
        if (!stock.TryExchange(Counts, null, () => WarehouseUse.ApplyReports(student, def, gain), cost))
        {
            message = stock.CreditBalance < cost ? "信用点不足。" : "报告书不足。";
            return used;
        }
        for (int i = 0; i < Reports.Length; i++) used[i] = requested[i] > 0;
        Counts.Clear();
        after = StudentExperience.Read(student);
        return used;
    }
}
