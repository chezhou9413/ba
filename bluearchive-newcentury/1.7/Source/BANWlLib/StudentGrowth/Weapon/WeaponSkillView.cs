using System.Linq;
using BANWlLib.mainUI.Images;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.StudentGrowth.WeaponGrowthView;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.StudentGrowth;

//专二起每星解锁一个技能，已配置的锁定技能也可以点开预览。
internal sealed class WeaponSkillView
{
    private readonly Button[] cards = new Button[4];
    private readonly Image[] icons = new Image[4];
    private readonly Text[] titles = new Text[4];
    private readonly GameObject[] badges = new GameObject[4];
    private readonly WeaponSkill[] skills = new WeaponSkill[4];
    private readonly RectTransform popup;
    private readonly Image art;
    private readonly Text title, state, description;
    private int rank;

    //技能卡和详情层只创建一次，点击遮罩或返回键关闭详情。
    internal WeaponSkillView(Transform body, RectTransform shade)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int slot = i;
            var frame = Paint(Box(body, "强化技能", 604 + 166 * i, 183, 162, 154), Color.white);
            cards[i] = Click(frame, () => Show(slot));
            titles[i] = Label(frame.transform, "", 28, 3, 120, 37, 20, color: DetailBlue);
            FitLine(titles[i], 14);
            icons[i] = Picture(Box(frame.transform, "技能图标", 0, 0, 80, 80));
            var badge = Box(frame.transform, "解锁星级", 78, 92, 66, 46);
            badges[i] = badge.gameObject;
            Art(badge, "星星", 0, 6, 34, 34);
            Label(badge, (i + 2).ToString(), 33, 0, 29, 44, 27, color: new Color32(101, 230, 255, 255));
        }
        popup = Box(shade, "专武技能详情", 0, 0, 0, 0);
        Fill(popup);
        popup.gameObject.SetActive(false);
        Click(Paint(popup, new Color(0, 0, 0, .62f)), GoBack);
        var panel = Box(popup, "技能说明", 0, 0, 724, 288);
        Center(panel);
        Paint(panel, new Color32(18, 185, 226, 255));
        Paint(Box(panel, "内容", 4, 4, 716, 280), Color.white);
        art = Picture(Box(panel, "技能图标", 24, 21, 85, 85));
        title = Label(panel, "", 132, 17, 565, 46, 34, TextAnchor.MiddleLeft, Navy);
        FitLine(title, 20);
        state = Label(panel, "", 134, 65, 562, 39, 24, TextAnchor.MiddleLeft, DetailBlue);
        FitLine(state, 16);
        Paint(Box(panel, "分隔线", 24, 116, 676, 2), Paper);
        description = Label(panel, "", 26, 129, 672, 138, 25, TextAnchor.UpperLeft, DetailBlue, FontStyle.Normal);
        description.resizeTextForBestFit = true;
        description.resizeTextMinSize = 16;
        description.resizeTextMaxSize = 25;
    }

    //已解锁图标居中，锁定图标缩到锁下方并标明所需蓝星数。
    internal void Bind(WeaponGrowthPlan plan)
    {
        rank = plan.Rank;
        for (int i = 0; i < cards.Length; i++)
        {
            int star = i + 2;
            bool unlocked = rank >= star;
            var skill = skills[i] = star <= WeaponGrowthDef.Current.Maximum
                ? WeaponGrowthDef.Current.Skill(plan.Definition, star) : null;
            var card = cards[i];
            card.interactable = skill != null;
            BAUIImageCache.SetImmediateImage(card.image, "1.7/UIAssets/WeaponGrowth/" +
                (unlocked ? "强化技能图标" : "强化技能图标（锁定）"));
            titles[i].text = skill?.AbilityTypeText ?? "敬请期待";
            titles[i].color = unlocked ? DetailBlue : Color.white;
            badges[i].SetActive(!unlocked);
            var icon = icons[i];
            icon.gameObject.SetActive(skill != null);
            if (skill == null) continue;
            icon.rectTransform.sizeDelta = Vector2.one * (unlocked ? 80 : 48);
            icon.rectTransform.anchoredPosition = (unlocked ? new Vector2(75, -93) : new Vector2(47, -112)) +
                new Vector2(skill.offSetX, skill.offSetY);
            BAUIImageCache.SetImmediateImage(icon, skill.AbilityImagePath);
        }
    }

    //直接按生效属性生成数值说明，保持说明和实际加成一致。
    private void Show(int slot)
    {
        var skill = skills[slot];
        title.text = skill.AbilityTitle;
        state.text = skill.AbilityTypeText + "    ·    " + (rank >= skill.star ? "已解锁" : $"专武 {skill.star} 星解锁");
        string values = string.Join("    ", skill.statOffsets.Select(m => m.stat.label + " " + m.ValueToStringAsOffset));
        description.text = string.IsNullOrEmpty(skill.AbilityIntroduction) ? values : skill.AbilityIntroduction + "\n" + values;
        BAUIImageCache.SetImmediateImage(art, skill.AbilityImagePath);
        OpenLayer(popup.gameObject);
        popup.GetComponent<Button>().Select();
    }
}
