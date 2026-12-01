using newpro;
using RimUnity;

namespace BANWlLib.Warehouse;

//商店的神明精髓随仓库收支刷新。
internal sealed class WarehouseBalanceDisplay : MonoBehaviour
{
    private WarehouseStock stock;

    //每次打开主画布时显示当前存档的余额。
    private void OnEnable()
    {
        stock = WarehouseStock.Current;
        stock.Changed += Refresh;
        MapComponent_EveryFrame.RefreshStoneBalance();
        Refresh();
    }

    //随主画布关闭或重建解除库存订阅。
    private void OnDisable() => stock.Changed -= Refresh;

    //刷新商店的神明精髓余额。
    private void Refresh()
    {
        UiMapData.jingcuixianshi.text = stock.Count(WarehouseItemDef.Named("Kami_Proplevel")).ToString();
    }
}
