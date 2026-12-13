using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.uicreater.tool;
using BANWlLib.Warehouse;
using MyCoolMusicMod;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimUnity;
using RimUnity.UI;
using Verse;

namespace BANWlLib.mainUI.MonoComp
{
    //按商品份数结算仓库或地图上的货币与商品。
    public class pilianggoumai:MonoBehaviour
    {
        //商品名
        public string goodName;
        //商品价格
        public int goodPrice;
        //货币
        public string currency;
        // 商品数量
        public int goodAmount;

        //显示购买数量
        public Engine.UI.Text amountText;
        //显示总计
        public Engine.UI.Text totalText;
        //滑条
        public Slider Slider;
        private WarehouseItemDef warehouseProduct;
        private WarehouseStock stock;
        private bool mapCurrency, dirty;
        private float nextMapCheck;
        private int limit, displayedUnits = -1;

        //打开时立即记录购买内容，列表换行不会改变已经打开的订单。
        internal void Initialize(shotData shotData, int initialUnits)
        {
            dirty = true;
            goodName = shotData.shot.ProductDefName;
            warehouseProduct = WarehouseItemDef.Find(goodName);
            goodPrice = shotData.shot.CurrencyAmount;
            currency = shotData.shot.CurrencyDefName;
            mapCurrency = WarehouseItemDef.Find(currency) == null;
            goodAmount = shotData.shot.ProductAmount;
            this.transform.Find("pilianggoumai/shangpingname").GetComponent<Engine.UI.Text>().text = shotData.shot.ProductName;
            imgcvT2d.SetImage(transform.Find("pilianggoumai/goodback/good").GetComponent<Image>(), shotData.ProductIcon);
            imgcvT2d.SetImage(transform.Find("pilianggoumai/buttommin2/huobiimage").GetComponent<Image>(), shotData.CurrencyIcon);
            imgcvT2d.SetImage(transform.Find("pilianggoumai/buttommin1/huobiimage").GetComponent<Image>(), shotData.CurrencyIcon);
            this.transform.Find("pilianggoumai/buttommin2/cont").GetComponent<Engine.UI.Text>().text = goodPrice.ToString();
            this.transform.Find("pilianggoumai/goodback").GetComponent<Image>().sprite = shotData.gameObject.transform.Find("pingzhi/" + shotData.shot.ProductQuality).GetComponent<Image>().sprite;
            amountText = this.transform.Find("pilianggoumai/goodback/cont").GetComponent<Engine.UI.Text>();
            totalText = this.transform.Find("pilianggoumai/buttommin1/cont").GetComponent<Engine.UI.Text>();
            Slider = this.transform.Find("pilianggoumai/Slider").GetComponent<Slider>();
            Slider.wholeNumbers = true;
            setCloseButtom();
            setBuyButtom();
            RefreshAmount(initialUnits);
        }

        //仓库变更可能同时影响余额和可存数量。
        private void OnEnable()
        {
            stock = WarehouseStock.Current;
            stock.Changed += MarkDirty;
            MarkDirty();
        }

        //关闭弹窗后解除库存通知。
        private void OnDisable() => stock.Changed -= MarkDirty;

        //一次结算只需重新计算一次购买上限。
        private void MarkDirty() => dirty = true;

        //用整数计算余额和商品容量，滑条只负责选择份数。
        private int MaxUnits()
        {
            int room = int.MaxValue - (warehouseProduct == null ? 0 : WarehouseStock.Current.Count(warehouseProduct));
            return Math.Min(ItemUtility.GetTotalItemCount(currency) / goodPrice, room / goodAmount);
        }

        //大额交易取整到实际可购买的份数，避免浮点显示超出库存。
        private int SelectedUnits(int limit) => (int)Math.Min((double)Slider.value, limit);

        //跟随商店关闭，否则同步所选份数。
        void Update()
        {
            if (!UiMapData.isOpenShop)
            {
                GameObject.Destroy(this.gameObject);
                return;
            }
            RefreshAmount();
        }

        //仅在余额变化时调整范围，拖动期间只在整数份数改变时更新文字。
        private void RefreshAmount(int initialUnits = 0)
        {
            if (dirty || mapCurrency && Time.unscaledTime >= nextMapCheck)
            {
                dirty = false;
                nextMapCheck = Time.unscaledTime + 0.5f;
                limit = MaxUnits();
                Slider.minValue = limit == 0 ? 0 : 1;
                Slider.maxValue = limit;
                //只在打开时预选可负担的份数，后续刷新保留玩家调整的数量。
                if (initialUnits > 0) Slider.value = Math.Min(initialUnits, limit);
            }
            int units = SelectedUnits(limit);
            if (displayedUnits == units) return;
            displayedUnits = units;
            amountText.text = "X" + units;
            totalText.text = (goodPrice * units).ToString();
        }
        //关闭按钮和取消按钮共用本次购买窗口。
        void setCloseButtom()
        {
            this.transform.Find("pilianggoumai/Close").GetComponent<Button>().onClick.AddListener(() =>
            {
                GameObject.Destroy(this.gameObject);
            });
            this.transform.Find("pilianggoumai/quxiao").GetComponent<Button>().onClick.AddListener(() =>
            {
                GameObject.Destroy(this.gameObject);
            });
        }

        //成功交付后刷新余额与商店条目。
        void setBuyButtom()
        {
            this.transform.Find("pilianggoumai/goumai").GetComponent<Button>().onClick.AddListener(() =>
            {
                int limit = MaxUnits();
                int units = SelectedUnits(limit);
                if (units < 1 || Slider.value > (float)limit)
                {
                    BamessageUI.ShowBaMessageUI("购买失败", "余额或仓库可存数量不足。", "返回");
                    return;
                }
                var physical = warehouseProduct == null ? DefDatabase<ThingDef>.GetNamed(goodName) : null;
                int quantity = checked(units * goodAmount);
                if (!ItemUtility.TryRemoveItem(currency, checked(units * goodPrice), () =>
                {
                    if (warehouseProduct == null) return PawnDropHelper.DropProp(Find.CurrentMap, physical, quantity) != null;
                    WarehouseStock.Current.Add(warehouseProduct, quantity);
                    return true;
                }))
                {
                    BamessageUI.ShowBaMessageUI("购买失败", "余额不足或商品无法交付。", "返回");
                    return;
                }
                LoopBGMManager.playEffAudio("shotgoumai");
                ShopEvents.RaiseRefresh();
                GameObject.Destroy(this.gameObject);
            });
        }
    }
}
