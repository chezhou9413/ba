using System;
using System.Collections.Generic;
using System.Globalization;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.Images;
using newpro;
using RimUnity;
using RimUnity.EventSystems;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.Warehouse;

//根据视口宽度排布道具，滚动时复用屏幕附近的卡片。
internal sealed class WarehouseGrid
{
    private const float PreferredColumnWidth = 210f, Gap = 12;
    private readonly GameObject template;
    private readonly Vector2 tileSize;
    private readonly RectTransform content;
    private readonly ScrollRect scroll;
    private readonly WarehouseItemTooltip tooltip;
    private readonly List<Cell> cells = new();
    private readonly Action<WarehouseItemDef> select;
    private List<WarehouseItemDef> items = new();
    private WarehouseItemDef selected;
    private WarehouseStock stock;
    private Vector2 viewportSize;
    private int columns, visibleSlots;
    private float cardWidth, tileScale, rowStep;
    private int first = -1;
    private Cell hovered;
    private float showAt;

    //点击和悬停都读取这个复用格当前绑定的道具。
    private sealed class Cell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal WarehouseGrid grid;
        internal WarehouseItemDef item;
        internal RectTransform rect;
        internal Image frame, icon, marker;
        internal Text count, caption;

        //移入格子只预览，不改变当前选中项。
        public void OnPointerEnter(PointerEventData _) => grid.BeginHover(this);

        //移出或回收格子时撤销这个格子的预览。
        public void OnPointerExit(PointerEventData _) => grid.EndHover(this);

        //筛选或关闭页面可能直接停用格子。
        private void OnDisable() => grid.EndHover(this);
    }

    //视口跟随面板四边，卡片由实际可见区域按需创建。
    internal WarehouseGrid(RectTransform bounds, WarehouseItemTooltip tooltip, Action<WarehouseItemDef> select)
    {
        this.select = select;
        this.tooltip = tooltip;
        template = UiMapData.bundle.LoadAsset<GameObject>("Assets/BAWarehouse/WarehouseItemCell.prefab");
        tileSize = ((RectTransform)template.transform).sizeDelta;
        if (tileSize.x <= 0 || tileSize.y <= 0)
            throw new InvalidOperationException("仓库列表元素预制体的根节点需要设置正数宽高。");
        scroll = Scroll(bounds, out content);
        scroll.onValueChanged.AddListener(_ =>
        {
            if (hovered != null) BeginHover(hovered);
            Render(false);
        });
    }

    //从仓库预制体绑定显示库存所需的节点，卡片内部布局由 Unity 编辑器控制。
    private Cell CreateCell()
    {
        var instance = RimUnity.Object.Instantiate(template, content, false);
        var cell = instance.AddComponent<Cell>();
        cell.grid = this;
        cell.rect = (RectTransform)instance.transform;
        cell.rect.anchorMin = cell.rect.anchorMax = TopLeft;
        var face = cell.rect.Find("ItemFrame");
        cell.frame = face.GetComponent<Image>();
        cell.icon = face.Find("ItemIcon").GetComponent<Image>();
        cell.count = face.Find("Quantity").GetComponent<Text>();
        cell.caption = face.Find("Nameplate/ItemName").GetComponent<Text>();
        cell.marker = cell.rect.Find("SelectionFrame").GetComponent<Image>();
        BAUiClick.Bind(instance.GetComponent<Button>(), () => select(cell.item));
        return cell;
    }

    //按编队姓名字体的实测宽度保留单行，省略号也占用名称牌内的空间。
    private static void SetName(Text label, WarehouseItemDef item)
    {
        string full = item.LabelCap.ToString().ReplaceLineEndings(" ");
        label.text = full;
        float width = label.rectTransform.rect.width;
        if (label.preferredWidth <= width) return;
        int[] starts = StringInfo.ParseCombiningCharacters(full);
        for (int i = starts.Length - 1; i >= 0; i--)
        {
            label.text = full[..starts[i]] + "…";
            if (label.preferredWidth <= width) return;
        }
    }

    //库存、关键词或标签改变时更新列表；只有筛选或排序操作回到顶部。
    internal void Set(List<WarehouseItemDef> result, WarehouseItemDef selection, WarehouseStock inventory, bool reset)
    {
        items = result;
        selected = selection;
        stock = inventory;
        Layout(scroll.viewport.rect.size, reset);
    }

    //点选时只切换相关格子的边框，离屏格子在复用时读取最新选择。
    internal void Select(WarehouseItemDef item)
    {
        if (selected == item) return;
        foreach (Cell cell in cells)
        {
            if (cell.item == selected || cell.item == item)
                cell.marker.enabled = cell.item == item;
        }
        selected = item;
    }

    //鼠标停留片刻再展开，游戏暂停时也能查看。
    private void BeginHover(Cell cell)
    {
        hovered = cell;
        showAt = Time.unscaledTime + .22f;
        tooltip.Hide();
    }

    //只撤销来源卡片的浮窗，保留已经移入的新格子。
    private void EndHover(Cell cell)
    {
        if (cell == hovered) ClearHover();
    }

    //清除已经显示或尚在等待的浮窗。
    internal void ClearHover()
    {
        hovered = null;
        tooltip.Hide();
    }

    //窗口大小变化时重排，鼠标停稳后才读取当前道具的详情。
    internal void Update()
    {
        var size = scroll.viewport.rect.size;
        if (size != viewportSize) Layout(size, false);
        if (hovered != null && !tooltip.Visible && Time.unscaledTime >= showAt)
            tooltip.Show(hovered.rect, hovered.item, stock.Count(hovered.item));
    }

    //按视口宽度分列，整张卡连同选中框按预制体比例缩放，换列时保留滚动位置。
    private void Layout(Vector2 size, bool reset)
    {
        if (size.x <= 0 || size.y <= 0) return;
        float oldY = Math.Max(0, content.anchoredPosition.y);
        int oldFirst = rowStep > 0 ? (int)(oldY / rowStep) * columns : 0;
        bool resized = viewportSize != size;
        if (hovered != null && (reset || resized)) BeginHover(hovered);
        viewportSize = size;
        columns = Math.Max(1, (int)((size.x + Gap) / (PreferredColumnWidth + Gap)));
        cardWidth = (size.x - (columns - 1) * Gap) / columns;
        tileScale = cardWidth / tileSize.x;
        rowStep = tileSize.y * tileScale + Gap;
        int rows = (items.Count + columns - 1) / columns;
        float contentHeight = Math.Max(size.y, rows * rowStep - Gap);
        content.sizeDelta = new Vector2(0, contentHeight);
        float y = reset ? 0 : resized ? oldFirst / columns * rowStep : oldY;
        if (reset || resized) scroll.StopMovement();
        content.anchoredPosition = new Vector2(0, Math.Clamp(y, 0, contentHeight - size.y));
        visibleSlots = Math.Min(items.Count, columns * ((int)Math.Ceiling(size.y / rowStep) + 1));
        while (cells.Count < visibleSlots) cells.Add(CreateCell());
        Render(true);
    }

    //定位可见行并重用现有节点。
    private void Render(bool changed)
    {
        if (columns == 0) return;
        int start = Math.Max(0, (int)(content.anchoredPosition.y / rowStep)) * columns;
        if (!changed && start == first) return;
        first = start;
        for (int slot = 0; slot < cells.Count; slot++)
        {
            int index = first + slot;
            Cell c = cells[slot];
            if (slot >= visibleSlots || index >= items.Count) { c.rect.gameObject.SetActive(false); continue; }
            var item = items[index];
            c.rect.localScale = Vector3.one * tileScale;
            c.rect.anchoredPosition = new Vector2(index % columns * (cardWidth + Gap) + c.rect.pivot.x * cardWidth,
                -(index / columns * rowStep + (1 - c.rect.pivot.y) * tileSize.y * tileScale));
            if (c.item != item)
            {
                c.item = item;
                if (c == hovered) BeginHover(c);
                SetName(c.caption, item);
                SetItemFrame(c.frame, item);
                //长余额可利用物品框内侧留白，复用为普通材料时恢复原边距。
                c.count.margin = item.category == WarehouseCategory.Currency ? new Vector4(-17, -6, -8, 0) : Vector4.zero;
                BAUIImageCache.SetPooledImage(c.icon, item.iconPath);
            }
            c.rect.gameObject.SetActive(true);
            c.count.text = "x" + QuantityText(item, stock.Count(item));
            c.marker.enabled = item == selected;
        }
        if (hovered != null && tooltip.Visible) tooltip.UpdateCount(hovered.item, stock.Count(hovered.item));
    }
}
