using BANWlLib.BaDef;
using Verse;

namespace BANWlLib.BattleSystem
{
    //施法者属性快照，让脱手场地和延迟效果保存施放瞬间的战斗属性。
    public class BattleCasterSnapshot : IExposable
    {
        public string casterLabel;
        public float attackLevelMultiplier = 1f;
        public float attackMultiplier = 1f;
        public float normalAttackStatMultiplier = 1f;
        public float baseMasteryMultiplier = 1f;
        public float weaponBaseAttack;
        public float attackPower;
        //施放时的专武固定点数，与学生攻击力分开保存。
        public float weaponAttack;
        public float healMultiplier = 1f;
        public float healPower;
        public float criticalChance;
        public float criticalDamage;
        public float exSkillMultiplier = 1f;
        public damageType? damageType;
        public float affinityBonus;

        //保存和读取快照数据，让存档后的场地继续使用同一套施法属性。
        public void ExposeData()
        {
            Scribe_Values.Look(ref casterLabel, "casterLabel");
            Scribe_Values.Look(ref attackLevelMultiplier, "attackLevelMultiplier", 1f);
            Scribe_Values.Look(ref attackMultiplier, "attackMultiplier", 1f);
            Scribe_Values.Look(ref normalAttackStatMultiplier, "normalAttackStatMultiplier", 1f);
            Scribe_Values.Look(ref baseMasteryMultiplier, "baseMasteryMultiplier", 1f);
            Scribe_Values.Look(ref weaponBaseAttack, "weaponBaseAttack", 0f);
            Scribe_Values.Look(ref attackPower, "attackPower", 0f);
            Scribe_Values.Look(ref weaponAttack, "weaponAttack", 0f);
            Scribe_Values.Look(ref healMultiplier, "healMultiplier", 1f);
            Scribe_Values.Look(ref healPower, "healPower", 0f);
            Scribe_Values.Look(ref criticalChance, "criticalChance", 0f);
            Scribe_Values.Look(ref criticalDamage, "criticalDamage", 2f);
            Scribe_Values.Look(ref exSkillMultiplier, "exSkillMultiplier", 1f);
            Scribe_Values.Look(ref damageType, "damageType");
            Scribe_Values.Look(ref affinityBonus, "affinityBonus");
        }
    }
}
