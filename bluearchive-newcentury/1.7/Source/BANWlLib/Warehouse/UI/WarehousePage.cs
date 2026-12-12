using System;
using System.Collections.Generic;
using System.Linq;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.Images;
using BANWlLib.mainUI.MonoComp;
using BANWlLib.StudentEquipment;
using BANWlLib.Tool;
using newpro;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.Warehouse;

//什亭之匣的道具仓库，和学生名册共用首页导航与返回栈。
internal sealed class WarehousePage : MonoBehaviour
{
    private const float DetailsWidth = 690;
    private WarehouseStock stock;
    private WarehouseGrid grid;
    private WarehouseInput search;
    private WarehouseUseDialog dialog;
    private WarehouseCategory? filter;
    private bool reversed, dirty;
    private WarehouseItemDef selected;
    private Image largeFrame, largeIcon;
    private RectTransform amountBox;
    private Text title, category, description, owned, useLabel, filterLabel, notice, empty;
    private Text upgradeTargets, blueprintAmounts;
    private Button use;
    private GameObject filterMenu, designList;
    private readonly List<(WarehouseCategory? category, Image face, Text label)> tagChoices = new();

    //启用首页现有的空置栏位，首次打开时创建仓库。
    internal static void Install(GameObject main)
    {
        var slot = (RectTransform)main.transform.Find("Buttom/suoding2");
        StyleEntry(slot, (RectTransform)main.transform.Find("Buttom/cangku"));
        var entry = slot.GetComponent<Button>();
        entry.interactable = true;
        WarehousePage page = null;
        BAUiClick.Bind(entry, () =>
        {
            if (page == null)
            {
                var root = Box(main.transform, "道具仓库", 0, 0, 0, 0);
                Fill(root);
                root.gameObject.SetActive(false);
                root.SetSiblingIndex(main.transform.Find("daohang").GetSiblingIndex());
                page = root.gameObject.AddComponent<WarehousePage>();
                page.Build(root);
            }
            OpenLayer(page.gameObject);
        });
    }

    //整张仓库卡随成员入口使用相同的尺寸和按压效果，标题与卡面一起着色。
    private static void StyleEntry(RectTransform slot, RectTransform template)
    {
        Vector2 position = slot.anchoredPosition;
        slot.anchorMin = template.anchorMin;
        slot.anchorMax = template.anchorMax;
        slot.pivot = template.pivot;
        slot.sizeDelta = template.sizeDelta;
        slot.localScale = template.localScale;
        slot.anchoredPosition = position;
        var image = slot.GetComponent<Image>();
        var face = template.GetComponent<Image>();
        image.type = face.type;
        image.preserveAspect = face.preserveAspect;
        BAUIImageCache.SetPooledImage(image, Art + "仓库入口");
        var button = slot.GetComponent<Button>();
        var peer = template.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = peer.transition;
        button.colors = peer.colors;
        slot.Find("Text").gameObject.SetActive(false);
    }

    //导航下面的区域全部分给详情和物品列表，弹窗遮罩覆盖整个画布。
    private void Build(RectTransform root)
    {
        Paint(root, Navy, true);
        var board = Box(root, "仓库主体", 0, 0, 0, 0);
        Fill(board, top: ((RectTransform)root.parent.Find("daohang")).rect.height);
        var left = Box(board, "详情", 0, 0, DetailsWidth, 0, Vector2.zero, TopLeft);
        BuildDetails(left);
        var right = Box(board, "物品面板", 0, 0, 0, 0);
        Fill(right, left: DetailsWidth + 8);
        BuildInventory(right, new WarehouseItemTooltip(board));
        CreateFilterMenu(board);
        dialog = new WarehouseUseDialog(root, message =>
        {
            Refresh(false);
            notice.text = message;
        });
    }

    //详情垂直居中，持有数量和使用按钮固定在底部。
    private void BuildDetails(RectTransform left)
    {
        Paint(left, Paper);
        var header = Row(left, "标题栏", 0, 0, 0, 86);
        Paint(header, Navy);
        Label(header, "道具详情", 0, 0, DetailsWidth, 86, 40, TextAnchor.MiddleCenter, Color.white);
        var middle = Box(left, "详情可用区域", 0, 0, 0, 0);
        Fill(middle, top: 86, bottom: 184);
        var info = Box(middle, "道具资料", 0, 0, DetailsWidth, 544);
        Center(info);
        largeFrame = Picture(Box(info, "物品框", 196, 0, 298, 248));
        largeIcon = ItemIcon(largeFrame.rectTransform);
        category = Label(info, "", 20, 260, 650, 43, 27, color: DetailBlue, style: FontStyle.BoldAndItalic);
        title = Label(info, "", 20, 308, 650, 70, 45);
        FitLine(title, 27);
        description = Label(info, "", 44, 392, 602, 152, 30, TextAnchor.UpperLeft, style: FontStyle.Normal);
        var upgrades = Box(info, "设计图用途", 44, 385, 602, 174);
        designList = upgrades.gameObject;
        Label(upgrades, "升阶目标", 0, 0, 450, 38, 26, TextAnchor.MiddleLeft, DetailBlue);
        Label(upgrades, "所需图纸", 450, 0, 152, 38, 26, TextAnchor.MiddleRight, DetailBlue);
        upgradeTargets = Label(upgrades, "", 0, 43, 478, 131, 29, TextAnchor.UpperLeft, style: FontStyle.Normal);
        blueprintAmounts = Label(upgrades, "", 478, 43, 124, 131, 29, TextAnchor.UpperRight, style: FontStyle.Normal);
        designList.SetActive(false);
        var footer = Box(left, "道具操作", 0, -184, DetailsWidth, 184, Vector2.zero);
        notice = Label(footer, "", 40, 0, 610, 56, 25, TextAnchor.MiddleLeft, style: FontStyle.Normal);
        amountBox = Box(footer, "持有", 24, 79, 350, 72);
        QuantitySkin(Paint(amountBox, Color.white));
        Label(amountBox, "持有数量", 19, 0, 145, 72, 27, TextAnchor.MiddleLeft, Color.white);
        owned = Label(amountBox, "", 163, 0, 163, 72, 36, TextAnchor.MiddleRight, Color.white);
        FitLine(owned, 20);
        use = ShopAction(footer, "goumai", "使用", 394, 71, 270, OpenUse);
        //页面创建时还未启用，直接绑定商店按钮的标题节点。
        useLabel = use.transform.Find("Text").GetComponent<Text>();
    }

    //面板与搜索框延伸到右边缘，工具按钮和下拉菜单始终从右上角定位。
    private void BuildInventory(RectTransform right, WarehouseItemTooltip tooltip)
    {
        SlicedSkin(Paint(right, Color.white), "背景框", new Vector4(26, 28, 26, 132), 1.35f);
        Label(right, "持有道具", 33, 6, 340, 75, 40, TextAnchor.MiddleLeft, Color.white);
        var tags = IconButton(right, "筛选按钮", -410, 7, 265, 70, OpenFilter, Vector2.one);
        filterLabel = TabLabel((RectTransform)tags.transform, "全部道具", 30, FontStyle.Bold, left: .215f, right: .145f);
        FitLine(filterLabel, 24);
        IconButton(right, "三↑", -128, 7, 109, 70, () => { reversed = !reversed; Refresh(true); }, Vector2.one);
        var entry = Row(right, "关键词", 28, 108, 142, 70);
        search = WarehouseInput.Create(entry, "搜索道具", 78, false);
        search.Field.onValueChanged.AddListener(_ => Refresh(true));
        IconButton(right, "放大镜", -121, 105, 88, 73,
            () => { Refresh(true); search.Field.ActivateInputField(); }, Vector2.one);
        var list = Box(right, "物品列表", 0, 0, 0, 0);
        Fill(list, 28, 198, 22, 28);
        grid = new WarehouseGrid(list, tooltip, SelectItem);
        empty = Label(Row(right, "空列表提示", 30, 294, 55, 80), "", 32);
    }

    //标签在同一菜单中互斥选择，可与关键词叠加。
    private void CreateFilterMenu(RectTransform board)
    {
        var cover = Box(board, "筛选菜单", 0, 0, 0, 0);
        Fill(cover);
        filterMenu = cover.gameObject;
        Click(Paint(cover, Color.clear), GoBack);
        var menu = Box(cover, "分类", -410, 78, 322, 10 + 90 * (1 + Enum.GetValues<WarehouseCategory>().Length), Vector2.one);
        Paint(menu, Paper, true);
        AddTag(menu, null, 0);
        int i = 1;
        foreach (WarehouseCategory tag in Enum.GetValues<WarehouseCategory>()) AddTag(menu, tag, i++);
        filterMenu.SetActive(false);
    }

    //绑定一个标签行。
    private void AddTag(Transform menu, WarehouseCategory? tag, int row)
    {
        var rect = Box(menu, "标签", 6, 5 + row * 90, 310, 88);
        var face = Picture(rect);
        Click(face, () =>
        {
            filter = tag;
            GoBack();
            Refresh(true);
        });
        var label = TabLabel(rect, tag.HasValue ? WarehouseItemDef.CategoryLabel(tag.Value) : "全部道具", 32);
        tagChoices.Add((tag, face, label));
    }

    //每次展开时按当前筛选项点亮商店页签。
    private void OpenFilter()
    {
        grid.ClearHover();
        OpenLayer(filterMenu);
        foreach (var tag in tagChoices)
        {
            ShopButtonPage.ApplyTabStyle(tag.face, tag.label, tag.category == filter);
            if (tag.category == filter) tag.face.GetComponent<Button>().Select();
        }
    }

    //每次打开都取当前游戏的库存。
    private void OnEnable()
    {
        stock = WarehouseStock.Current;
        stock.Changed += MarkDirty;
        Refresh(false);
    }

    //离开页面时释放订阅，隐藏未完成的选择。
    private void OnDisable()
    {
        if (stock != null) stock.Changed -= MarkDirty;
        grid?.ClearHover();
        filterMenu?.SetActive(false);
    }

    //将同一帧多笔奖励合并为一次界面刷新。
    private void MarkDirty() => dirty = true;

    //游戏暂停时也能反映仓库余额变化。
    private void LateUpdate()
    {
        grid.Update();
        if (!dirty) return;
        Refresh(false);
        dialog.RefreshVisible();
    }

    //点选只切换选中框和详情。若同帧库存已变，先从实际库存重新确定选中项。
    private void SelectItem(WarehouseItemDef item)
    {
        if (dirty)
        {
            Refresh(false, item);
            dialog.RefreshVisible();
            return;
        }
        grid.Select(item);
        RefreshDetails(item);
    }

    //合并标签与中文名称查询，仅枚举正库存并更新当前选择。
    private void Refresh(bool reset, WarehouseItemDef preferred = null)
    {
        dirty = false;
        string term = search.Field.text.Trim();
        var items = stock.Items.Where(i => (!filter.HasValue || i.category == filter.Value) &&
            i.LabelCap.ToString().Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(i => i.category).ThenBy(i => i.LabelCap.ToString(), StringComparer.CurrentCulture)
            .ThenBy(i => i.defName, StringComparer.Ordinal).ToList();
        if (reversed) items.Reverse();
        var next = preferred ?? selected;
        if (next == null || !items.Contains(next)) next = items.FirstOrDefault();
        grid.Set(items, next, stock, reset);
        filterLabel.text = filter.HasValue ? WarehouseItemDef.CategoryLabel(filter.Value) : "全部道具";
        empty.text = next != null ? "" : (stock.Items.Any() ? "没有找到匹配的道具" : "仓库暂无道具");
        RefreshDetails(next);
    }

    //更新所选道具的资料、持有数量和操作条件。
    private void RefreshDetails(WarehouseItemDef next)
    {
        if (next != selected)
        {
            selected = next;
            ShowItem();
        }
        largeFrame.gameObject.SetActive(selected != null);
        title.text = selected?.LabelCap.ToString() ?? "未选择道具";
        category.text = selected == null ? "" : WarehouseItemDef.CategoryLabel(selected.category);
        owned.text = selected == null ? "0" : QuantityText(selected, stock.Count(selected));
        use.interactable = UpdateUseHint();
        useLabel.text = selected?.category == WarehouseCategory.Equipment ? "取出一件" : use.interactable ? "前往使用" : "不可使用";
    }

    //切换道具时读取图标和升阶用途，数量刷新时沿用当前详情。
    private void ShowItem()
    {
        if (selected != null)
        {
            SetItemFrame(largeFrame, selected);
            BAUIImageCache.SetImage(largeIcon, selected.iconPath);
        }
        description.text = selected?.description ?? "";
        bool design = selected?.category == WarehouseCategory.Design;
        designList.SetActive(design);
        description.gameObject.SetActive(!design);
        //货币自动扣除，把禁用按钮占用的空间留给完整余额。
        bool currency = selected?.category == WarehouseCategory.Currency;
        use.gameObject.SetActive(!currency);
        amountBox.sizeDelta = new Vector2(currency ? 640 : 350, 72);
        owned.rectTransform.sizeDelta = new Vector2(currency ? 453 : 163, 72);
        owned.fontSize = currency ? 50 : 36;
        FitLine(owned, 20);
        if (!design) return;
        var upgrades = EquipmentUpgradeCost.TargetsUsing(selected).ToList();
        upgradeTargets.text = string.Join("\n", upgrades.Select(u => u.target.LabelCap.ToString()));
        blueprintAmounts.text = string.Join("\n", upgrades.Select(u => u.count + " 张"));
    }

    //按当前道具重新给出使用条件，区分缺少适用学生和学生已满。
    private bool UpdateUseHint()
    {
        notice.text = "";
        if (selected == null) return false;
        if (selected.Usable)
        {
            var targets = WarehouseStudentTarget.Find(selected, out string hint);
            notice.text = hint;
            return targets.Count > 0;
        }
        if (selected == WarehouseItemDef.Credits)
            notice.text = "学生升级、装备升阶和商店购物时自动扣除信用点。";
        else if (selected == WarehouseItemDef.Stones)
            notice.text = "招募学生时自动扣除青辉石，单抽消耗 120，十连消耗 1,200。";
        else if (selected.category == WarehouseCategory.Currency)
            notice.text = "可用于商店兑换和建造基沃托斯制作台。";
        else if (selected.category == WarehouseCategory.Equipment)
        {
            notice.text = "在学生详情中穿戴，也可取出供基地使用。";
            return Verse.Find.CurrentMap?.IsPlayerHome == true;
        }
        return false;
    }

    //养成道具跳转到学生的使用页，成品装备沿用取出操作。
    private void OpenUse()
    {
        if (selected?.category == WarehouseCategory.Equipment)
        {
            var gear = selected;
            var map = Verse.Find.CurrentMap;
            if (map?.IsPlayerHome == true && ItemUtility.TryRemoveItem(gear.defName, 1,
                () => PawnDropHelper.DropProp(map, gear.Apparel, 1) != null)) Refresh(false);
            return;
        }
        if (selected == null || !selected.Usable) return;
        grid.ClearHover();
        dialog.Open(selected);
    }
}
