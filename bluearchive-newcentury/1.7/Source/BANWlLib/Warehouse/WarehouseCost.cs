using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BANWlLib.Warehouse;

//成品定义上记录仓库材料，原版 costList 只列需要搬运的实物。
public sealed class WarehouseCost : DefModExtension
{
    public Dictionary<WarehouseItemDef, int> items;

    //原版制作配方从成品生成，批量配方按本次产出件数结算。
    internal static WarehouseCost ForRecipe(RecipeDef recipe, out int units)
    {
        units = 1;
        if (recipe?.products?.Count != 1) return null;
        var product = recipe.products[0];
        var cost = product.thingDef.GetModExtension<WarehouseCost>();
        if (cost == null || (recipe.defName != "Make_" + product.thingDef.defName &&
            recipe.defName != "Make_" + product.thingDef.defName + "Bulk")) return null;
        units = product.count;
        return cost;
    }

    //从生成制作配方的成品读取单件用量，批量配方共用同一条记录。
    internal static IEnumerable<(ThingDef product, int count)> ProductsUsing(WarehouseItemDef design)
    {
        foreach (var product in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (product.recipeMaker == null) continue;
            var cost = product.GetModExtension<WarehouseCost>();
            if (cost != null && cost.items.TryGetValue(design, out int count))
                yield return (product, count);
        }
    }

    //供建造、账单与信息卡列出完整的仓库用料。
    internal string Describe(int units) => string.Join("、", items.Select(p => p.Key.LabelCap + " ×" + (long)p.Value * units));
}
