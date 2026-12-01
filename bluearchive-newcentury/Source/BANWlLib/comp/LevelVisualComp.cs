using System.Collections.Generic;
using Verse;
using Verse.Sound;

namespace BANWlLib.comp
{
    public class LevelVisualCompPropertie : CompProperties
    {
        public List<string> levelAudio = new List<string>();
        public List<string> levelMote = new List<string>();

        public LevelVisualCompPropertie()
        {
            this.compClass = typeof(LevelVisualComp);
        }
    }

    public class LevelVisualComp : ThingComp
    {
        public LevelVisualCompPropertie Props => (LevelVisualCompPropertie)this.props;

        public int levelIndex = 0;
        private Pawn cachedPawn;
        public Hediff hediff;
        private HediffDef hediffDef = HediffDef.Named("BANW_LevelTrait");
        private float Severit = 0f;
        private Effecter currentEffecter;
        // 特效播放计时器（用于控制特效播放时长）
        private int effecterTimer = 0;
        
        //缓存 Hediff 引用。
        private Hediff cachedHediff = null;
        private int lastHediffCheckTick = 0;
        //同步仓库或出击恢复的等级状态，避免首次更新重建同一个 Hediff。
        public void TrackExperience(Hediff current)
        {
            cachedHediff = hediff = current;
            Severit = current.Severity;
        }
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (cachedPawn == null)
            {
                cachedPawn = this.parent as Pawn;
            }
        }
        public void playLeveleff()
        {
            if (hediff != null)
            {
                levelIndex = hediff.CurStageIndex;
                string levelUpEffect = GetLevelUpEffect();
                if (!string.IsNullOrEmpty(levelUpEffect))
                {
                    EffecterDef effecterDef = DefDatabase<EffecterDef>.GetNamed(levelUpEffect, false);
                    if (effecterDef != null)
                    {
                        currentEffecter = effecterDef.Spawn(cachedPawn.Position, cachedPawn.Map);
                        TargetInfo targetInfo = new TargetInfo(cachedPawn);
                        currentEffecter.Trigger(targetInfo, targetInfo);
                        effecterTimer = 300;
                    }
                }

                List<string> levelUpSounds = GetLevelUpSounds();
                if (levelUpSounds != null && levelUpSounds.Count > 0)
                {
                    SoundDef soundDef = DefDatabase<SoundDef>.GetNamed(levelUpSounds.RandomElement(), false);
                    if (soundDef != null)
                    {
                        SoundInfo info = SoundInfo.InMap(cachedPawn);
                        soundDef.PlayOneShot(info);
                    }
                }
            }
        }

        //获取升级特效，优先使用 PawnKind 单独配置。
        private string GetLevelUpEffect()
        {
            PawnProgressBarKindExtension kindConfig = cachedPawn?.kindDef?.GetModExtension<PawnProgressBarKindExtension>();
            if (kindConfig?.levelUpEffects != null && kindConfig.levelUpEffects.Count > 0)
            {
                return kindConfig.levelUpEffects.RandomElement();
            }

            if (kindConfig != null && !string.IsNullOrEmpty(kindConfig.levelUpEffect))
            {
                return kindConfig.levelUpEffect;
            }

            if (Props.levelMote != null && Props.levelMote.Count > 0)
            {
                return Props.levelMote.RandomElement();
            }

            return "";
        }

        //获取升级语音列表，优先使用 PawnKind 单独配置。
        private List<string> GetLevelUpSounds()
        {
            PawnProgressBarKindExtension kindConfig = cachedPawn?.kindDef?.GetModExtension<PawnProgressBarKindExtension>();
            if (kindConfig?.levelUpSounds != null && kindConfig.levelUpSounds.Count > 0)
            {
                return kindConfig.levelUpSounds;
            }

            return Props.levelAudio;
        }

        public override void CompTick()
        {
            base.CompTick();
            
            // 管理特效播放
            if (currentEffecter != null && effecterTimer > 0)
            {
                effecterTimer--;
                TargetInfo targetInfo = new TargetInfo(cachedPawn);
                currentEffecter.EffectTick(targetInfo, targetInfo);
                if (effecterTimer <= 0)
                {
                    currentEffecter.Cleanup();
                    currentEffecter = null;
                }
            }

            //每 60 tick 检查一次 Hediff。
            if (cachedPawn != null && hediffDef != null)
            {
                int currentTick = Find.TickManager.TicksGame;
                if (currentTick - lastHediffCheckTick >= 60) // 1秒 = 60 ticks
                {
                    cachedHediff = cachedPawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
                    lastHediffCheckTick = currentTick;
                }
                
                // 使用缓存的Hediff引用
                hediff = cachedHediff;
                if (hediff == null)
                {
                    hediff = HediffMaker.MakeHediff(hediffDef, cachedPawn);
                    hediff.Severity = Severit;
                    cachedPawn.health.AddHediff(hediff);
                    cachedHediff = hediff; // 更新缓存
                }
                else if (hediff != null)
                {
                    Severit = hediff.Severity;
                }
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref Severit, "Severit", 0f);
            Scribe_Values.Look(ref levelIndex, "levelIndex", 0);
        }
    }
}
