using System;
using System.Collections.Generic;
using BANWlLib.BaDef;
using BANWlLib.comp;
using BANWlLib.mainUI.pojo;
using BANWlLib.KindStats;
using BANWlLib.StudentEquipment;
using BANWlLib.StudentGrowth;
using BANWlLib.Tool;
using Verse;

namespace BANWlLib.Warehouse;

//按学生名册使用经验书和专属文字，待命学生也能积累养成进度。
internal static class WarehouseUse
{
    private static HediffDef Level => HediffDef.Named("BANW_LevelTrait");

    //取得道具适用的学生配置，区分同一学生的不同形态。
    internal static bool Applies(WarehouseItemDef item, StudentData data, out BaStudentDef def)
    {
        if (!StudentIdentityUtility.TryGetStudentDef(data.DefName, out def)) return false;
        return item.category switch
        {
            WarehouseCategory.Report => item.students.Contains(StudentIdentityUtility.GetStudentId(def)) || item.students.Contains(def.kindDef.defName),
            WarehouseCategory.Eleph => item.student == StudentIdentityUtility.GetStudentId(def) || item.student == def.kindDef.defName,
            _ => false
        };
    }

    //优先读取在外学生的实时进度，待命学生读取召回记录。
    private static float Experience(Pawn pawn, StudentSave save) => pawn == null
        ? Math.Max(0f, save?.StudentLv ?? 0f) : Math.Max(0f, pawnUtils.getStudentLvSeverity(pawn));

    //按目标剩余空间计算有实际效果的最大用量，最后一本允许填满等级上限。
    internal static int Capacity(WarehouseItemDef item, StudentData data, BaStudentDef def)
    {
        if (item.category == WarehouseCategory.Report)
        {
            var save = StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), data.DefName);
            decimal gap = Math.Max(0m, (decimal)Level.maxSeverity - (decimal)Experience(data.StudentPawn, save));
            return (int)Math.Ceiling(gap / (decimal)item.experience);
        }
        var props = def.kindDef.race.GetCompProperties<HumanIntPropertyCompProperties>();
        if (props == null) return 0;
        return Math.Max(0, props.maxValue - StudentStarProgress.Read(data, def));
    }

    //按当前阶级复核报价，神明文字和信用点足够时才整笔扣除并升星。
    internal static bool TryStarUp(StudentData selected, StudentStarProgress shown, out string message)
    {
        var tracker = StudentRosterUtility.GetTracker();
        var stock = WarehouseStock.Current;
        if (selected == null || !tracker.HaveStudent.Contains(selected) || !StudentIdentityUtility.TryGetStudentDef(selected.DefName, out var def))
        {
            message = "当前学生不在名册中。";
            return false;
        }
        StudentRosterUtility.SyncStudentRuntimeState(tracker, selected);
        var current = new StudentStarProgress(selected, def);
        var item = current.Material;
        int count = current.Needed;
        if (item == null || count <= 0 || item != shown.Material || current.Rank != shown.Rank ||
            count != shown.Needed || current.Credits != shown.Credits || count > Capacity(item, selected, def))
        {
            message = "升星条件已变化，请重新确认。";
            return false;
        }

        bool taken = stock.TryExchange(new Dictionary<WarehouseItemDef, int> { [item] = count }, null,
            () => ApplyEleph(selected, def, count), current.Credits);
        message = taken ? "" : stock.CreditBalance < current.Credits ? "信用点不足。" : "神明文字不足。";
        return taken;
    }

    //记录文字投入，并在跨阶时同步名册星数和地图属性。
    private static void ApplyEleph(StudentData student, BaStudentDef def, int count)
    {
        var save = StudentRosterUtility.GetOrCreateStudentSave(student, def);
        var pawn = student.StudentPawn;
        var extra = pawn?.GetComp<HumanIntPropertyComp>();
        save.StudentExtra = (extra?.CustomIntValue ?? save.StudentExtra) + count;
        extra?.SetValue(save.StudentExtra);
        save.CurrentStarLevel = StudentStarProgress.RankAt(
            def.kindDef.race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds, save.StudentExtra);
        if (save.CurrentStarLevel == 5) EquipmentBonuses.Sync(student);
        if (pawn != null) HealthScaleCache.Invalidate(pawn);
    }

    //仓库与详情页使用同一条经验入账路径，混合报告合并后只更新一次学生。
    internal static void ApplyReports(StudentData selected, BaStudentDef def, decimal gain)
    {
        var pawn = selected.StudentPawn;
        var save = StudentRosterUtility.GetOrCreateStudentSave(selected, def);
        float severity = (float)Math.Min((decimal)Level.maxSeverity, (decimal)Experience(pawn, save) + gain);
        int oldLevel = selected.StudentLv;
        save.StudentLv = severity;
        selected.StudentLv = save.StudentLvInt = Level.StageAtSeverity(severity) + 1;
        if (pawn == null) return;
        pawnUtils.SetStudentLv(pawn, severity);
        if (pawn.Spawned && selected.StudentLv > oldLevel) pawn.GetComp<LevelVisualComp>()?.playLeveleff();
    }
}
