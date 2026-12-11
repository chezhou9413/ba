using System;
using System.Collections.Generic;
using BANWlLib.BaDef;
using BANWlLib.comp;
using BANWlLib.mainUI.pojo;
using BANWlLib.KindStats;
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
        var pawn = data.StudentPawn;
        var save = StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), data.DefName);
        if (item.category == WarehouseCategory.Report)
        {
            decimal gap = Math.Max(0m, (decimal)Level.maxSeverity - (decimal)Experience(pawn, save));
            return (int)Math.Ceiling(gap / (decimal)item.experience);
        }
        var props = def.kindDef.race.GetCompProperties<HumanIntPropertyCompProperties>();
        if (props == null) return 0;
        int used = pawn == null ? save?.StudentExtra ?? props.defaultValue : pawn.GetComp<HumanIntPropertyComp>().CustomIntValue;
        return Math.Max(0, props.maxValue - used);
    }

    //由神秘解放页确认文字消耗，重新核对学生归属与实际库存。
    internal static bool TryUseEleph(WarehouseItemDef item, StudentData selected, int requested, out string message)
    {
        var tracker = StudentRosterUtility.GetTracker();
        var stock = WarehouseStock.Current;
        if (requested < 1 || stock.Count(item) < requested)
        {
            message = "库存已变动，请重新选择数量。";
            return false;
        }
        if (item.category != WarehouseCategory.Eleph || selected == null || !tracker.HaveStudent.Contains(selected) || !Applies(item, selected, out var def))
        {
            message = "当前没有可使用该道具的学生。";
            return false;
        }
        StudentRosterUtility.SyncStudentRuntimeState(tracker, selected);
        int count = Math.Min(requested, Capacity(item, selected, def));
        if (count == 0)
        {
            message = "这名学生已达到上限。";
            return false;
        }

        bool taken = stock.TryExchange(new Dictionary<WarehouseItemDef, int> { [item] = count }, null,
            () => ApplyEleph(selected, def, count));
        if (!taken)
        {
            message = "道具库存不足。";
            return false;
        }
        message = "已为" + def.LabelCap + "使用" + item.LabelCap + " ×" + count;
        return true;
    }

    //记录文字投入，并在跨阶时同步名册星数和地图属性。
    private static void ApplyEleph(StudentData student, BaStudentDef def, int count)
    {
        var save = Progress(student, def);
        var pawn = student.StudentPawn;
        var extra = pawn?.GetComp<HumanIntPropertyComp>();
        save.StudentExtra = (extra?.CustomIntValue ?? save.StudentExtra) + count;
        extra?.SetValue(save.StudentExtra);
        save.CurrentStarLevel = StudentStarProgress.RankAt(
            def.kindDef.race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds, save.StudentExtra);
        if (pawn != null) HealthScaleCache.Invalidate(pawn);
    }

    //仓库与详情页使用同一条经验入账路径，混合报告合并后只更新一次学生。
    internal static void ApplyReports(StudentData selected, BaStudentDef def, decimal gain)
    {
        var pawn = selected.StudentPawn;
        var save = Progress(selected, def);
        float severity = (float)Math.Min((decimal)Level.maxSeverity, (decimal)Experience(pawn, save) + gain);
        int oldLevel = selected.StudentLv;
        save.StudentLv = severity;
        selected.StudentLv = save.StudentLvInt = Level.StageAtSeverity(severity) + 1;
        if (pawn == null) return;
        pawnUtils.SetStudentLv(pawn, severity);
        if (pawn.Spawned && selected.StudentLv > oldLevel) pawn.GetComp<LevelVisualComp>()?.playLeveleff();
    }

    //沿用待命或出击记录，首次培养时补齐名册存档。
    private static StudentSave Progress(StudentData selected, BaStudentDef def)
    {
        var tracker = StudentRosterUtility.GetTracker();
        var save = StudentRosterUtility.GetStudentSave(tracker, selected.DefName);
        if (save != null) return save;
        if (selected.StudentPawn != null) save = StudentRosterUtility.GetOrCreateStudentSave(selected.StudentPawn);
        if (save != null) return save;
        var props = def.kindDef.race.GetCompProperties<HumanIntPropertyCompProperties>();
        save = new StudentSave(StudentIdentityUtility.GetStudentId(def), 0f, selected.StudentLv, props?.defaultValue ?? 0,
            Math.Max(1, def.baStudentData.StarCont), new Dictionary<string, int>());
        tracker.studentSaves.Add(save);
        return save;
    }
}
