using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.StudentEquipment;
using BANWlLib.Tool;

namespace BANWlLib.Warehouse;

//记录道具应打开的学生和设计图对应的目标装备阶数。
internal sealed record WarehouseStudentTarget(StudentData Student, BaStudentDef Definition, WarehouseItemDef Upgrade)
{
    //专属文字和报告书按适用学生匹配，设计图按真实升阶配方匹配。
    internal static List<WarehouseStudentTarget> Find(WarehouseItemDef item, out string hint)
    {
        var found = new List<WarehouseStudentTarget>();
        var roster = StudentRosterUtility.GetTracker().HaveStudent;
        if (item.category == WarehouseCategory.Design)
        {
            var upgrades = EquipmentUpgradeCost.TargetsUsing(item).Select(u => WarehouseItemDef.Named(u.target.defName))
                .OrderBy(t => t.tier).ToArray();
            var needEquipment = new List<WarehouseStudentTarget>();
            foreach (var student in roster)
            {
                if (!StudentIdentityUtility.TryGetStudentDef(student.DefName, out var def)) continue;
                var suitable = upgrades.Where(t => t.series.Fits(student.DefName));
                var target = suitable.FirstOrDefault(t => StudentLoadout.Worn(student, t.series.slot) is { } worn &&
                    worn.series == t.series && worn.tier < t.tier);
                if (target != null) found.Add(new(student, def, target));
                else
                {
                    target = suitable.FirstOrDefault(t => StudentLoadout.Worn(student, t.series.slot)?.series != t.series);
                    if (target != null) needEquipment.Add(new(student, def, target));
                }
            }
            //优先列出能直接升阶的学生，尚无人穿戴时可从对应槽位开始。
            if (found.Count == 0) found.AddRange(needEquipment);
            hint = upgrades.Length == 0 ? "这张设计图尚无对应的升阶配方。" : "没有可使用这张设计图的学生装备。";
        }
        else
        {
            bool recruited = false;
            foreach (var student in roster)
            {
                if (!WarehouseUse.Applies(item, student, out var def)) continue;
                recruited = true;
                if (WarehouseUse.Capacity(item, student, def) > 0) found.Add(new(student, def, null));
            }
            hint = recruited ? "适用学生均已达到上限。" : "尚未招募可使用该道具的学生。";
        }
        if (found.Count > 0) hint = "";
        found.Sort((a, b) => StringComparer.CurrentCulture.Compare(a.Definition.LabelCap.ToString(), b.Definition.LabelCap.ToString()));
        return found;
    }
}
