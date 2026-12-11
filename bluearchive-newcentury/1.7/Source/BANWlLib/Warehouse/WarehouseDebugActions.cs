using BANWlLib.Dev.Menus;
using RimWorld;
using Verse;

namespace BANWlLib.Warehouse;

//提供当前存档的仓库调试操作。
internal static class WarehouseDebugActions
{
    //切换 BAUI 养成的白银费用，材料仍从仓库实际扣除。
    [BADebugAction("学生档案", "切换 BAUI 升级免黄票")]
    private static void ToggleFreeUpgradeSilver()
    {
        var stock = WarehouseStock.Current;
        stock.ToggleFreeUpgradeSilver();
        Messages.Message(stock.FreeUpgradeSilver ? "已开启 BAUI 升级免黄票。" : "已恢复 BAUI 升级黄票费用。",
            MessageTypeDefOf.NeutralEvent, false);
    }

    //一次补齐所有种类，保留超过调试数量的库存。
    [BADebugAction("仓库", "补满仓库物品")]
    private static void FillWarehouse()
    {
        const int targetCount = 9_999;
        int changedKinds = WarehouseStock.Current.TopUpAll(targetCount);
        string message = changedKinds > 0
            ? $"已将 {changedKinds} 种仓库物品补至每种 {targetCount} 件。"
            : $"所有仓库物品都已达到每种 {targetCount} 件。";
        Messages.Message(message, MessageTypeDefOf.NeutralEvent, false);
    }

    //给当前存档发放各阶成品装备，每次点击每种增加一件。
    [BADebugAction("仓库", "添加所有装备到仓库")]
    private static void AddAllEquipment()
    {
        var (added, full) = WarehouseStock.Current.AddOneOfEachEquipment();
        string message = $"已向仓库添加 {added} 种装备，每种 1 件。";
        if (full > 0) message += $"另有 {full} 种已达到库存上限。";
        Messages.Message(message, MessageTypeDefOf.NeutralEvent, false);
    }
}
