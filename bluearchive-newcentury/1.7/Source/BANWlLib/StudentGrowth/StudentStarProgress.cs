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
    internal readonly int Rank, Maximum, Needed, Credits;

    //按现有进度计算升到下一阶的实际缺口，已投入的文字仍然有效。
    internal StudentStarProgress(StudentData student, BaStudentDef def)
    {
        var race = def.kindDef.race;
        var limits = race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds;
        int progress = Read(student, def);
        Rank = RankAt(limits, progress);
        Maximum = Math.Clamp(limits?.Count ?? 1, 1, 5);
        if (Rank < Maximum)
        {
            Needed = limits[Rank] - progress;
            Credits = WarehouseStock.Current.UpgradeCreditCost(UpgradeCreditCostDef.Current.starCosts[Rank + 1]);
        }
        Material = MaterialFor(def);
    }

    //学生升星和专武解放使用同一形态的专属神明文字。
    internal static WarehouseItemDef MaterialFor(BaStudentDef def)
    {
        string id = StudentIdentityUtility.GetStudentId(def);
        return DefDatabase<WarehouseItemDef>.AllDefsListForReading.FirstOrDefault(item =>
            item.category == WarehouseCategory.Eleph && (item.student == id || item.student == def.kindDef.defName));
    }

    //抽卡和名册均以学生定义中的原始星级为准。
    internal static int InitialRank(BaStudentDef def) => Math.Max(1, def.baStudentData.StarCont);

    //初始星级对应累计门槛，首次升星只需补齐到下一星的差额。
    internal static int InitialProgress(BaStudentDef def)
    {
        var limits = def.kindDef.race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds;
        return limits is { Count: > 0 } ? limits[Math.Min(InitialRank(def), limits.Count) - 1] : 0;
    }

    //出击时读取实时值，尚无培养记录的学生从原始星级起算。
    internal static int Read(StudentData student, BaStudentDef def) =>
        student?.StudentPawn?.GetComp<HumanIntPropertyComp>()?.CustomIntValue ??
        StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), student?.DefName)?.StudentExtra ??
        InitialProgress(def);

    //与地图阶级计算共用同一规则，低于首个阈值时为一阶。
    internal static int RankAt(List<int> limits, int progress) =>
        Math.Max(1, (limits?.FindLastIndex(threshold => progress >= threshold) ?? -1) + 1);

    //已拥有的学生显示实际阶级，未招募学生保留图鉴的初始星数。
    internal static int Display(StudentData student, BaStudentDef def) =>
        student == null ? InitialRank(def) :
        RankAt(def.kindDef.race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds, Read(student, def));
}
