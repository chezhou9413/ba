using System;
using System.Linq;
using BANWlLib.mainUI.Images;
using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.StudentGrowth;

//按素材原始的 1296 × 705 坐标排版，窗口内的文字、图片和交互区域统一缩放。
internal sealed class WeaponGrowthView
{
    private const string Folder = "1.7/UIAssets/WeaponGrowth/";
    internal const string BlueStar = Folder + "星星";
    private static readonly Color Missing = new Color32(255, 130, 122, 255);
    private static readonly Color Increase = new Color32(36, 175, 108, 255);
    private readonly Text name, type, rank, fee, hint, caption;
    private readonly Text[] current = new Text[3], next = new Text[3];
    private readonly Image[] ownedStars, currentStars, nextStars;
    private readonly Button confirm;
    private readonly Image[] empty = new Image[4], icons = new Image[4];
    private readonly Text[] counts = new Text[4];
    private readonly Button[] materials = new Button[4];
    private readonly WeaponSkillView skills;
    internal readonly Image Weapon;

    //通过现有图片缓存读取每个独立切片，避免把预览图当作界面底图。
    internal static Image Art(Transform parent, string file, float x, float y, float width, float height)
    {
        var image = Picture(Box(parent, file, x, y, width, height));
        BAUIImageCache.SetImmediateImage(image, Folder + file);
        return image;
    }

    //固定布局只创建一次，切换学生时重用材料框和技能栏。
    internal WeaponGrowthView(RectTransform shade, WeaponGrowthWindow window)
    {
        var body = Box(shade, "固有武器成长", 0, 0, 1296, 705);
        Center(body);
        body.localScale = Vector3.one * 1.21f;
        Art(body, "大背景板", 0, 0, 1296, 705);
        Art(body, "背景板", 20, 87, 1256, 599);
        Label(body, "固有武器成长", 398, 4, 500, 60, 34, color: Navy);
        var close = Box(body, "关闭", 1217, 2, 68, 66);
        Click(Paint(close, Color.clear), GoBack).targetGraphic = Art(close, "×", 17, 16, 33, 33);
        Label(body, "极限解放", 180, 95, 936, 68, 32, color: DetailBlue);

        Art(body, "武器展示框说明", 39, 172, 548, 250);
        Art(body, "武器展示框", 50, 185, 526, 137);
        Weapon = Picture(Box(body, "专武", 106, 190, 408, 126));
        type = Label(body, "", 392, 274, 169, 40, 23, TextAnchor.MiddleRight, DetailBlue, FontStyle.BoldAndItalic);
        FitLine(type, 16);
        Label(body, "固有武器", 55, 322, 240, 42, 23, TextAnchor.MiddleLeft, DetailBlue, FontStyle.BoldAndItalic);
        rank = Label(body, "", 365, 322, 200, 42, 23, TextAnchor.MiddleRight, DetailBlue);
        name = Label(body, "", 54, 369, 318, 48, 29, TextAnchor.MiddleLeft, Navy);
        FitLine(name, 16);
        ownedStars = StarRow(body, 377, 374, 37);
        Art(body, "能力值", 39, 434, 546, 41);
        Label(body, "专武加成", 39, 432, 546, 42, 26, color: Color.white);
        Art(body, "能力数值框", 37, 476, 549, 196);
        Label(body, "星级", 55, 477, 99, 44, 23, TextAnchor.MiddleLeft, DetailBlue);
        currentStars = StarRow(body, 161, 481, 34);
        nextStars = StarRow(body, 386, 481, 34);
        Label(body, "→", 331, 476, 55, 44, 25, color: Color.gray);
        string[] labels = { "攻击力", "最大体力", "治愈力" };
        for (int i = 0; i < labels.Length; i++)
        {
            int y = 523 + i * 49;
            Label(body, labels[i], 55, y, 126, 46, 23, TextAnchor.MiddleLeft, DetailBlue);
            current[i] = Label(body, "", 185, y, 144, 46, 25);
            Label(body, "→", 331, y, 55, 46, 24, color: Color.gray);
            next[i] = Label(body, "", 387, y, 166, 46, 25);
            FitLine(current[i], 16);
            FitLine(next[i], 16);
        }

        skills = new WeaponSkillView(body, shade);
        Art(body, "材料清单", 596, 346, 672, 41);
        Label(body, "材料清单", 596, 344, 672, 42, 26, color: Color.white);
        for (int i = 0; i < 4; i++)
        {
            int slot = i, x = 604 + 166 * i;
            empty[i] = Art(body, "神名碎片空框", x, 394, 157, 169);
            var frame = Art(body, "神名碎片展示框", x, 394, 159, 169);
            materials[i] = Click(frame, () => window.Shop(slot));
            Art(frame.transform, "神名碎片图案框", 21, 12, 116, 94);
            icons[i] = Picture(Box(frame.transform, "材料", 28, 13, 103, 92));
            Art(frame.transform, "神名碎片数量框", 9, 115, 141, 42);
            counts[i] = Label(frame.transform, "", 14, 114, 129, 43, 25, color: Color.white);
            FitLine(counts[i], 14);
        }
        Art(body, "信用点框", 604, 588, 360, 68);
        var credits = Picture(Box(body, "信用点", 623, 600, 48, 44));
        BAUIImageCache.SetImmediateImage(credits, WarehouseItemDef.Credits.iconPath);
        fee = Label(body, "", 682, 589, 258, 64, 34, TextAnchor.MiddleLeft);
        FitBalance(fee, 35);
        var action = Paint(Box(body, "解放", 979, 575, 284, 93), Color.white);
        confirm = Click(action, window.Confirm);
        confirm.transition = Selectable.Transition.None;
        caption = Label(action.transform, "", 16, 9, 250, 73, 33, color: Navy);
        hint = Label(body, "", 970, 562, 300, 31, 21, color: new Color32(210, 52, 54, 255));
        FitLine(hint, 15);
    }

    //每排星星保持固定间距，名称旁的已获星从右侧起排。
    private static Image[] StarRow(Transform body, int x, int y, int size)
    {
        var row = new Image[5];
        for (int i = 0; i < row.Length; i++) row[i] = Picture(Box(body, "星级", x + i * size, y, size, size));
        return row;
    }

    //预览行保留空星，右下角只显示当前星级。
    private static void ShowStars(Image[] row, int count, bool right = false)
    {
        for (int i = 0; i < row.Length; i++)
        {
            bool visible = !right || i >= row.Length - count;
            row[i].gameObject.SetActive(visible);
            if (visible) BAUIImageCache.SetImmediateImage(row[i], right || i < count ? BlueStar : Folder + "星星（空）");
        }
    }

    //两列仅显示专武本身提供的点数，满星时保留当前加成。
    internal void Bind(WeaponGrowthPlan plan)
    {
        var def = plan.Definition;
        var ui = def.BaStudentUI.WapenUI;
        BAUIImageCache.SetImmediateImage(Weapon, ui.WapenUIImagePath);
        name.text = ui.weaponName ?? GrowthStats.StudentWeapon(def.kindDef)?.label ?? def.label + "的固有武器";
        type.text = ui.WapenTypeText;
        rank.text = "专武 " + plan.Rank + " 星";
        int target = plan.Maxed ? plan.Rank : plan.Rank + 1;
        ShowStars(ownedStars, plan.Rank, true);
        ShowStars(currentStars, plan.Rank);
        ShowStars(nextStars, target);
        var growth = WeaponGrowthDef.Current;
        var before = growth.BonusAt(def, plan.Rank);
        var after = plan.Maxed ? before : growth.BonusAt(def, target);
        ShowBonus(0, before.Attack, after.Attack);
        ShowBonus(1, before.Health, after.Health);
        ShowBonus(2, before.Heal, after.Heal);
        skills.Bind(plan);
        RefreshCosts(plan);
    }

    //有加成时标出正号，只将下一星增加的数值标绿。
    private void ShowBonus(int row, float before, float after)
    {
        const string format = "+#,0.##;-#,0.##;0";
        current[row].text = before.ToString(format);
        next[row].text = after.ToString(format);
        next[row].color = after > before ? Increase : Ink;
    }

    //余额变化只更新材料数量、总价和确认权限。
    internal void RefreshCosts(WeaponGrowthPlan plan)
    {
        var stock = WarehouseStock.Current;
        for (int i = 0; i < materials.Length; i++)
        {
            bool filled = i < plan.Materials.Count;
            materials[i].gameObject.SetActive(filled);
            empty[i].gameObject.SetActive(!filled);
            if (!filled) continue;
            var pair = plan.Materials.ElementAt(i);
            BAUIImageCache.SetImmediateImage(icons[i], pair.Key.iconPath);
            int have = stock.Count(pair.Key);
            counts[i].text = $"{have}/{pair.Value}";
            counts[i].color = have < pair.Value ? Missing : Color.yellow;
        }
        fee.text = plan.Maxed ? "—" : plan.Credits.ToString("N0");
        fee.color = stock.CreditBalance < plan.Credits ? Missing : Color.white;
        hint.text = plan.BlockReason();
        confirm.interactable = hint.text.Length == 0;
        caption.text = plan.Maxed ? "已解放" : "极限解放";
        caption.color = confirm.interactable ? Navy : Color.gray;
        BAUIImageCache.SetImmediateImage(confirm.image, Folder + (confirm.interactable ? "确认键" : "确认键（不可用）"));
    }

    //交易或商品定位失败时，将提示留在操作区域。
    internal void Notify(string reason) => hint.text = reason;
}
