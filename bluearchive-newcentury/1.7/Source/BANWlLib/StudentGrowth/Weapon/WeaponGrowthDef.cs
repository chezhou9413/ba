using System.Collections.Generic;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.Warehouse;
using RimWorld;
using Verse;

namespace BANWlLib.StudentGrowth;

//专一提供的面板点数，未填的属性为零。
public sealed class WeaponBaseStats
{
    public float attack, health, heal;
}

//当前星级的固定加成，体力保留学生面板的单位。
internal readonly record struct WeaponBonus(float Attack, float Health, float Heal);

//沿用手册技能的图标与说明字段，属性采用装备使用的原版偏移量。
public sealed class WeaponSkill : BaDef.Ability
{
    public int star;
    public List<StatModifier> statOffsets;
}

//每次解放固定消耗对应学生的文字，其余三个位置由材料表决定。
public sealed class WeaponUnlock
{
    public int eleph, credits;
    public float statIncrease;
    public Dictionary<WarehouseItemDef, int> materials = new();
    public WeaponSkill skill;
}

//专一由学生五星解锁，后续每一星对应一条解放记录。
public sealed class WeaponGrowthDef : Def
{
    public WeaponBaseStats baseStats = new();
    public List<WeaponUnlock> steps = new();
    internal static WeaponGrowthDef Current => DefDatabase<WeaponGrowthDef>.GetNamed("BANW_WeaponGrowth");
    internal int Maximum => steps.Count + 1;

    //只按专一基础值和逐星增长率计算，技能与学生自身属性不参与。
    internal WeaponBonus BonusAt(BaStudentDef student, int rank)
    {
        if (rank < 1) return default;
        var basis = student.BaStudentUI.WapenUI.weaponBaseStats ?? baseStats;
        float factor = 1f;
        for (int star = 2; star <= rank; star++)
            factor *= 1f + steps[star - 2].statIncrease;
        return new WeaponBonus(basis.attack * factor, basis.health * factor, basis.heal * factor);
    }

    //只覆盖当前形态、当前星级填入的字段，未指定的图标或数值继续使用通用项。
    internal WeaponSkill Skill(BaStudentDef student, int star)
    {
        var common = steps[star - 2].skill;
        var custom = student.BaStudentUI.WapenUI.weaponSkills?.Find(s => s.star == star);
        if (custom == null) return common;
        return new WeaponSkill
        {
            star = star,
            AbilityTitle = custom.AbilityTitle ?? common.AbilityTitle,
            AbilityTypeText = custom.AbilityTypeText ?? common.AbilityTypeText,
            AbilityImagePath = custom.AbilityImagePath ?? common.AbilityImagePath,
            AbilityIntroduction = custom.AbilityIntroduction ?? common.AbilityIntroduction,
            offSetX = custom.offSetX, offSetY = custom.offSetY,
            statOffsets = custom.statOffsets ?? common.statOffsets
        };
    }

    //已解锁各星的技能累加，同一规则用于属性预览和出击状态。
    internal IEnumerable<StatModifier> Offsets(BaStudentDef student, int rank)
    {
        for (int star = 2; star <= rank; star++)
            foreach (var offset in Skill(student, star).statOffsets)
                yield return offset;
    }

    //检查各星的属性增长率、技能和解放费用。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (steps.Count is < 1 or > 4) yield return "固有武器需要配置一至四个解放阶段。";
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            if (!float.IsFinite(step.statIncrease) || step.statIncrease < 0f) yield return $"专{i + 2}的属性增长率无效。";
            if (step.eleph <= 0 || step.credits < 0) yield return $"专{i + 2}的文字或信用点费用无效。";
            if (step.skill?.star != i + 2 || step.skill.statOffsets == null || string.IsNullOrEmpty(step.skill.AbilityImagePath))
                yield return $"专{i + 2}缺少对应星级的技能、图标或属性。";
            if (step.materials.Count > 3 || step.materials.Any(p => p.Value <= 0 ||
                p.Key.category is WarehouseCategory.Eleph or WarehouseCategory.Currency))
                yield return $"专{i + 2}最多配置三种额外材料，数量须为正，不能重复配置货币或神明文字。";
        }
    }
}
