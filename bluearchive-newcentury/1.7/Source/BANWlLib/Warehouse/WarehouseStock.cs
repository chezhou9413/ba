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

    //发放奖励或商品并通知打开的仓库。
    public void Add(WarehouseItemDef item, int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        counts[item] = checked(Count(item) + amount);
        Changed?.Invoke();
    }

    //扣除单种道具；余额不足时保留原库存。
    public bool TryTake(WarehouseItemDef item, int amount)
    {
        if (amount <= 0 || Count(item) < amount) return false;
        Deduct(item, amount);
        Changed?.Invoke();
        return true;
    }

    //配方里的所有种类都够用，才允许一次结算。
    internal bool CanPay(WarehouseCost cost, int units)
    {
        foreach (var pair in cost.items)
            if (Count(pair.Key) < (long)pair.Value * units) return false;
        return true;
    }

    //制作与建造只在主线程完成时扣一次，通知在全部余额更新后发送。
    internal bool TryPay(WarehouseCost cost, int units)
    {
        if (!CanPay(cost, units)) return false;
        foreach (var pair in cost.items) Deduct(pair.Key, checked(pair.Value * units));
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
