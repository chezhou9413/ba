using System;
using System.Collections.Generic;
using Verse;

namespace BANWlLib.Warehouse;

//一条独立判定的掉落规则，既可写入全局列表，也可直接挂在 PawnKindDef 的 modExtensions 下。
public sealed class WarehouseDrop : DefModExtension
{
    public WarehouseItemDef item;
    public float chance = 1f;
    public SimpleCurve curve;
    public float ratio = 1f;
    public IntRange randomRange;

    //同种道具累加到本次实收数量，不能超过仓库剩余容量。
    internal void Roll(float points, WarehouseStock stock, Dictionary<WarehouseItemDef, int> rewards)
    {
        if (item == null || curve?.PointsCount == 0 || !Rand.Chance(chance)) return;
        float basis = curve?.Evaluate(points) ?? points;
        double quantity = Math.Round(basis * ratio, MidpointRounding.AwayFromZero) + randomRange.RandomInRange;
        if (!double.IsFinite(quantity) || quantity <= 0) return;

        rewards.TryGetValue(item, out int pending);
        int space = int.MaxValue - stock.Count(item) - pending;
        if (space > 0) rewards[item] = pending + (int)Math.Min(quantity, space);
    }

    //在读取 XML 时报告无效道具、概率、倍率、随机范围和曲线节点。
    public override IEnumerable<string> ConfigErrors()
    {
        if (item == null) yield return "item 必须指向仓库道具 WarehouseItemDef。";
        if (!float.IsFinite(chance) || chance < 0f || chance > 1f) yield return "chance 必须在 0 到 1 之间。";
        if (!float.IsFinite(ratio) || ratio < 0f) yield return "ratio 必须是非负的有限数。";
        if (randomRange.min > randomRange.max || randomRange.max == int.MaxValue ||
            (long)randomRange.max - randomRange.min >= int.MaxValue)
            yield return "randomRange 必须是有效的闭合整数范围，下限不能大于上限。";
        if (curve == null) yield break;
        if (curve.PointsCount == 0) yield return "curve 至少需要一个节点。";
        float last = float.NegativeInfinity;
        foreach (var point in curve)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || point.x <= last)
            {
                yield return "curve 各节点必须是有限数，横坐标必须严格递增。";
                yield break;
            }
            last = point.x;
        }
    }
}
