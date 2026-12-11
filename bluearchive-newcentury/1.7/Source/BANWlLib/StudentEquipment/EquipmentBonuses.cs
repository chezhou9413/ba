using System.Collections.Generic;
using System.Linq;
using BANWlLib.mainUI.pojo;
using RimWorld;
using Verse;

namespace BANWlLib.StudentEquipment;

//将装备定义的实际加成合并为学生的健康状态，原版和战斗系统都从同一属性读取。
public sealed class EquipmentBonuses : Hediff
{
    private List<ThingDef> worn = new();
    private HediffStage stage;
    public override HediffStage CurStage => stage ??= BuildStage();

    //随场上的小人保存属性来源，读档时无需等待打开手册。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref worn, "gear", LookMode.Def);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) stage = null;
    }

    //同一属性只写一项，保留来自不同槽位的全部数值。
    private HediffStage BuildStage() => new()
    {
        statOffsets = (worn ?? Enumerable.Empty<ThingDef>()).SelectMany(g => g.equippedStatOffsets ?? Enumerable.Empty<StatModifier>())
            .GroupBy(m => m.stat).Select(g => new StatModifier { stat = g.Key, value = g.Sum(m => m.value) }).ToList()
    };

    //换装时同时使移除与添加的属性缓存失效。
    internal static void Sync(StudentData student)
    {
        var pawn = student.StudentPawn;
        if (pawn?.health == null) return;
        var def = HediffDef.Named("BANW_StudentEquipmentBonuses");
        var effect = (EquipmentBonuses)pawn.health.hediffSet.GetFirstHediffOfDef(def);
        var gear = student.equipment.Select(i => i.Apparel).ToList();
        if (effect == null && gear.Count == 0 || effect != null && effect.worn.SequenceEqual(gear)) return;
        var touched = new HashSet<StatDef>();
        if (effect != null)
            foreach (var m in effect.CurStage.statOffsets) touched.Add(m.stat);
        if (gear.Count == 0) pawn.health.RemoveHediff(effect);
        else
        {
            bool add = effect == null;
            effect ??= (EquipmentBonuses)HediffMaker.MakeHediff(def, pawn);
            effect.worn = gear;
            effect.stage = effect.BuildStage();
            foreach (var m in effect.stage.statOffsets) touched.Add(m.stat);
            if (add) pawn.health.AddHediff(effect);
            else pawn.health.hediffSet.DirtyCache();
        }
        foreach (var stat in touched) stat.Worker.ClearCacheForThing(pawn);
    }
}
