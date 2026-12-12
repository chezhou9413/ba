using newpro;
using RimUnity;

namespace BANWlLib.Warehouse;

//顶栏、招募和商店的货币余额都取自本存档的仓库。
internal sealed class WarehouseBalanceDisplay : MonoBehaviour
{
    private WarehouseStock stock;
    private bool dirty;

    //每次打开主画布时显示当前存档的余额。
    private void OnEnable()
    {
        stock = WarehouseStock.Current;
        stock.Changed += MarkDirty;
        Refresh();
    }

    //随主画布关闭或重建解除库存订阅。
    private void OnDisable() => stock.Changed -= MarkDirty;

    //十连和批量升级可能连续发放或扣除多种道具。
    private void MarkDirty() => dirty = true;

    //同帧的多笔变动只显示结算后的余额。
    private void LateUpdate()
    {
        if (dirty) Refresh();
    }

    //仓库交易完成后同步更新商店和顶栏。
    private void Refresh()
    {
        dirty = false;
        UiMapData.jingcuixianshi.text = stock.Count(WarehouseItemDef.Named("Kami_Proplevel")).ToString();
        UiMapData.creditBalanceText.text = stock.CreditBalance.ToString("N0");
        UiMapData.qinghuishitext1.text = stock.StoneBalance.ToString("N0");
        if (UiMapData.stoneText != null) UiMapData.stoneText.text = UiMapData.qinghuishitext1.text;
    }
}
