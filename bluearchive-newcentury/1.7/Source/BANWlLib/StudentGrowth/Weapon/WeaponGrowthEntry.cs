using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.Images;
using BANWlLib.mainUI.StudentManual.MonoComp;
using BANWlLib.Tool;
using newpro;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.StudentGrowth;

//基本情报沿用原有专武卡片，右下角只显示已经解锁的蓝星。
internal sealed class WeaponGrowthEntry
{
    private readonly Transform card;
    private readonly StudentDetailsController details;
    private readonly Button open;
    private readonly Text caption;
    private Sprite unlockedBackground;
    private readonly Text locked;
    private readonly Image[] stars = new Image[5];
    private WeaponGrowthWindow window;

    //按钮事件只绑定一次，点击时读取手册当前选择。
    internal WeaponGrowthEntry(Transform card, StudentDetailsController details)
    {
        this.card = card;
        this.details = details;
        open = BAUiClick.Bind(card.Find("UpgradeButtom").GetComponent<Button>(), Open);
        caption = Label(open.transform, "武器\n升级", 0, 0, 142, 114, 31, TextAnchor.MiddleCenter, Navy, FontStyle.BoldAndItalic);
        var art = (RectTransform)card.Find("wapenImage");
        art.sizeDelta = new Vector2(452, 100);
        art.anchoredPosition = new Vector2(0, 11);
        art.GetComponent<Image>().preserveAspect = true;
        locked = Label(card, "学生五星解锁", 305, 95, 194, 32, 22, TextAnchor.MiddleRight, DetailBlue);
        for (int i = 0; i < stars.Length; i++)
            stars[i] = WeaponGrowthView.Art(card, "星星", 461 - i * 35, 91, 37, 38);
    }

    //沿用学生定义中的立绘路径与类型名称。
    internal void Bind()
    {
        var ui = details.BaStudentUI.WapenUI;
        card.gameObject.SetActive(ui.WapenTypeText != null);
        if (!card.gameObject.activeSelf) return;
        BAUIImageCache.SetImage(card.Find("wapenImage").GetComponent<Image>(), ui.WapenUIImagePath);
        card.Find("TypeBack/Text").GetComponent<Text>().text = ui.WapenTypeText;
        Refresh();
    }

    //学生升到五星或专武解放后立即更新入口。
    internal void Refresh()
    {
        var student = details.studentData;
        int rank = student != null && StudentIdentityUtility.TryGetStudentDef(student.DefName, out var def)
            ? WeaponGrowthPlan.RankOf(student, def) : 0;
        open.interactable = rank > 0;
        //原灰图自带文字，解锁时换用装备成长的蓝色底图和独立标题。
        if (open.interactable)
            unlockedBackground ??= UiMapData.bundle.LoadAsset<GameObject>("StudentEquipmentPanel")
                .transform.Find("Growth").GetComponent<Image>().sprite;
        open.image.overrideSprite = open.interactable ? unlockedBackground : null;
        caption.gameObject.SetActive(open.interactable);
        locked.gameObject.SetActive(!open.interactable);
        for (int i = 0; i < stars.Length; i++) stars[i].gameObject.SetActive(i < rank);
    }

    //实际点击时复查名册和当前星级。
    private void Open()
    {
        var student = details.studentData;
        if (!StudentEquipment.StudentLoadout.Owned(student) || !StudentIdentityUtility.TryGetStudentDef(student.DefName, out var def)) return;
        StudentRosterUtility.SyncStudentRuntimeState(StudentRosterUtility.GetTracker(), student);
        if (WeaponGrowthPlan.RankOf(student, def) == 0) { Refresh(); return; }
        window ??= WeaponGrowthWindow.Create(this);
        window.Open(student, def);
    }
}
