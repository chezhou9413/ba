using System.Collections.Generic;
using System.Linq;
using Verse;

namespace BANWlLib.Warehouse;

//建筑完工时扣除的仓库材料，实物建材由原版 costList 处理。
public sealed class WarehouseCost : DefModExtension
{
    public Dictionary<WarehouseItemDef, int> items;

    //供建造提示和建筑信息卡列出所需的仓库材料。
    internal string Describe() => string.Join("、", items.Select(p => p.Key.LabelCap + " ×" + p.Value));
}
