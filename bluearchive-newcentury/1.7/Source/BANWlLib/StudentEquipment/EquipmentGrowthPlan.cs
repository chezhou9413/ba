using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.mainUI.pojo;
using BANWlLib.Warehouse;
using newpro;
using RimWorld;

namespace BANWlLib.StudentEquipment;

//一个弹窗持有一份升阶方案，预览和确认使用相同的逐阶材料表。
internal sealed class EquipmentGrowthPlan
{
    internal readonly StudentData Student;
    internal readonly WarehouseItemDef[] Start = new WarehouseItemDef[4];
    internal readonly int[] Targets = new int[4];
    internal readonly Dictionary<WarehouseItemDef, int> Materials = new();
    private int silverCost;
    internal int Credits => WarehouseStock.Current.UpgradeSilverCost(silverCost);
    internal bool HasChanges => Start.Where((gear, slot) => gear != null && Targets[slot] != gear.tier).Any();

    //记录打开时实际穿戴的装备，确认时再次比对。
    internal EquipmentGrowthPlan(StudentData student)
    {
        Student = student;
        for (int i = 0; i < Start.Length; i++)
        {
            Start[i] = StudentLoadout.Worn(student, (EquipmentSlot)i);
            Targets[i] = Start[i]?.tier ?? 0;
        }
    }

    //只有已穿戴且还有下一阶的装备能参与升阶。
    internal static bool CanUpgrade(WarehouseItemDef gear) => gear != null && gear.tier < gear.series.tiers.Count;

    //打开时优先预览所选槽的一阶费用，空槽或满阶时选第一件还能升阶的装备。
    internal void PreviewNext(EquipmentSlot selectedSlot)
    {
        int slot = (int)selectedSlot;
        if (!CanUpgrade(Start[slot])) slot = Array.FindIndex(Start, CanUpgrade);
        if (slot >= 0) Set(slot, Start[slot].tier + 1, true);
    }

    //允许预看库存不足的下一阶，单件模式只保留当前行的目标。
    internal void Set(int slot, int target, bool batch)
    {
        if (!batch)
            for (int i = 0; i < Start.Length; i++) Targets[i] = Start[i]?.tier ?? 0;
        var gear = Start[slot];
        Targets[slot] = Math.Clamp(target, gear.tier, gear.series.tiers.Count);
        Calculate();
    }

    //预留其他行的费用后选择可支付的最高阶，一阶也付不起时保留下一阶的缺口。
    internal void Maximize(int slot, bool batch)
    {
        var gear = Start[slot];
        for (int target = gear.series.tiers.Count; target > gear.tier; target--)
        {
            Set(slot, target, batch);
            if (Affordable()) return;
        }
    }

    //跨阶时逐段合并图纸，黄票沿用首页白银，费用按成品基础市值差结算。
    private void Calculate()
    {
        Materials.Clear();
        silverCost = 0;
        for (int i = 0; i < Start.Length; i++)
        {
            var gear = Start[i];
            if (gear == null) continue;
            for (int tier = gear.tier + 1; tier <= Targets[i]; tier++)
            {
                var next = gear.series.tiers[tier - 1];
                foreach (var pair in next.GetModExtension<EquipmentUpgradeCost>().items)
                    Materials[pair.Key] = checked(Materials.GetValueOrDefault(pair.Key) + pair.Value);
                float price = next.BaseMarketValue - gear.series.tiers[tier - 2].BaseMarketValue;
                silverCost = checked(silverCost + Math.Max(0, (int)Math.Round(price)));
            }
        }
    }

    //本次总额必须同时满足当前库存和地图白银余额。
    internal bool Affordable() => Materials.All(p => WarehouseStock.Current.Count(p.Key) >= p.Value) &&
        ItemUtility.CreditBalance >= Credits;

    //比较四个槽位，区分穿戴变动和单纯的材料或白银不足。
    internal bool MatchesWornEquipment()
    {
        for (int i = 0; i < Start.Length; i++)
            if (StudentLoadout.Worn(Student, (EquipmentSlot)i) != Start[i]) return false;
        return true;
    }

    //确认时重新检查学生、四个起始槽和整份费用，一次完成装备与库存的更新。
    internal bool Confirm()
    {
        if (!HasChanges || !StudentLoadout.Owned(Student) || !MatchesWornEquipment()) return false;
        Calculate();
        if (!Affordable()) return false;
        bool paid = WarehouseStock.Current.TryExchange(Materials, null, () =>
        {
            for (int i = 0; i < Start.Length; i++)
                if (Start[i] != null && Targets[i] > Start[i].tier)
                    StudentLoadout.Replace(Student, Start[i], Start[i].series.At(Targets[i]));
        }, Credits);
        if (paid) EquipmentBonuses.Sync(Student);
        return paid;
    }
}
