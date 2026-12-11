using System.Collections.Generic;
using System.Linq;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using BANWlLib.Warehouse;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BANWlLib.StudentEquipment;

//学生出击和待命共用名册里的穿戴记录。
internal static class StudentLoadout
{
    private static readonly Dictionary<WarehouseItemDef, int> NoCost = new();
    internal static readonly string[] SlotNames = { "装备 A", "装备 B", "装备 C", "爱用品" };

    //按槽位读取当前装备，空格没有对应记录。
    internal static WarehouseItemDef Worn(StudentData student, EquipmentSlot slot) =>
        student?.equipment?.Find(i => i.series.slot == slot);

    //只有当前存档中仍拥有的学生可以操作。
    internal static bool Owned(StudentData student) =>
        student != null && StudentRosterUtility.GetStudentData(student.DefName) == student;

    //列出当前基地中可以取用并给学生穿戴的实物装备。
    private static IEnumerable<Thing> Loose(WarehouseItemDef gear)
    {
        Map map = Find.CurrentMap;
        if (map?.IsPlayerHome != true) yield break;
        foreach (var thing in map.listerThings.ThingsOfDef(gear.Apparel))
            if ((thing.Faction == null || thing.Faction == Faction.OfPlayer) && !thing.Position.Fogged(map) &&
                !thing.IsForbidden(Faction.OfPlayer) && !map.reservationManager.IsReserved(thing))
                yield return thing;
    }

    //候选数量包含仓库成品和当前基地中可取用的实物。
    internal static long Available(WarehouseItemDef gear) =>
        (long)WarehouseStock.Current.Count(gear) + Loose(gear).Sum(t => (long)t.stackCount);

    //替换前重新核对来源，旧件完整返还仓库。
    internal static bool Equip(StudentData student, WarehouseItemDef gear)
    {
        if (!Owned(student) || !gear.series.Fits(student.DefName)) return false;
        var old = Worn(student, gear.series.slot);
        if (old == gear) return false;
        var stock = WarehouseStock.Current;
        Thing physical = null;
        var costs = NoCost;
        if (stock.Count(gear) > 0) costs = new() { [gear] = 1 };
        else if ((physical = Loose(gear).FirstOrDefault()) == null) return false;
        bool changed = stock.TryExchange(costs, old, () =>
        {
            physical?.SplitOff(1).Destroy();
            Replace(student, old, gear);
        });
        if (changed) EquipmentBonuses.Sync(student);
        return changed;
    }

    //卸下只归还实际穿戴的一件。
    internal static bool Unequip(StudentData student, EquipmentSlot slot)
    {
        var old = Worn(student, slot);
        bool changed = Owned(student) && old != null &&
            WarehouseStock.Current.TryExchange(NoCost, old, () => Replace(student, old, null));
        if (changed) EquipmentBonuses.Sync(student);
        return changed;
    }

    //批量强化在扣款后统一替换目标，再刷新一次属性。
    internal static void Replace(StudentData student, WarehouseItemDef old, WarehouseItemDef next)
    {
        if (old != null) student.equipment.Remove(old);
        if (next != null) student.equipment.Add(next);
    }

    //打开手册或召回时将实际穿戴的系列装备收进名册，避免重复提供属性。
    internal static void ImportWorn(StudentData student)
    {
        var tracker = student.StudentPawn?.apparel;
        if (tracker == null) return;
        foreach (var apparel in tracker.WornApparel.ToArray())
        {
            var gear = WarehouseItemDef.Find(apparel.def.defName);
            if (gear?.series == null || !gear.series.Fits(student.DefName)) continue;
            var old = Worn(student, gear.series.slot);
            WarehouseStock.Current.TryExchange(NoCost, old == null ? null : gear, () =>
            {
                tracker.Remove(apparel);
                apparel.Destroy();
                if (old == null) student.equipment.Add(gear);
            });
        }
    }

    //生成、任务投放或手动穿戴后，使小人与名册使用同一套加成。
    internal static void Bind(StudentData student)
    {
        ImportWorn(student);
        EquipmentBonuses.Sync(student);
    }

    //地图穿衣成功后归还原槽装备，交给原版完成强制穿戴标记和工作收尾。
    internal static void NativeWear(StudentData student, WarehouseItemDef gear)
    {
        var old = Worn(student, gear.series.slot);
        if (WarehouseStock.Current.TryExchange(NoCost, old, () => Replace(student, old, null)))
            EquipmentBonuses.Sync(student);
    }
}

//原版穿衣成功后清除同一槽的虚拟加成，实物继续沿用原版穿衣流程。
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Wear))]
internal static class StudentApparelWear
{
    //只处理玩家已招募学生的这件穿戴成功的装备。
    private static void Postfix(Pawn_ApparelTracker __instance, Apparel newApparel)
    {
        Pawn pawn = __instance.pawn;
        if (newApparel.Wearer != pawn || pawn.Faction?.IsPlayer != true) return;
        var gear = WarehouseItemDef.Find(newApparel.def.defName);
        if (gear?.series == null) return;
        var data = StudentRosterUtility.GetTracker()?.HaveStudent?.Find(s => s.StudentPawn == pawn);
        if (data != null && gear.series.Fits(data.DefName)) StudentLoadout.NativeWear(data, gear);
    }
}
