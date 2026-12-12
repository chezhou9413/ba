using System;
using System.Linq;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.pojo;
using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;
using Verse;
using static BANWlLib.StudentEquipment.EquipmentView;

namespace BANWlLib.StudentEquipment;

//学生详情右栏按所选槽位展示持有的成品。
internal sealed class EquipmentPanel : MonoBehaviour
{
    private StudentData student;
    private EquipmentSlot slot;
    private EquipmentItemList candidateList;
    private ScrollRect scroll;
    private Button grow;
    private readonly Button[] slots = new Button[4];
    private readonly GameObject[] emptySlots = new GameObject[4];
    private Transform selectionFrame;
    private EquipmentGrowthWindow window;
    private bool dirty;

    //将预制体放在原来的页签下方，让页签一直可点击。
    internal static EquipmentPanel Create(RectTransform parent, int index, StudentData student)
    {
        var rect = EquipmentView.Create("StudentEquipmentPanel", parent);
        rect.SetSiblingIndex(index);
        var page = rect.gameObject.AddComponent<EquipmentPanel>();
        page.student = student;
        page.scroll = rect.Find("Candidates").GetComponent<ScrollRect>();
        var candidateTemplate = (RectTransform)rect.Find("CandidateTemplate");
        page.candidateList = new EquipmentItemList(page.scroll.content, candidateTemplate, "Equip", page.ToggleEquipment);
        var tierBadge = candidateTemplate.Find("Frame/TierBadge").gameObject;
        var emptyTemplate = rect.Find("EmptySlotTemplate").gameObject;
        for (int i = 0; i < page.slots.Length; i++)
        {
            int n = i;
            var button = page.slots[i] = Button(rect, "Slot" + i, () => page.Select((EquipmentSlot)n));
            //保留模板节点名，让槽位和候选卡可以按同一路径找到角标。
            RimUnity.Object.Instantiate(tierBadge, button.transform, false).name = tierBadge.name;
            var empty = RimUnity.Object.Instantiate(emptyTemplate, button.transform, false);
            empty.GetComponent<Image>().sprite = button.image.sprite;
            page.emptySlots[i] = empty;
        }
        page.selectionFrame = rect.Find("Slot0/SelectionFrame");
        page.selectionFrame.SetAsLastSibling();
        page.grow = Button(rect, "Growth", () => page.OpenGrowth());
        return page;
    }

    //切换名册中的学生时从第一格开始。
    internal void Bind(StudentData data)
    {
        if (student == data)
        {
            if (gameObject.activeInHierarchy) Refresh();
            return;
        }
        student = data;
        slot = EquipmentSlot.A;
        if (gameObject.activeInHierarchy) Select(slot);
    }

    //每次回到页面重新清点仓库和基地成品。
    private void OnEnable()
    {
        WarehouseStock.Current.Changed += MarkDirty;
        if (student?.StudentPawn != null) StudentLoadout.Bind(student);
        Select(slot);
    }

    //退出页面后释放库存订阅。
    private void OnDisable() => WarehouseStock.Current.Changed -= MarkDirty;

    //多笔库存变动合并为一次列表刷新。
    private void MarkDirty() => dirty = true;

    //避免在正在处理点击的列表元素上重入布局。
    private void LateUpdate()
    {
        if (!dirty) return;
        if (student?.StudentPawn != null) StudentLoadout.Bind(student);
        Refresh();
    }

    //将同一个选中框移到当前槽位上层，并把候选列表滚回顶部。
    private void Select(EquipmentSlot selected)
    {
        slot = selected;
        selectionFrame.SetParent(slots[(int)slot].transform, false);
        scroll.StopMovement();
        Refresh();
        scroll.verticalNormalizedPosition = 1f;
    }

    //只列出本学生可穿戴且有来源的装备。
    private void Refresh()
    {
        dirty = false;
        bool owned = StudentLoadout.Owned(student);
        for (int i = 0; i < slots.Length; i++)
        {
            var face = slots[i].transform;
            var item = StudentLoadout.Worn(student, (EquipmentSlot)i);
            BindEquipmentIcon(face, item);
            emptySlots[i].SetActive(item == null);
            slots[i].interactable = owned;
        }
        var worn = StudentLoadout.Worn(student, slot);
        grow.interactable = owned;
        Text(transform, "Heading").text = StudentLoadout.SlotNames[(int)slot] + "   可穿戴装备";
        int rows = 0;
        if (owned)
        {
            if (worn != null)
            {
                BindRow(rows++, worn, StudentLoadout.Available(worn), worn);
            }
            var candidates = DefDatabase<WarehouseItemDef>.AllDefsListForReading
                .Where(i => i != worn && i.series?.slot == slot && i.series.Fits(student.DefName))
                .OrderByDescending(i => i.tier).ThenBy(i => i.label, StringComparer.CurrentCulture);
            foreach (var item in candidates)
            {
                long count = StudentLoadout.Available(item);
                if (count == 0) continue;
                BindRow(rows++, item, count, worn);
            }
        }
        candidateList.Finish(rows);
        var empty = Text(scroll.viewport, "EmptyMessage");
        empty.gameObject.SetActive(rows == 0);
        if (rows == 0)
            empty.text = !owned ? "招募这名学生后可穿戴装备" : slot == EquipmentSlot.Favorite ?
                "暂无这名学生可穿戴的爱用品" : "未持有此槽位的装备";
    }

    //候选装备和已穿戴装备共用阶级角标，空槽收起整个角标。
    private static void BindEquipmentIcon(Transform frame, WarehouseItemDef item)
    {
        Icon(frame, item);
        var badge = frame.Find("TierBadge");
        badge.gameObject.SetActive(item != null);
        if (item != null) Text(badge, "Label").text = $"T{item.tier}";
    }

    //卡片按两项一行展示原版属性值，数量包含当前学生穿戴的这一件。
    private void BindRow(int index, WarehouseItemDef item, long available, WarehouseItemDef worn)
    {
        bool wearing = item == worn;
        long copies = available + (wearing ? 1 : 0);
        var row = candidateList.Bind(index, item);
        BindEquipmentIcon(row.Find("Frame"), item);
        row.Find("Frame/EquippedMark").gameObject.SetActive(wearing);
        Text(row, "Name").text = item.label;
        Text(row, "Category").text = copies > 1 ? $"{item.series.label} ×{copies}" : item.series.label;
        var stats = item.Apparel.equippedStatOffsets.Select(m => $"{m.stat.LabelCap} {m.ValueToStringAsOffset}");
        Text(row, "Stats").text = string.Join("\n", stats.Chunk(2).Select(pair => string.Join("　", pair)));
        Text(row, "Equip/Caption").text = wearing ? "脱下" : worn == null ? "装备" : "替换";
    }

    //已穿戴行直接脱下，其余行从仓库或基地取用成品。
    private void ToggleEquipment(WarehouseItemDef item)
    {
        BAUiClick.Play();
        if (StudentLoadout.Worn(student, item.series.slot) == item)
            StudentLoadout.Unequip(student, item.series.slot);
        else
            StudentLoadout.Equip(student, item);
        Refresh();
    }

    //穿戴对应系列时直接预览用到图纸的阶数，否则停在对应穿戴槽。
    internal void OpenForBlueprint(WarehouseItemDef upgrade)
    {
        Select(upgrade.series.slot);
        var worn = StudentLoadout.Worn(student, slot);
        if (worn?.series == upgrade.series && worn.tier < upgrade.tier) OpenGrowth(upgrade.tier);
    }

    //成长窗口独立覆盖主画布，仍由原有返回键关闭。
    private void OpenGrowth(int targetTier = 0)
    {
        if (!StudentLoadout.Owned(student)) return;
        window ??= EquipmentGrowthWindow.Create(gameObject);
        window.Open(student, slot, targetTier);
    }
}
