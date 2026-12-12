using System;
using System.Collections.Generic;
using BANWlLib.Tool;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BANWlLib.Warehouse;

//在死亡流程开始前记录生物的位置、种类和敌对状态，完成后统一结算。
[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill), new Type[] { typeof(DamageInfo?), typeof(Hediff) })]
internal static class PawnKillRewards
{
    //死亡过程会移除地图和阵营信息，已死或正在处理死亡的单位不再参与。
    private static void Prefix(Pawn __instance, out (Map map, IntVec3 cell, PawnKindDef kind, bool hostile) __state)
    {
        __state = default;
        if (!UnityData.IsInMainThread || Current.ProgramState != ProgramState.Playing ||
            __instance.Dead || __instance.health.isBeingKilled ||
            !__instance.Spawned || __instance.Faction == Faction.OfPlayer)
            return;
        bool hostile = __instance.HostileTo(Faction.OfPlayer);
        if (!hostile && (!__instance.RaceProps.IsFlesh || StudentIdentityUtility.IsConfiguredStudentKind(__instance)))
            return;
        __state = (__instance.Map, __instance.Position, __instance.kindDef, hostile);
    }

    //允许无尸体死亡。各条规则独立判定，入库后才把实收明细交给地图显示。
    private static void Postfix(Pawn __instance, (Map map, IntVec3 cell, PawnKindDef kind, bool hostile) __state)
    {
        var (map, cell, kind, hostile) = __state;
        if (map == null || !__instance.Dead) return;

        var stock = WarehouseStock.Current;
        var rewards = new Dictionary<WarehouseItemDef, int>();
        var config = WarehouseKillDropsDef.Current;
        //敌对生物只走敌人的规则，避免同一次击杀重复判定青辉石。
        if (hostile)
        {
            foreach (var rule in config.drops)
                rule.Roll(kind.combatPower, stock, rewards);
            if (kind.modExtensions != null)
                foreach (var extension in kind.modExtensions)
                    if (extension is WarehouseDrop rule)
                        rule.Roll(kind.combatPower, stock, rewards);
        }
        else
        {
            config.nonHostileCreature?.Roll(kind.combatPower, stock, rewards);
        }

        if (rewards.Count == 0) return;
        stock.AddDrops(rewards);
        if (map == Find.CurrentMap)
            map.GetComponent<MapComponent_KillRewards>().Show(cell, rewards);
    }
}
