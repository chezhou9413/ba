using BANWlLib.BattleSystem;
using RimWorld;
using Verse;

namespace BANWlLib.Skills
{
    //统一执行类型、阵营、范围和视线筛选，并为队友技能选择最低生命比例目标。
    public static class NormalSkillTargetUtility
    {
        //检查实体是否合法，动作的作用对象开关也必须允许该目标。
        public static bool Valid(Pawn caster, Thing target, NormalSkillDef skill)
        {
            return CanAffect(caster, target, skill) && target.Map == caster.Map &&
                   target.Position.DistanceTo(caster.Position) <= skill.range && HasVisibleAction(caster, target, skill);
        }

        //至少有一个动作能作用到目标时才检查视线。
        private static bool HasVisibleAction(Pawn caster, Thing target, NormalSkillDef skill)
        {
            foreach (var action in skill.actions)
                if (BattleStatUtility.ShouldAffectTarget(caster, target, action))
                    return GenSight.LineOfSight(caster.Position, target.Position, caster.Map);
            return false;
        }

        //让单体和范围动作继续遵守类型与阵营开关，脱手弹丸不重新检查施法距离。
        public static bool CanAffect(Pawn caster, Thing target, NormalSkillDef skill)
        {
            if (target == null || target.Destroyed || !target.Spawned || (target is Pawn pawn && pawn.Dead) ||
                (target == caster && !skill.targetParams.canTargetSelf)) return false;
            if (target != caster && !skill.targetParams.CanTarget(new TargetInfo(target))) return false;
            if (skill.onlyTargetAllies)
            {
                if (!(target is Pawn) || caster.Faction == null || target.Faction != caster.Faction || target.HostileTo(caster))
                    return false;
            }
            else if (!target.HostileTo(caster)) return false;
            return true;
        }

        //敌方优先当前攻击对象，队友按生命比例和距离排序，平局按实体编号稳定选择。
        public static Thing Find(Pawn caster, NormalSkillDef skill)
        {
            Thing current = caster.CurJob?.targetA.Thing;
            if (!skill.onlyTargetAllies && Valid(caster, current, skill)) return current;

            Map map = caster.Map;
            IntVec3 origin = caster.Position;
            Thing best = null;
            (float health, int distance, int id) bestPriority = default;

            //只对可能取代当前最佳目标的候选做视线检查。
            void Consider(Thing candidate)
            {
                int distance = origin.DistanceToSquared(candidate.Position);
                if (GenMath.Sqrt(distance) > skill.range || !CanAffect(caster, candidate, skill)) return;
                float health = skill.onlyTargetAllies ? ((Pawn)candidate).health.summaryHealth.SummaryHealthPercent : 0f;
                var priority = (health, distance, candidate.thingIDNumber);
                if (best != null && priority.CompareTo(bestPriority) >= 0) return;
                if (!HasVisibleAction(caster, candidate, skill)) return;
                best = candidate;
                bestPriority = priority;
            }

            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++) Consider(pawns[i]);
            if (!skill.onlyTargetAllies && skill.targetParams.canTargetBuildings &&
                skill.actions.Exists(static action => action?.canHitBuilding == true))
            {
                foreach (Thing thing in map.listerThings.AllThings)
                    if (thing is Building) Consider(thing);
            }
            return best;
        }
    }
}
