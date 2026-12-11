using System.Collections.Generic;
using BANWlLib.Warehouse;
using Verse;

namespace BANWlLib.StudentEquipment;

//挂在目标阶装备上，记录从上一阶升到该阶所需的仓库材料。
public sealed class EquipmentUpgradeCost : DefModExtension
{
    public Dictionary<WarehouseItemDef, int> items;

    //从各系列的升阶材料中列出这张图纸的用途。
    internal static IEnumerable<(ThingDef target, int count)> TargetsUsing(WarehouseItemDef blueprint)
    {
        foreach (var series in DefDatabase<EquipmentSeriesDef>.AllDefsListForReading)
        {
            for (int i = 1; i < series.tiers.Count; i++)
            {
                var target = series.tiers[i];
                if (target.GetModExtension<EquipmentUpgradeCost>().items.TryGetValue(blueprint, out int count))
                    yield return (target, count);
            }
        }
    }
}
