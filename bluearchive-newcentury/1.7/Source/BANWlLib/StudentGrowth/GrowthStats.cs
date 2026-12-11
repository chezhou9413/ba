using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.BattleSystem;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using BANWlLib.WeaponRestrictions;
using RimWorld;
using Verse;
using static BANWlLib.BattleSystem.BattleStatDefOf;

namespace BANWlLib.StudentGrowth;

//预览学生自身、装备、阶级与指定等级的属性，读数不受临时战斗状态干扰。
internal sealed class GrowthStats
{
    private readonly ThingDef race;
    private readonly Dictionary<StatDef, float> gear;
    private readonly TraitDegreeData[] traits;
    private readonly float health, attack, heal, healthRank, attackRank, attackFlat, healRank;

    //同一次选书复用武器、阶级和装备，加减数量时无需遍历全游戏的武器定义。
    internal GrowthStats(StudentData student, BaStudentDef def, int? previewRank = null)
    {
        race = def.kindDef.race;
        var pawn = student.StudentPawn;
        var basis = def.kindDef.GetModExtension<BattleBaseStatExtension>();
        var growth = def.kindDef.GetModExtension<BattleStarGrowthExtension>();
        var save = StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), student.DefName);
        int extra = save?.StudentExtra ?? race.GetCompProperties<HumanIntPropertyCompProperties>()?.defaultValue ?? 0;
        var thresholds = race.GetCompProperties<DamageReductionCompProperties>()?.customValueThresholds;
        int rank = previewRank ?? (pawn != null ? StudentRankUtility.GetCurrentRankLevel(pawn) :
            StudentStarProgress.RankAt(thresholds, extra));
        health = pawn == null ? basis?.initialHealth ?? 0 : BattleStatUtility.GetInitialHealth(pawn);
        heal = basis?.initialHeal ?? 0;
        ThingDef weapon = pawn != null ? pawn.equipment?.Primary?.def : StudentWeapon(def.kindDef);
        var projectile = weapon?.Verbs?.FirstOrDefault(v => v.defaultProjectile?.projectile != null)?.defaultProjectile.projectile;
        attack = pawn != null ? BattleStatUtility.GetWeaponBaseAttack(pawn) : projectile?.GetDamageAmount(weapon, null) ?? 0;
        healthRank = 1f + (growth?.healthPercent.Evaluate(rank) ?? 0);
        attackRank = 1f + (basis?.attackPercent ?? 0) + (growth?.attackPercent.Evaluate(rank) ?? 0);
        attackFlat = (basis?.attackFlat ?? 0) + (growth?.attackFlat.Evaluate(rank) ?? 0);
        healRank = 1f + (growth?.healPercent.Evaluate(rank) ?? 0);
        traits = pawn?.story != null ? pawn.story.traits.allTraits.Where(t => !t.Suppressed).Select(t => t.CurrentData).ToArray() :
            def.kindDef.forcedTraits?.Select(t => t.degree.HasValue ? t.def.DataAtDegree(t.degree.Value) : t.def.degreeDatas[0]).ToArray()
            ?? Array.Empty<TraitDegreeData>();
        var clothes = pawn?.apparel != null ? pawn.apparel.WornApparel.Select(a => a.def) :
            (IEnumerable<ThingDef>)def.kindDef.apparelRequired ?? Enumerable.Empty<ThingDef>();
        var equipment = student.equipment.Select(e => e.Apparel).Union(clothes).ToList();
        if (weapon != null) equipment.Add(weapon);
        gear = equipment.Where(e => e.equippedStatOffsets != null).SelectMany(e => e.equippedStatOffsets)
            .GroupBy(m => m.stat).ToDictionary(g => g.Key, g => g.Sum(m => m.value));
    }

    //待命学生使用 PawnKind 武器标签指定的默认武器。
    private static ThingDef StudentWeapon(PawnKindDef kind) =>
        kind.GetModExtension<WeaponWhitelistKindExtension>()?.allowedWeapons.FirstOrDefault() ??
        (kind.weaponTags == null ? null : DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => d.IsWeapon &&
            d.weaponTags != null && d.weaponTags.Any(kind.weaponTags.Contains)));

    //用与战斗系统相同的等级、阶级和装备乘区，护甲使用实际的利器防护百分比。
    internal string[] At(int level)
    {
        var offsets = StudentExperience.Levels.stages[level - 1].statOffsets;
        float Stat(StatDef stat)
        {
            float value = (race.statBases?.FirstOrDefault(m => m.stat == stat)?.value ?? stat.defaultBaseValue)
                + gear.GetValueOrDefault(stat) + (offsets?.FirstOrDefault(m => m.stat == stat)?.value ?? 0);
            foreach (var trait in traits) value += trait.statOffsets?.FirstOrDefault(m => m.stat == stat)?.value ?? 0;
            foreach (var trait in traits) value *= trait.statFactors?.FirstOrDefault(m => m.stat == stat)?.value ?? 1;
            return value;
        }
        float hp = ((health + Stat(BANW_InitialHealth)) * (1f + Stat(BANW_HealthLevelMultiplier)) * healthRank +
            Stat(BANW_HealthFlatBonus)) * (1f + Stat(BANW_HealthBonusMultiplier)) * 100f;
        float power = (attack * (1f + Stat(BANW_AttackLevelMultiplier)) * attackRank + attackFlat) *
            (1f + Stat(BANW_FinalDamageMultiplier));
        float healing = ((heal + Stat(BANW_InitialHeal)) * (1f + Stat(BANW_HealLevelMultiplier)) * healRank +
            Stat(BANW_HealFlatBonus)) * (1f + Stat(BANW_HealBonusMultiplier));
        return new[] { hp.ToString("0.#"), power.ToString("0.#"), Stat(StatDefOf.ArmorRating_Sharp).ToString("0.#%"), healing.ToString("0.#") };
    }
}
