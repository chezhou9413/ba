using System.Collections.Generic;
using Verse;

namespace BANWlLib.Warehouse;

//敌人共用的仓库奖励列表与非敌对生物的独立掉落规则。
public sealed class WarehouseKillDropsDef : Def
{
    public List<WarehouseDrop> drops = new();
    public WarehouseDrop nonHostileCreature;
    internal static WarehouseKillDropsDef Current => DefDatabase<WarehouseKillDropsDef>.GetNamed("BANW_KillDrops");

    //标明全局奖励中配置有误的条目。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        for (int i = 0; i < drops.Count; i++)
            foreach (string error in drops[i].ConfigErrors())
                yield return $"第 {i + 1} 条掉落配置有误，{error}";
        if (nonHostileCreature != null)
            foreach (string error in nonHostileCreature.ConfigErrors())
                yield return $"非敌对生物掉落配置有误，{error}";
    }
}
