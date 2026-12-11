using newpro;
using RimUnity;

namespace BANWlLib.Warehouse;

//顶栏显示当前地图的黄票，商店显示仓库的神明精髓。
internal sealed class WarehouseBalanceDisplay : MonoBehaviour
{
    private WarehouseStock stock;
    private int displayedCredits = -1;
    private float nextCreditRead;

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

    //切换地图或暂停游戏时，顶栏仍能读取当前余额。
    private void Update()
    {
        if (Time.unscaledTime >= nextCreditRead) RefreshCredits();
    }

    //仓库交易完成后同步更新商店和顶栏。
    private void Refresh()
    {
        UiMapData.jingcuixianshi.text = stock.Count(WarehouseItemDef.Named("Kami_Proplevel")).ToString();
        RefreshCredits();
    }

    //仅在数值改变时重绘黄票数量。
    private void RefreshCredits()
    {
        nextCreditRead = Time.unscaledTime + .5f;
        int credits = ItemUtility.CreditBalance;
        if (displayedCredits == credits) return;
        displayedCredits = credits;
        UiMapData.huangpiaotext1.text = credits.ToString("N0");
    }
}
