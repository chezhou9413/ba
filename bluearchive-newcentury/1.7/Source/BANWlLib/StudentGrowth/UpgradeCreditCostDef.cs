using System.Collections.Generic;
using BANWlLib.Warehouse;
using Verse;

namespace BANWlLib.StudentGrowth;

//养成费用按报告书种类和装备目标阶数分别定价。
public sealed class UpgradeCreditCostDef : Def
{
    public Dictionary<WarehouseItemDef, int> reportCosts = new();
    public Dictionary<int, int> equipmentCosts = new();
    internal static UpgradeCreditCostDef Current => DefDatabase<UpgradeCreditCostDef>.GetNamed("BANW_UpgradeCreditCosts");

    //加载时指出缺少单价或费用为负的报告书和装备阶数。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (var item in DefDatabase<WarehouseItemDef>.AllDefsListForReading)
            if (item.category == WarehouseCategory.Report && (!reportCosts.TryGetValue(item, out int price) || price < 0))
                yield return $"{item.defName} 缺少有效的单本信用点费用。";
        for (int tier = 2; tier <= 10; tier++)
            if (!equipmentCosts.TryGetValue(tier, out int cost) || cost < 0)
                yield return $"装备 T{tier - 1} 升 T{tier} 缺少有效的信用点费用。";
    }
}
