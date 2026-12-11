using System.Collections.Generic;
using System.Linq;
using BANWlLib.BattleSystem;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace BANWlLib.Skills
{
    //通用普通技能的前摇工作：站定瞄准并播前摇表现，走完后才真正施放并消费次数。
    public class JobDriver_NormalSkillWarmup : JobDriver
    {
        //按 warmupJobDef 反查带前摇的普通技能状态，避免在 Hediff 上序列化 Job 引用。
        private Hediff_NormalSkillState State => pawn.health.hediffSet.hediffs
            .OfType<Hediff_NormalSkillState>()
            .FirstOrDefault(state => state.warmingUp && state.skill?.warmupJobDef == job.def);

        //远程技能无需预约目标格，目标失效由 FailOn 处理。
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        //前摇期间站定朝向目标，被打断时复位标记让技能可以在下个 tick 重新触发。
        protected override IEnumerable<Toil> MakeNewToils()
        {
            var state = State;
            if (state == null || state.skill == null)
            {
                Log.Error("[BANW] 普通技能前摇工作找不到对应的 Hediff_NormalSkillState，已直接结束。");
                yield break;
            }
            var skill = state.skill;
            this.FailOn(() => !SpecialCombatUtility.CanAct(pawn));
            this.FailOn(() => !NormalSkillTargetUtility.Valid(pawn, job.targetA.Thing, skill));
            AddFinishAction(condition => state.CancelWarmup());

            Toil warmup = Toils_General.Wait(skill.warmupTicks, TargetIndex.A);
            if (skill.warmupTicks <= 0) warmup.defaultCompleteMode = ToilCompleteMode.Instant;
            warmup.handlingFacing = true;
            warmup.AddPreInitAction(() =>
            {
                pawn.pather.StopDead();
                pawn.rotationTracker.FaceTarget(job.targetA);
                pawn.stances.SetStance(new MultiShotAimStance(skill.warmupTicks + 1, job.targetA));
                skill.warmupSound?.PlayOneShot(new TargetInfo(pawn));
                SpecialDirectionalEffects.Trigger(skill.warmupEffecter, pawn, job.targetA, skill.warmupTicks);
            });
            warmup.AddPreTickAction(() => pawn.rotationTracker.FaceTarget(job.targetA));
            yield return warmup;

            Toil fire = ToilMaker.MakeToil("通用普通技能施放");
            fire.defaultCompleteMode = ToilCompleteMode.Instant;
            fire.initAction = () => state.ExecuteCast(job.targetA.Thing);
            yield return fire;
        }
    }
}
