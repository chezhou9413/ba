using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace BANWlLib.Warehouse;

//在原版接单和完工处核对仓库材料；中断的工作保留原版实物或半成品。
[HarmonyPatch]
internal static class WarehouseCostPatches
{
    //材料不足时工作台跳过该账单，库存补足后仍可接单。
    [HarmonyPostfix, HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.ShouldDoNow))]
    private static void CheckBill(Bill_Production __instance, ref bool __result)
    {
        if (!__result) return;
        var cost = WarehouseCost.ForRecipe(__instance.recipe, out int units);
        if (cost != null) __result = WarehouseStock.Current.CanPay(cost, units);
    }

    //在原版销毁半成品、消耗实物和产生成品之前重新核定整份材料。
    [HarmonyPostfix, HarmonyPatch(typeof(Toils_Recipe), nameof(Toils_Recipe.FinishRecipeAndStartStoringProduct))]
    private static void ChargeRecipe(Toil __result)
    {
        var toil = __result;
        var finish = toil.initAction;
        toil.initAction = () =>
        {
            var actor = toil.actor;
            var cost = WarehouseCost.ForRecipe(actor.CurJob.RecipeDef, out int units);
            if (cost != null && !WarehouseStock.Current.TryPay(cost, units))
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            finish();
        };
    }

    //缺少仓库材料的玩家建造框架暂缓开工。
    [HarmonyPostfix, HarmonyPatch(typeof(WorkGiver_ConstructFinishFrames), nameof(WorkGiver_ConstructFinishFrames.JobOnThing))]
    private static void CheckFrame(Thing t, ref Job __result)
    {
        if (__result == null || t.Faction != Faction.OfPlayer || t is not Frame frame) return;
        var cost = frame.def.entityDefToBuild.GetModExtension<WarehouseCost>();
        if (cost == null || WarehouseStock.Current.CanPay(cost, 1)) return;
        JobFailReason.Is("仓库材料不足：" + cost.Describe(1));
        __result = null;
    }

    //成功完工才扣精髓，保留中途取消、建造失败以及非玩家建筑的原版处理。
    [HarmonyPrefix, HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
    private static bool ChargeFrame(Frame __instance)
    {
        if (__instance.Faction != Faction.OfPlayer) return true;
        var cost = __instance.def.entityDefToBuild.GetModExtension<WarehouseCost>();
        return cost == null || WarehouseStock.Current.TryPay(cost, 1);
    }

    //在成品和建筑的信息卡中补全仓库材料。
    [HarmonyPostfix, HarmonyPatch(typeof(ThingDef), nameof(ThingDef.SpecialDisplayStats))]
    private static void ProductStats(ThingDef __instance, ref IEnumerable<StatDrawEntry> __result)
    {
        var cost = __instance.GetModExtension<WarehouseCost>();
        if (cost != null) __result = WithCost(__result, cost, 1);
    }

    //在配方的信息卡中列出本批所需图纸。
    [HarmonyPostfix, HarmonyPatch(typeof(RecipeDef), nameof(RecipeDef.SpecialDisplayStats))]
    private static void RecipeStats(RecipeDef __instance, ref IEnumerable<StatDrawEntry> __result)
    {
        var cost = WarehouseCost.ForRecipe(__instance, out int units);
        if (cost != null) __result = WithCost(__result, cost, units);
    }

    //追加仓库用料说明，沿用原有统计条目的枚举顺序。
    private static IEnumerable<StatDrawEntry> WithCost(IEnumerable<StatDrawEntry> original, WarehouseCost cost, int units)
    {
        foreach (var stat in original) yield return stat;
        yield return new StatDrawEntry(StatCategoryDefOf.Basics, "仓库用料", cost.Describe(units), "完成时从仓库扣除。", 1000);
    }
}
