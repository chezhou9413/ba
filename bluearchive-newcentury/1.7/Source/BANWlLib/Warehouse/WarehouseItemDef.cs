using System.Collections.Generic;
using BANWlLib.StudentEquipment;
using Verse;

namespace BANWlLib.Warehouse;

//道具标签用于筛选，也区分仓库中可执行的用途。
public enum WarehouseCategory { Report, Eleph, Currency, Design, Equipment }

//物品格沿用素材的三种底色。
public enum WarehouseFrame { Blue, Gold, Purple }

//仓库中按数量保存的道具，每种沿用原来的物品标识。
public sealed class WarehouseItemDef : Def
{
    public string iconPath;
    public WarehouseCategory category;
    public WarehouseFrame frame;
    public float experience;
    public List<string> students;
    public string student;
    [Unsaved] public EquipmentSeriesDef series;
    [Unsaved] public int tier;
    public ThingDef Apparel => series.tiers[tier - 1];
    internal static WarehouseItemDef Credits => Named("BANW_Credits");
    internal static WarehouseItemDef Stones => Named("QinghuiStone");

    public bool Usable => category is WarehouseCategory.Report or WarehouseCategory.Eleph or WarehouseCategory.Design;
    public string FrameImage => frame switch { WarehouseFrame.Gold => "金物品框", WarehouseFrame.Purple => "紫物品框", _ => "蓝物品框" };

    //界面显示的标签名称。
    public static string CategoryLabel(WarehouseCategory tag) => tag switch
    {
        WarehouseCategory.Report => "经验书",
        WarehouseCategory.Eleph => "神明文字",
        WarehouseCategory.Currency => "货币",
        WarehouseCategory.Design => "装备设计图",
        WarehouseCategory.Equipment => "学生装备",
        _ => throw new System.ArgumentOutOfRangeException(nameof(tag))
    };

    //用配置的道具标识解析仓库奖励、价格和库存。
    public static WarehouseItemDef Named(string name) => DefDatabase<WarehouseItemDef>.GetNamed(name);
    internal static WarehouseItemDef Find(string name) => DefDatabase<WarehouseItemDef>.GetNamedSilentFail(name);
}
