using System.Collections.Generic;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.StudentEquipment;
using BANWlLib.Tool;
using BANWlLib.Warehouse;

namespace BANWlLib.StudentGrowth;

//一次解放只提升一星，预览和结算使用相同的目标星级和材料表。
internal sealed class WeaponGrowthPlan
{
    internal readonly StudentData Student;
    internal readonly BaStudentDef Definition;
    internal readonly int Rank, Credits;
    internal readonly Dictionary<WarehouseItemDef, int> Materials = new();
    internal bool Maxed => Rank >= WeaponGrowthDef.Current.Maximum;

    //学生星级只决定是否开放专一，专武升星不改变学生星级。
    internal static int RankOf(StudentData student, BaStudentDef def, int? studentRank = null)
    {
        if (student == null || (studentRank ?? StudentStarProgress.Display(student, def)) < 5) return 0;
        return StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), student.DefName)?.WeaponRank ?? 1;
    }

    //神明文字固定占第一格，未配置的强化材料留空。
    internal WeaponGrowthPlan(StudentData student, BaStudentDef def)
    {
        Student = student;
        Definition = def;
        Rank = RankOf(student, def);
        if (Rank == 0 || Maxed) return;
        var step = WeaponGrowthDef.Current.steps[Rank - 1];
        Credits = WarehouseStock.Current.UpgradeCreditCost(step.credits);
        var eleph = StudentStarProgress.MaterialFor(def);
        if (eleph == null) return;
        Materials.Add(eleph, step.eleph);
        foreach (var pair in step.materials) Materials.Add(pair.Key, pair.Value);
    }

    //分别提示缺少的材料和信用点，防止未配置文字时发生空材料交易。
    internal string BlockReason()
    {
        if (Rank == 0) return "学生达到五星后解锁";
        if (Maxed) return "已达当前上限";
        if (Materials.Count == 0) return "未配置神明文字";
        var stock = WarehouseStock.Current;
        if (Materials.Any(pair => stock.Count(pair.Key) < pair.Value)) return "材料不足";
        if (stock.CreditBalance < Credits) return "信用点不足";
        return "";
    }

    //提交前重新核对持有人与报价，扣费完成后才刷新地图属性。
    internal bool Confirm()
    {
        if (!StudentLoadout.Owned(Student)) return false;
        StudentRosterUtility.SyncStudentRuntimeState(StudentRosterUtility.GetTracker(), Student);
        var current = new WeaponGrowthPlan(Student, Definition);
        if (current.Rank != Rank || current.Credits != Credits || current.BlockReason() != "") return false;
        var save = StudentRosterUtility.GetOrCreateStudentSave(Student, Definition);
        if (!WarehouseStock.Current.TryExchange(current.Materials, null, () => save.WeaponRank = Rank + 1, Credits))
            return false;
        EquipmentBonuses.Sync(Student);
        return true;
    }
}
