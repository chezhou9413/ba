using System;
using System.Collections.Generic;
using Verse;

namespace BANWlLib.Warehouse;

//同一存档的所有地图共用库存，字典只保存正数量。
public sealed class WarehouseStock : GameComponent
{
    private Dictionary<WarehouseItemDef, int> counts = new();
    public static WarehouseStock Current => Verse.Current.Game.GetComponent<WarehouseStock>();
    public IEnumerable<WarehouseItemDef> Items => counts.Keys;
    public event Action Changed;
    internal int CreditBalance => Count(WarehouseItemDef.Credits);
    internal int StoneBalance => Count(WarehouseItemDef.Stones);
    internal bool FreeUpgradeCredits { get; private set; }

    //游戏负责库存的创建与读档。
    public WarehouseStock(Game game) { }

    //Def 引用按稳定的 defName 写入存档。
    public override void ExposeData()
    {
        Scribe_Collections.Look(ref counts, "BANW_WarehouseStock", LookMode.Def, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) counts ??= new();
    }

    //读取一种道具的余额，未持有时返回零。
    public int Count(WarehouseItemDef item) => counts.TryGetValue(item, out int n) ? n : 0;

    //本次游戏的养成调试开关，切换时让已打开的面板重新报价。
    internal void ToggleFreeUpgradeCredits()
    {
        FreeUpgradeCredits = !FreeUpgradeCredits;
        Changed?.Invoke();
    }

    //学生与装备养成共用信用点减免规则。
    internal int UpgradeCreditCost(int cost) => FreeUpgradeCredits ? 0 : cost;

    //发放奖励或商品并通知打开的仓库。
    public void Add(WarehouseItemDef item, int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        counts[item] = checked(Count(item) + amount);
        Changed?.Invoke();
    }

    //一次击杀的同类奖励已合并并核对容量，整批入库后统一刷新。
    internal void AddDrops(Dictionary<WarehouseItemDef, int> drops)
    {
        foreach (var pair in drops)
            counts[pair.Key] = checked(Count(pair.Key) + pair.Value);
        Changed?.Invoke();
    }

    //信用点和青辉石单独补足，神明精髓等其余物品沿用普通数量。
    internal int TopUpAll(int itemCount, int balance)
    {
        int changedKinds = 0;
        var credits = WarehouseItemDef.Credits;
        var stones = WarehouseItemDef.Stones;
        foreach (var item in DefDatabase<WarehouseItemDef>.AllDefsListForReading)
        {
            int targetCount = item == credits || item == stones ? balance : itemCount;
            if (Count(item) >= targetCount) continue;
            counts[item] = targetCount;
            changedKinds++;
        }
        if (changedKinds > 0) Changed?.Invoke();
        return changedKinds;
    }

    //每种已注册的学生装备各入库一件，整批处理后刷新仓库和装备页。
    internal (int added, int full) AddOneOfEachEquipment()
    {
        int added = 0, full = 0;
        foreach (var item in DefDatabase<WarehouseItemDef>.AllDefsListForReading)
        {
            if (item.category != WarehouseCategory.Equipment) continue;
            int count = Count(item);
            if (count == int.MaxValue)
            {
                full++;
                continue;
            }
            counts[item] = count + 1;
            added++;
        }
        if (added > 0) Changed?.Invoke();
        return (added, full);
    }

    //扣除单种道具；余额不足时保留原库存。
    public bool TryTake(WarehouseItemDef item, int amount)
    {
        if (amount <= 0 || Count(item) < amount) return false;
        Deduct(item, amount);
        Changed?.Invoke();
        return true;
    }

    //检查建筑所需的仓库材料是否齐全。
    internal bool CanPay(WarehouseCost cost)
    {
        foreach (var pair in cost.items)
            if (Count(pair.Key) < pair.Value) return false;
        return true;
    }

    //建筑完工时一次扣齐材料，再通知仓库界面。
    internal bool TryPay(WarehouseCost cost)
    {
        if (!CanPay(cost)) return false;
        foreach (var pair in cost.items) Deduct(pair.Key, pair.Value);
        Changed?.Invoke();
        return true;
    }

    //先核对信用点、材料和返还容量，整笔交易完成后只通知一次。
    internal bool TryExchange(IReadOnlyDictionary<WarehouseItemDef, int> costs, WarehouseItemDef returned, Action apply, int credits = 0)
    {
        if (credits < 0 || credits > CreditBalance) return false;
        if (returned != null && Count(returned) == int.MaxValue) return false;
        foreach (var pair in costs)
            if (pair.Value <= 0 || Count(pair.Key) < pair.Value) return false;
        if (credits > 0) Deduct(WarehouseItemDef.Credits, credits);
        foreach (var pair in costs) Deduct(pair.Key, pair.Value);
        if (returned != null) counts[returned] = Count(returned) + 1;
        apply();
        Changed?.Invoke();
        return true;
    }

    //移除已经用完的道具。
    private void Deduct(WarehouseItemDef item, int amount)
    {
        int left = counts[item] - amount;
        if (left == 0) counts.Remove(item);
        else counts[item] = left;
    }
}
