using System;
using System.Collections.Generic;
using BANWlLib.BaDef;
using BANWlLib.Tool;
using BANWlLib.Warehouse;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BANWlLib.StudentEquipment;

//普通装备按三个槽位互斥，专属装备另占爱用品槽。
public enum EquipmentSlot { A, B, C, Favorite }

//一个装备系列按阶数关联实物定义、属性和升阶材料。
public sealed class EquipmentSeriesDef : Def
{
    public EquipmentSlot slot;
    public List<ThingDef> tiers;
    public BaStudentDef owner;

    //普通装备通用，爱用品只开放给配置的学生形态。
    internal bool Fits(string studentId) => slot != EquipmentSlot.Favorite ||
        (owner != null && StudentIdentityUtility.GetStudentId(owner) == studentId);

    //按系列内的阶数定位仓库成品。
    internal WarehouseItemDef At(int tier) => WarehouseItemDef.Named(tiers[tier - 1].defName);

    //在加载定义时检查专属装备归属和各阶材料。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (slot == EquipmentSlot.Favorite && owner == null) yield return "爱用品缺少所属学生。";
        if (tiers.NullOrEmpty()) { yield return "没有配置装备阶数。"; yield break; }
        for (int i = 1; i < tiers.Count; i++)
            if (tiers[i]?.GetModExtension<EquipmentUpgradeCost>()?.items.NullOrEmpty() != false)
                yield return $"T{i + 1} 缺少强化材料。";
    }
}

//原版完成首次交叉引用后，为商店、仓库和存档生成相同标识的装备道具。
[HarmonyPatch(typeof(DefGenerator), nameof(DefGenerator.GenerateImpliedDefs_PreResolve))]
internal static class EquipmentItemGenerator
{
    //仓库道具与实物使用相同标识，取出或穿戴时可对应到同一件装备。
    private static void Postfix(bool hotReload)
    {
        foreach (var series in DefDatabase<EquipmentSeriesDef>.AllDefsListForReading)
        for (int i = 0; i < series.tiers.Count; i++)
        {
            var gear = series.tiers[i];
            var item = hotReload ? WarehouseItemDef.Find(gear.defName) : null;
            bool create = item == null;
            item ??= new WarehouseItemDef { defName = gear.defName, modContentPack = series.modContentPack };
            int separator = gear.label.IndexOf('-');
            item.label = gear.label.StartsWith("Lv.", StringComparison.OrdinalIgnoreCase) && separator >= 0
                ? gear.label.Substring(separator + 1) : gear.label;
            item.description = gear.description;
            item.category = WarehouseCategory.Equipment;
            item.frame = i >= 6 ? WarehouseFrame.Purple : i >= 3 ? WarehouseFrame.Gold : WarehouseFrame.Blue;
            item.iconPath = "1.7/Textures/" + gear.graphicData.texPath;
            item.series = series;
            item.tier = i + 1;
            if (create) DefGenerator.AddImpliedDef(item, hotReload);
        }
    }
}
