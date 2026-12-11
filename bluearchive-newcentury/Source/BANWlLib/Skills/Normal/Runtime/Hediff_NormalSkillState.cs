using BANWlLib.BattleSystem;
using RimWorld;
using System.Linq;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace BANWlLib.Skills
{
    //独立保存一个通用普通技能的累计次数、冷却和定义引用。
    public class Hediff_NormalSkillState : HediffWithComps
    {
        public NormalSkillDef skill;
        public int count;
        public int nextCastTick;
        //前摇进行中的标记，前摇期由 JobDriver_NormalSkillWarmup 负责，Hediff 自身不再重复触发。
        public bool warmingUp;
        //前摇起手的绝对 tick，用于读档后 Job 丢失时复位标记。
        public int warmupStartTick = -1;
        private Ability componentAbility;
        public override bool ShouldRemove => false;
        public override string LabelBase => skill?.label ?? base.LabelBase;
        public override string TipStringExtra => skill == null ? "" :
            "触发方式：" + (skill.countMode == NormalSkillCountMode.ShotFired ? "普攻成功发射" : "普攻有效命中") +
            "\n进度：" + count + "/" + skill.requiredCount + "\n目标：" +
            (skill.onlyTargetAllies ? "范围内最低生命比例队友" : "合法敌方目标") +
            "\n附加状态：" + string.Join("、", skill.actions.Where(action => action.triggerHediff != null)
                .Select(action => action.triggerHediff.label).ToArray()) +
            "\n冷却剩余：" + UnityEngine.Mathf.Max(0, nextCastTick - Find.TickManager.TicksGame) / 60f + "秒" +
            (skill.showBattleFormula ? AbilityBattleTooltipUtility.BuildActionsTooltip(pawn, null,
                SpecialSkillBattlePreview.Expand(skill.actions)) : "");

        //同名运行状态保持独立，防止不同普通技能共用计数。
        public override bool TryMergeWith(Hediff other) => false;

        //只接收配置指定的事件，额外技能动作不产生此类事件。
        public void Notify(NormalSkillCountMode mode)
        {
            if (skill.countMode == mode) count++;
        }

        //只在次数、冷却和行动条件满足时尝试施放；前摇期间交给 Job 驱动，不在这里重入。
        public override void Tick()
        {
            base.Tick();
            if (warmingUp)
            {
                //读档或 Job 被外部顶掉时标记会残留，超过一个 tick 仍没有对应驱动就直接复位，避免技能永久卡死。
                if (warmupStartTick >= 0 && Find.TickManager.TicksGame - warmupStartTick > 1 &&
                    !(pawn.jobs.curDriver is JobDriver_NormalSkillWarmup)) CancelWarmup();
                else return;
            }
            if (count >= skill.requiredCount && Find.TickManager.TicksGame >= nextCastTick &&
                SpecialCombatUtility.CanAct(pawn) && !(pawn.jobs.curDriver is JobDriver_SpecialBurstChannel)) TryCast();
        }

        //确认合法目标后按配置决定立即施放还是先起前摇，前摇失败时立刻复位标记允许下 tick 重试。
        private void TryCast()
        {
            Thing target = NormalSkillTargetUtility.Find(pawn, skill);
            if (target == null) return;
            if (skill.warmupTicks > 0 && skill.warmupJobDef != null)
            {
                StartWarmup(target);
                return;
            }
            ExecuteCast(target);
        }

        //起一个只负责等待的目标工作，前摇结束后由该工作回调 ExecuteCast 才真正消费次数。
        private void StartWarmup(Thing target)
        {
            if (pawn.Map == null) return;
            Job job = JobMaker.MakeJob(skill.warmupJobDef, target);
            warmingUp = true;
            warmupStartTick = Find.TickManager.TicksGame;
            pawn.jobs.StartJob(job, JobCondition.InterruptForced, resumeCurJobAfterwards: true);
            if (pawn.CurJob != job) CancelWarmup();
        }

        //前摇被中断或因条件失效结束时调用，只清标记；次数与前摇音效都在真正施放时才产生。
        public void CancelWarmup()
        {
            warmingUp = false;
            warmupStartTick = -1;
            if (pawn?.stances?.curStance is MultiShotAimStance) pawn.stances.CancelBusyStanceSoft();
        }

        //前摇走完后照旧扣次数、写冷却，并安排各效果段。
        public void ExecuteCast(Thing target)
        {
            if (skill == null || pawn == null || !SpecialCombatUtility.CanAct(pawn)) { CancelWarmup(); return; }
            if (!NormalSkillTargetUtility.Valid(pawn, target, skill)) { CancelWarmup(); return; }
            warmingUp = false;
            warmupStartTick = -1;
            count -= skill.requiredCount;
            nextCastTick = Find.TickManager.TicksGame + skill.cooldownTicks;
            skill.castSound?.PlayOneShot(new TargetInfo(pawn));
            SpecialDirectionalEffects.Trigger(skill.casterEffecter, pawn, target);
            SpecialEffects.Trigger(skill.targetEffecter, target);
            var snapshot = BattleStatUtility.CreateSnapshot(pawn);
            foreach (SpecialAttackConfig action in skill.actions)
                SpecialCombatUtility.ScheduleNormal(pawn, target, action, snapshot, skill);
            if (!skill.comps.NullOrEmpty())
            {
                if (componentAbility == null) componentAbility = new Ability(pawn, skill.ComponentDef);
                foreach (CompAbilityEffect effect in componentAbility.EffectComps)
                    effect.Apply(target, target);
            }
        }

        //保存定义、累计次数、绝对冷却时刻与前摇标记。
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref skill, "normalSkill");
            Scribe_Values.Look(ref count, "count");
            Scribe_Values.Look(ref nextCastTick, "nextCastTick");
            Scribe_Values.Look(ref warmingUp, "warmingUp");
            Scribe_Values.Look(ref warmupStartTick, "warmupStartTick", -1);
        }
    }
}
