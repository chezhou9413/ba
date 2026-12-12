using System;
using System.Linq;
using BANWlLib.mainUI.Images;
using BANWlLib.StudentEquipment;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.Warehouse;

//仓库共用一个浮窗，在卡片旁展示完整资料。
internal sealed class WarehouseItemTooltip
{
    private const float Width = 456, Padding = 16;
    private readonly RectTransform board, panel, divider;
    private readonly Image frame, icon;
    private readonly Text title, balance, description;

    internal bool Visible => panel.gameObject.activeSelf;

    //浮窗绘制在列表裁剪区外，鼠标仍可点击和滚动下面的物品。
    internal WarehouseItemTooltip(RectTransform board)
    {
        this.board = board;
        panel = Box(board, "悬浮道具详情", 0, 0, Width, 0);
        panel.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        Paint(panel, DetailBlue);
        var background = Box(panel, "底板", 0, 0, 0, 0);
        Fill(background, 2, 3, 2, 2);
        Paint(background, Color.white);
        frame = Picture(Box(panel, "物品框", Padding, 12, 98, 84));
        icon = ItemIcon(frame.rectTransform);
        title = Label(panel, "", 124, 12, Width - 124 - Padding, 0, 28, TextAnchor.UpperLeft, DetailBlue);
        balance = Label(panel, "", 124, 0, Width - 124 - Padding, 31, 23, TextAnchor.MiddleLeft);
        FitLine(balance, 18);
        divider = Box(panel, "分隔线", Padding, 0, Width - 2 * Padding, 2);
        Paint(divider, new Color32(208, 221, 231, 255));
        description = Label(panel, "", Padding, 0, Width - 2 * Padding, 0, 24,
            TextAnchor.UpperLeft, style: FontStyle.Normal);
        Hide();
    }

    //名称和说明按实际字体换行撑高，设计图同时列出升阶目标和用量。
    internal void Show(RectTransform card, WarehouseItemDef item, int count)
    {
        SetItemFrame(frame, item);
        BAUIImageCache.SetPooledImage(icon, item.iconPath);
        title.text = item.LabelCap;
        float titleHeight = Mathf.CeilToInt(title.preferredHeight) + 4;
        title.rectTransform.sizeDelta = new Vector2(title.rectTransform.sizeDelta.x, titleHeight);
        balance.rectTransform.anchoredPosition = new Vector2(124, -(14 + titleHeight));
        UpdateCount(item, count);
        description.text = item.description;
        if (item.category == WarehouseCategory.Design)
        {
            var rows = EquipmentUpgradeCost.TargetsUsing(item).Select(u => $"{u.target.LabelCap}　{u.count} 张");
            string upgrades = string.Join("\n", rows);
            if (upgrades.Length > 0) description.text += "\n升阶所需\n" + upgrades;
        }
        float split = Math.Max(103, 54 + titleHeight);
        divider.anchoredPosition = new Vector2(Padding, -split);
        float bodyHeight = Mathf.CeilToInt(description.preferredHeight) + 5;
        description.rectTransform.anchoredPosition = new Vector2(Padding, -(split + 12));
        description.rectTransform.sizeDelta = new Vector2(Width - 2 * Padding, bodyHeight);
        panel.sizeDelta = new Vector2(Width, split + 12 + bodyHeight + Padding);
        Place(card);
        panel.gameObject.SetActive(true);
    }

    //库存变化时只更新浮窗的数量。
    internal void UpdateCount(WarehouseItemDef item, int count) =>
        balance.text = $"{WarehouseItemDef.CategoryLabel(item.category)}　·　持有 {QuantityText(item, count)}";

    //优先贴卡片右侧，靠近右边时翻到左侧，底边留在仓库可见区域内。
    private void Place(RectTransform card)
    {
        Rect bounds = board.rect, tile = card.rect;
        Vector2 left = board.InverseTransformPoint(card.TransformPoint(tile.xMin, tile.yMax, 0));
        Vector2 right = board.InverseTransformPoint(card.TransformPoint(tile.xMax, tile.yMax, 0));
        float x = right.x - bounds.xMin + 8;
        if (x + Width > bounds.width - 8) x = left.x - bounds.xMin - Width - 8;
        x = Mathf.Clamp(x, 8, Mathf.Max(8, bounds.width - Width - 8));
        float top = Mathf.Clamp(bounds.yMax - left.y, 8, Mathf.Max(8, bounds.height - panel.sizeDelta.y - 8));
        panel.anchoredPosition = new Vector2(x, -top);
    }

    //移出卡片或离开仓库时收起详情。
    internal void Hide() => panel.gameObject.SetActive(false);
}
