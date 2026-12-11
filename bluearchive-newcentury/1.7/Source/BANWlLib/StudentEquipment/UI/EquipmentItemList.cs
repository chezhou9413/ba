using System;
using System.Collections.Generic;
using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentEquipment;

//装备和材料列表复用已有行，点击时读取该行现在显示的物品。
internal sealed class EquipmentItemList
{
    private readonly RectTransform content, template;
    private readonly string buttonPath;
    private readonly Action<WarehouseItemDef> click;
    private readonly List<Row> rows = new();

    //每行保留自己的按钮和当前物品，数量或排序变化时沿用同一个节点。
    private sealed class Row
    {
        internal RectTransform rect;
        internal Button button;
        internal WarehouseItemDef item;
    }

    //空按钮路径表示整张材料卡可以点击。
    internal EquipmentItemList(RectTransform content, RectTransform template, string buttonPath, Action<WarehouseItemDef> click)
    {
        this.content = content;
        this.template = template;
        this.buttonPath = buttonPath;
        this.click = click;
    }

    //只在行数超过现有容量时实例化，并且只给新行绑定一次点击事件。
    internal RectTransform Bind(int index, WarehouseItemDef item, bool interactable = true)
    {
        if (index == rows.Count)
        {
            var rect = RimUnity.Object.Instantiate(template, content, false);
            var button = (buttonPath == null ? rect : rect.Find(buttonPath)).GetComponent<Button>();
            var added = new Row { rect = rect, button = button };
            button.onClick.AddListener(() => click(added.item));
            rows.Add(added);
        }
        var row = rows[index];
        row.item = item;
        row.button.interactable = interactable;
        return row.rect;
    }

    //内容绑定完毕再显示新行，收起多余的行并更新滚动范围。
    internal void Finish(int count)
    {
        for (int i = 0; i < rows.Count; i++) rows[i].rect.gameObject.SetActive(i < count);
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }
}
