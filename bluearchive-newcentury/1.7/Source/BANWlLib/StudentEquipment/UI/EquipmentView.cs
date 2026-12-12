using System;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.Images;
using BANWlLib.Warehouse;
using newpro;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentEquipment;

//预制体负责布局，美术、字体与交互使用手册的公共资源。
internal static class EquipmentView
{
    //载入作者可编辑的预制体，并把文字切换为游戏当前界面字体。
    internal static RectTransform Create(string name, Transform parent, Font font = null)
    {
        var prefab = UiMapData.bundle.LoadAsset<GameObject>(name);
        var go = RimUnity.Object.Instantiate(prefab, parent, false);
        go.SetActive(false);
        foreach (var label in go.GetComponentsInChildren<Text>(true)) label.font = font ?? UiMapData.qinghuishitext1.font;
        return (RectTransform)go.transform;
    }

    //取得预制体中具名的文字。
    internal static Text Text(Transform parent, string path) => parent.Find(path).GetComponent<Text>();

    //按钮沿用预制体的点击范围，页签和各个面板共用点击音效。
    internal static Button Button(Transform parent, string path, Action action, Func<bool> canClick = null) =>
        BAUiClick.Bind(parent.Find(path).GetComponent<Button>(), action, canClick);

    //先绑定图标再显示，避免空精灵在第一帧被绘制成白块。
    internal static void Icon(Transform frame, WarehouseItemDef item)
    {
        var image = frame.Find("Icon").GetComponent<Image>();
        BAUIImageCache.SetImmediateImage(image, item?.iconPath);
        image.color = Color.white;
        image.gameObject.SetActive(item != null);
    }
}
