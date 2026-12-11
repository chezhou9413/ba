using System;
using BANWlLib.mainUI.pojo;
using BANWlLib.StudentEquipment;
using BANWlLib.StudentGrowth;
using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.mainUI.StudentManual.MonoComp;

//学生详情页签共用手册的按钮、文字和选中状态。
public class StudentInfoType : MonoBehaviour
{
    private enum Tab { Info, Level, StarUp, Equipment, Bio }

    private static readonly Tab[] AllTabs = Enum.GetValues<Tab>();
    private static readonly Tab[] UnlockedTabs = { Tab.Info, Tab.Level, Tab.StarUp, Tab.Equipment };
    private static readonly Tab[] LockedTabs = { Tab.Info, Tab.Bio };
    private readonly Button[] buttons = new Button[AllTabs.Length];
    private readonly Text[] labels = new Text[AllTabs.Length];
    private GameObject studentInfo;
    private GameObject studentBio;
    private Tab selectedTab = Tab.Info;
    private EquipmentPanel equipment;
    private StudentLevelPanel level;
    private StudentStarUpPanel starUp;
    private StudentData student;

    //绑定详情内容和预制体上的页签按钮。
    internal void Initialize(GameObject info, GameObject bio)
    {
        studentInfo = info;
        studentBio = bio;
        foreach (Tab tab in AllTabs)
        {
            var button = transform.Find(tab.ToString()).GetComponent<Button>();
            buttons[(int)tab] = button;
            labels[(int)tab] = button.transform.Find("Caption").GetComponent<Text>();
            button.onClick.AddListener(() => Select(tab));
        }
        BindStudent(null);
    }

    //按招募状态均分页签栏，当前页签不可用时返回基本情报。
    public void BindStudent(StudentData data)
    {
        student = data;
        Tab[] visibleTabs = data == null ? LockedTabs : UnlockedTabs;
        foreach (Tab tab in AllTabs)
        {
            var button = buttons[(int)tab];
            int slot = Array.IndexOf(visibleTabs, tab);
            button.gameObject.SetActive(slot >= 0);
            if (slot < 0) continue;

            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2((float)slot / visibleTabs.Length, 0);
            rect.anchorMax = new Vector2((float)(slot + 1) / visibleTabs.Length, 1);
        }
        Select(buttons[(int)selectedTab].gameObject.activeSelf ? selectedTab : Tab.Info);
        equipment?.Bind(data);
        level?.Bind(data);
        starUp?.Bind(data);
    }

    //仓库与手册共用同一张使用页，只预选来源道具，等待玩家确认。
    internal void OpenForItem(WarehouseItemDef item, WarehouseItemDef upgrade)
    {
        switch (item.category)
        {
            case WarehouseCategory.Eleph:
                Select(Tab.StarUp);
                break;
            case WarehouseCategory.Report:
                Select(Tab.Level);
                level.PreviewReport(item);
                break;
            case WarehouseCategory.Design:
                Select(Tab.Equipment);
                equipment.OpenForBlueprint(upgrade);
                break;
        }
    }

    //按需打开成长和装备面板，保留页签的点击层级。
    private void Select(Tab tab)
    {
        if (!buttons[(int)tab].gameObject.activeSelf) return;
        selectedTab = tab;
        studentInfo.SetActive(tab == Tab.Info);
        studentBio.SetActive(tab == Tab.Bio);
        if (tab == Tab.Level && level == null)
            level = StudentLevelPanel.Create((RectTransform)transform.parent, transform.GetSiblingIndex(), student,
                transform.GetComponentInParent<StudentDetailsController>(true).RefreshLevel);
        if (level != null) level.gameObject.SetActive(tab == Tab.Level);
        if (tab == Tab.Equipment && equipment == null)
            equipment = EquipmentPanel.Create((RectTransform)transform.parent, transform.GetSiblingIndex(), student);
        if (equipment != null) equipment.gameObject.SetActive(tab == Tab.Equipment);
        if (tab == Tab.StarUp && starUp == null)
            starUp = StudentStarUpPanel.Create((RectTransform)transform.parent, transform.GetSiblingIndex(), student,
                transform.GetComponentInParent<StudentDetailsController>(true));
        if (starUp != null) starUp.gameObject.SetActive(tab == Tab.StarUp);
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].image.color = i == (int)tab ? Color.white : new Color(1, 1, 1, 0);
            labels[i].color = i == (int)tab ? Color.black : Color.white;
        }
    }
}
