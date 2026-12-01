using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace BANWlLib.Warehouse;

//从剧本的一项起始资源直接发放仓库库存。
public sealed class ScenPart_WarehouseStock : ScenPart
{
    public WarehouseItemDef item;
    public int count = 1;
    private string countBuffer;

    //只有新游戏开始时发放，后续建图和读档复用已有库存。
    public override void PostGameStart() => WarehouseStock.Current.Add(item, count);

    //保留玩家保存或分享的剧本参数。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref item, "item");
        Scribe_Values.Look(ref count, "count", 1);
    }

    //手动添加剧本条目时给出可编辑的起始道具。
    public override void Randomize() => item = WarehouseItemDef.Named("Kami_Proplevel");

    //沿用剧本编辑器的道具选择与数量输入。
    public override void DoEditInterface(Listing_ScenEdit listing)
    {
        Rect row = listing.GetScenPartRect(this, RowHeight * 2);
        row.height = RowHeight;
        if (Widgets.ButtonText(row, item.LabelCap))
        {
            var choices = DefDatabase<WarehouseItemDef>.AllDefs.OrderBy(i => i.label)
                .Select(i => new FloatMenuOption(i.LabelCap, () => item = i)).ToList();
            Find.WindowStack.Add(new FloatMenu(choices));
        }
        row.y += RowHeight;
        Widgets.TextFieldNumeric(row, ref count, ref countBuffer, 1);
    }

    //沿用原版起始物资清单在剧本摘要中的位置。
    public override string Summary(Scenario scen) =>
        ScenSummaryList.SummaryWithList(scen, "PlayerStartsWith", ScenPart_StartingThing_Defined.PlayerStartWithIntro);

    //提示该项开局物资直接发至仓库。
    public override IEnumerable<string> GetSummaryListEntries(string tag)
    {
        if (tag == "PlayerStartsWith") yield return item.LabelCap + " ×" + count + "（仓库）";
    }
}
