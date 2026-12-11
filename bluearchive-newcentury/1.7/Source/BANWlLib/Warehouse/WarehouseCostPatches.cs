using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace BANWlLib.Warehouse;

//玩家建造前检查仓库材料，建筑完工时结算。
[HarmonyPatch]
internal static class WarehouseCostPatches
{
    //缺少仓库材料的玩家建造框架暂缓开工。
    [HarmonyPostfix, HarmonyPatch(typeof(WorkGiver_ConstructFinishFrames), nameof(WorkGiver_ConstructFinishFrames.JobOnThing))]
    private static void CheckFrame(Thing t, ref Job __result)
    {
        if (__result == null || t.Faction != Faction.OfPlayer || t is not Frame frame) return;
        var cost = frame.def.entityDefToBuild.GetModExtension<WarehouseCost>();
        if (cost == null || WarehouseStock.Current.CanPay(cost)) return;
        JobFailReason.Is("仓库材料不足：" + cost.Describe());
        __result = null;
    }

    //成功完工才扣精髓，保留中途取消、建造失败以及非玩家建筑的原版处理。
    [HarmonyPrefix, HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
    private static bool ChargeFrame(Frame __instance)
    {
        if (__instance.Faction != Faction.OfPlayer) return true;
        var cost = __instance.def.entityDefToBuild.GetModExtension<WarehouseCost>();
        return cost == null || WarehouseStock.Current.TryPay(cost);
    }

    //在建筑信息卡中列出仓库建材。
    [HarmonyPostfix, HarmonyPatch(typeof(ThingDef), nameof(ThingDef.SpecialDisplayStats))]
    private static void BuildingStats(ThingDef __instance, ref IEnumerable<StatDrawEntry> __result)
    {
        var cost = __instance.GetModExtension<WarehouseCost>();
        if (cost != null) __result = WithCost(__result, cost);
    }

    //追加仓库用料说明，沿用原有统计条目的枚举顺序。
    private static IEnumerable<StatDrawEntry> WithCost(IEnumerable<StatDrawEntry> original, WarehouseCost cost)
    {
        foreach (var stat in original) yield return stat;
        yield return new StatDrawEntry(StatCategoryDefOf.Basics, "仓库用料", cost.Describe(), "建筑完工时从仓库扣除。", 1000);
    }
}
