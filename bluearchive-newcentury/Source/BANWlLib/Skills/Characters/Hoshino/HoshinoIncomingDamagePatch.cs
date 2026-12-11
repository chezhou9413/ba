using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace BANWlLib.Skills
{
    //星野施法减伤补丁，从当前承伤系数中减去指定百分点。
    [HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
    public static class HoshinoIncomingDamagePatch
    {
        //仅在输出EX执行期间调整承伤系数，并禁止负伤害。
        public static void Postfix(StatRequest req, StatDef ___stat, ref float __result)
        {
            if (___stat != StatDefOf.IncomingDamageFactor || req.Thing is not Pawn pawn ||
                pawn.jobs?.curDriver is not JobDriver_HoshinoExChannel) return;

            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                if (hediff is Hediff_SpecialSkillState state && state.profile.role == SpecialSkillRole.Hoshino && state.stage == 0)
                {
                    __result = Mathf.Max(0f, __result - state.profile.damageTakenReduction);
                    return;
                }
            }
        }
    }
}
