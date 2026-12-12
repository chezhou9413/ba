using BANWlLib.Dev.Menus;
using RimWorld;
using Verse;

namespace BANWlLib.Warehouse;

//提供当前存档的仓库调试操作。
internal static class WarehouseDebugActions
{
    //切换养成的信用点费用，材料仍从仓库实际扣除。
    [BADebugAction("学生档案", "切换 BAUI 升级免信用点")]
    private static void ToggleFreeUpgradeCredits()
    {
        var stock = WarehouseStock.Current;
        stock.ToggleFreeUpgradeCredits();
        Messages.Message(stock.FreeUpgradeCredits ? "已开启 BAUI 升级免信用点。" : "已恢复 BAUI 升级信用点费用。",
            MessageTypeDefOf.NeutralEvent, false);
    }

    //单独补足顶栏两种货币，保留超过调试目标的库存。
    [BADebugAction("仓库", "补满仓库物品")]
    private static void FillWarehouse()
    {
        const int itemCount = 9_999, balance = 999_999_999;
        int changedKinds = WarehouseStock.Current.TopUpAll(itemCount, balance);
        string message = changedKinds > 0
            ? $"已补充 {changedKinds} 种库存。信用点和青辉石各补至 {balance:N0}，其他物品各补至 {itemCount:N0}。"
            : $"信用点和青辉石均已达到 {balance:N0}，其他物品均已达到 {itemCount:N0}。";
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
