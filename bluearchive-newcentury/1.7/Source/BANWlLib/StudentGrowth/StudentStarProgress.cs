using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using BANWlLib.Warehouse;
using Verse;

namespace BANWlLib.StudentGrowth;

//详情、仓库与立绘使用同一份阶级阈值和学生文字进度。
internal sealed class StudentStarProgress
{
    internal readonly WarehouseItemDef Material;
    internal readonly int Rank, Maximum, Needed;

    //按现有进度计算升到下一阶的实际缺口，已投入的文字仍然有效。
    internal StudentStarProgress(StudentData student, BaStudentDef def)
    {
        var race = def.kindDef.race;
        var limits = race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds;
        int progress = Read(student, def);
        Rank = RankAt(limits, progress);
        Maximum = Math.Clamp(limits?.Count ?? 1, 1, 5);
        if (Rank < Maximum) Needed = limits[Rank] - progress;
        Material = DefDatabase<WarehouseItemDef>.AllDefsListForReading.FirstOrDefault(item =>
            item.category == WarehouseCategory.Eleph &&
            (item.student == StudentIdentityUtility.GetStudentId(def) || item.student == def.kindDef.defName));
    }

    //读取待命名册或地图上的实时值。
    internal static int Read(StudentData student, BaStudentDef def) =>
        student?.StudentPawn?.GetComp<HumanIntPropertyComp>()?.CustomIntValue ??
        StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), StudentIdentityUtility.GetStudentId(def))?.StudentExtra ??
        def.kindDef.race.GetCompProperties<HumanIntPropertyCompProperties>()?.defaultValue ?? 0;

    //与地图阶级计算共用同一规则，低于首个阈值时为一阶。
    internal static int RankAt(List<int> limits, int progress) =>
        Math.Max(1, (limits?.FindLastIndex(threshold => progress >= threshold) ?? -1) + 1);

    //已拥有的学生显示实际阶级，未招募学生保留图鉴的初始星数。
    internal static int Display(StudentData student, BaStudentDef def) =>
        student == null ? Math.Max(1, def.baStudentData.StarCont) :
        RankAt(def.kindDef.race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds, Read(student, def));
}
