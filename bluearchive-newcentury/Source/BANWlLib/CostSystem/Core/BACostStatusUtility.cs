using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BANWlLib.CostSystem
{
    //COST状态工具识别参战学生并汇总回复率、减费和透支状态。
    public static class BACostStatusUtility
    {
        private const string StudentRaceDefName = "BANW_KivotosStudent";

        //判断地图中是否存在满足回复条件的已征召学生。
        public static bool HasDraftedStudent(Map map)
        {
            return TryGetDraftedTeam(map, false, out _);
        }

        //合计所有已征召学生的回复率偏移并把最低倍率限制为零。
        public static float GetTeamRecoveryMultiplier(Map map)
        {
            TryGetDraftedTeam(map, true, out float multiplier);
            return multiplier;
        }

        //按学生种族读取地图索引，需要回复时在同一次遍历中汇总状态。
        internal static bool TryGetDraftedTeam(Map map, bool calculateRecovery, out float multiplier)
        {
            multiplier = 1f;
            ThingDef studentRace = DefDatabase<ThingDef>.GetNamedSilentFail(StudentRaceDefName);
            if (studentRace == null) return false;
            List<Thing> students = map.listerThings.ThingsOfDef(studentRace);
            if (students.Count == 0) return false;
            Faction player = Faction.OfPlayerSilentFail;
            if (player == null) return false;

            bool found = false;
            float totalOffset = 0f;
            for (int index = 0; index < students.Count; index++)
            {
                Pawn pawn = (Pawn)students[index];
                //原版已生成角色列表只登记 mindState 为活动状态的角色。
                if (!pawn.mindState.Active || pawn.Faction != player || !IsDraftedAndAlive(pawn))
                {
                    continue;
                }

                if (!calculateRecovery) return true;
                found = true;
                List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
                for (int hediffIndex = 0; hediffIndex < hediffs.Count; hediffIndex++)
                {
                    HediffWithComps hediff = hediffs[hediffIndex] as HediffWithComps;
                    HediffComp_CostRecoveryRate comp = hediff?.GetComp<HediffComp_CostRecoveryRate>();
                    if (comp != null)
                    {
                        totalOffset += comp.Props.rateOffset;
                    }
                }
            }

            multiplier = UnityEngine.Mathf.Max(0f, 1f + totalOffset);
            return found;
        }

        //收集指定技能当前可用的全部减费状态。
        public static List<HediffComp_CostDiscount> GetMatchingDiscounts(Ability ability)
        {
            var result = new List<HediffComp_CostDiscount>();
            Pawn pawn = ability?.pawn;
            if (pawn?.health?.hediffSet == null)
            {
                return result;
            }

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int hediffIndex = 0; hediffIndex < hediffs.Count; hediffIndex++)
            {
                HediffWithComps hediff = hediffs[hediffIndex] as HediffWithComps;
                HediffComp_CostDiscount comp = hediff?.GetComp<HediffComp_CostDiscount>();
                if (comp != null && comp.HasUsesRemaining && comp.Matches(ability.def))
                {
                    result.Add(comp);
                }
            }

            return result;
        }

        //取得施法者当前允许的最大透支十分位数。
        public static int GetOverdraftLimitTenths(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null)
            {
                return 0;
            }

            int maximum = 0;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int hediffIndex = 0; hediffIndex < hediffs.Count; hediffIndex++)
            {
                HediffWithComps hediff = hediffs[hediffIndex] as HediffWithComps;
                HediffComp_CostOverdraft comp = hediff?.GetComp<HediffComp_CostOverdraft>();
                if (comp != null)
                {
                    maximum = UnityEngine.Mathf.Max(maximum, UnityEngine.Mathf.RoundToInt(comp.Props.overdraftLimit * 10f));
                }
            }

            return maximum;
        }

        //判断角色是否属于可参与 COST 回复的玩家学生。
        public static bool IsEligibleDraftedStudent(Pawn pawn)
        {
            return pawn?.def?.defName == StudentRaceDefName && IsDraftedAndAlive(pawn) &&
                   pawn.Faction != null && pawn.Faction == Faction.OfPlayerSilentFail;
        }

        //检查学生是否已生成、存活且处于征召状态。
        private static bool IsDraftedAndAlive(Pawn pawn) => pawn.Spawned && !pawn.Dead && pawn.Drafted;
    }
}
