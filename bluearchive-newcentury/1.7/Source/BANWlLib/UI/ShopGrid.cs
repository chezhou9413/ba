using System.Collections.Generic;
using BANWlLib.mainUI.pojo;
using BANWlLib.Warehouse;
using newpro;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib;

//三个商店分页共用可见行和预留行，只为窗口内的商品创建控件。
internal sealed class ShopGrid : MonoBehaviour
{
    private readonly List<shotData> cards = new();
    private readonly List<shot> ordered = new();
    private readonly List<string> currencies = new();
    private readonly Dictionary<string, int> balances = new();
    private List<shot> page;
    private shot focus;
    private int purchaseUnits, shopIndex = -1;
    private Transform shop;
    private RectTransform content;
    private ScrollRect scroll;
    private GridLayoutGroup grid;
    private WarehouseStock stock;
    private bool dirty, resetPosition, hasMapCurrency;
    private float nextMapCheck;
    private Vector2 lastSize;
    private int firstIndex = -1, columns, capacity;

    //沿用商店预制体的左上角锚点、单元尺寸和间距，位置由窗口控制。
    private void Awake()
    {
        content = (RectTransform)transform;
        grid = GetComponent<GridLayoutGroup>();
        grid.enabled = false;
        scroll = GetComponentInParent<ScrollRect>();
        scroll.onValueChanged.AddListener(OnScroll);
    }

    //页面打开期间合并仓库变动和购买通知。
    private void OnEnable()
    {
        UiMapData.isOpenShop = true;
        stock = WarehouseStock.Current;
        stock.Changed += MarkDirty;
        ShopEvents.OnRefreshAllButtons += MarkDirty;
        MarkDirty();
    }

    //退出商店时恢复原有层级，未展示的购买请求不带到下次打开。
    private void OnDisable()
    {
        UiMapData.isOpenShop = false;
        stock.Changed -= MarkDirty;
        ShopEvents.OnRefreshAllButtons -= MarkDirty;
        focus = null;
        purchaseUnits = 0;
        if (shopIndex >= 0)
        {
            shop.SetSiblingIndex(shopIndex);
            shopIndex = -1;
        }
    }

    //页面销毁时解除滚动回调。
    private void OnDestroy() => scroll.onValueChanged.RemoveListener(OnScroll);

    //一次购买会同时改变货币和库存，在帧末统一读取。
    private void MarkDirty() => dirty = true;

    //只记录目标分页与定位请求，在可见且尺寸确定后绑定。
    internal void ShowPage(List<shot> items, shot target = null, int units = 0)
    {
        if (page == items && target == null) return;
        if (page != items)
        {
            page = items;
            resetPosition = true;
            currencies.Clear();
            hasMapCurrency = false;
            foreach (shot item in page)
            {
                string currency = item.CurrencyDefName;
                if (currencies.Contains(currency)) continue;
                currencies.Add(currency);
                hasMapCurrency |= WarehouseItemDef.Find(currency) == null;
            }
            UiMapData.dsptext.text = "";
        }
        //从学生手册补货时让商店盖住详情页，返回后仍停留在原学生和原页签。
        if (target != null && shopIndex < 0)
        {
            shop = UiMapData.mainUI.transform.Find("shangdian");
            shopIndex = shop.GetSiblingIndex();
            shop.SetSiblingIndex(UiMapData.mainUI.transform.Find("cangku").GetSiblingIndex());
        }
        focus = target;
        purchaseUnits = units;
        MarkDirty();
    }

    //仓库货币随事件更新，地图上的实物货币仅在对应分页打开时低频检查。
    private void LateUpdate()
    {
        bool refresh = resetPosition || focus != null;
        if (dirty || hasMapCurrency && Time.unscaledTime >= nextMapCheck)
        {
            dirty = false;
            nextMapCheck = Time.unscaledTime + 0.5f;
            foreach (string currency in currencies)
            {
                int count = ItemUtility.GetTotalItemCount(currency);
                if (balances.TryGetValue(currency, out int old) && old == count) continue;
                balances[currency] = count;
                refresh = true;
            }
            if (refresh)
            {
                //可购买商品排在前面，组内保留配置顺序。
                ordered.Clear();
                foreach (shot item in page) if (CanBuy(item)) ordered.Add(item);
                foreach (shot item in page) if (!CanBuy(item)) ordered.Add(item);
            }
        }
        UpdateWindow(refresh);
    }

    //同一币种的所有商品共用一次余额查询。
    private bool CanBuy(shot item) => balances[item.CurrencyDefName] >= item.CurrencyAmount;

    //惯性滚动跨行时及时补齐新进入窗口的商品。
    private void OnScroll(Vector2 value)
    {
        if (isActiveAndEnabled && !dirty && !resetPosition && focus == null) UpdateWindow(false);
    }

    //按实际视口宽度计算列数和高度，材料跳转使用排序后的行号。
    private void UpdateWindow(bool refresh)
    {
        Vector2 size = new(content.rect.width, scroll.viewport.rect.height);
        if (size.x <= 0 || size.y <= 0)
        {
            firstIndex = -1;
            return;
        }
        Vector2 step = grid.cellSize + grid.spacing;
        int target = focus == null ? -1 : ordered.IndexOf(focus);
        if (refresh || size != lastSize)
        {
            lastSize = size;
            columns = Mathf.Max(1, Mathf.FloorToInt((size.x - grid.padding.horizontal + grid.spacing.x + 0.001f) / step.x));
            int rows = (ordered.Count + columns - 1) / columns;
            float height = Mathf.Max(size.y, grid.padding.vertical + rows * step.y - grid.spacing.y);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            Vector2 position = content.anchoredPosition;
            if (resetPosition || target >= 0)
            {
                scroll.StopMovement();
                position.y = target >= 0 ? grid.padding.top + target / columns * step.y : 0;
            }
            position.y = Mathf.Clamp(position.y, 0, height - size.y);
            content.anchoredPosition = position;
            resetPosition = false;
            capacity = Mathf.Min(ordered.Count, (Mathf.CeilToInt(size.y / step.y) + 3) * columns);
            while (cards.Count < capacity)
            {
                var card = GameObject.Instantiate(UiMapData.shop, content, false);
                var rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = Vector2.up;
                rect.sizeDelta = grid.cellSize;
                cards.Add(card.AddComponent<shotData>());
            }
            firstIndex = -1;
        }

        int first = Mathf.Max(0, Mathf.FloorToInt((content.anchoredPosition.y - grid.padding.top) / step.y) - 1) * columns;
        if (first == firstIndex) return;
        firstIndex = first;
        int end = Mathf.Min(first + capacity, ordered.Count);
        for (int slot = 0; slot < cards.Count; slot++)
        {
            //按商品索引循环利用卡片，滚过一行时只换绑离开视口的那一行。
            int index = first + (slot - first % cards.Count + cards.Count) % cards.Count;
            shotData card = cards[slot];
            if (index >= end)
            {
                card.gameObject.SetActive(false);
                continue;
            }
            var rect = (RectTransform)card.transform;
            rect.anchoredPosition = new Vector2(grid.padding.left + index % columns * step.x + grid.cellSize.x * rect.pivot.x,
                -grid.padding.top - index / columns * step.y - grid.cellSize.y * (1 - rect.pivot.y));
            card.Bind(ordered[index], CanBuy(ordered[index]));
            card.gameObject.SetActive(true);
            if (index == target)
            {
                UiMapData.dsptext.text = focus.ProductDescription;
                card.GetComponent<Button>().Select();
                //虚拟列表绑定到目标商品后才能打开购买框，余额不足时保留定位并显示原因。
                if (purchaseUnits > 0)
                {
                    if (card.gounauvbutton.interactable) card.OpenPurchase(purchaseUnits);
                    else UiMapData.dsptext.text = $"购买{focus.ProductName}需要 {focus.CurrencyAmount} 个{WarehouseItemDef.Named(focus.CurrencyDefName).label}，余额不足。";
                }
            }
        }
        focus = null;
        purchaseUnits = 0;
    }
}
