using BANWlLib.mainUI.Images;
using UnityEngine;
using Verse;

namespace BANWlLib.Warehouse;

//一行实收奖励，使用仓库原图和对应的货币或品质色。
internal sealed class KillRewardLine
{
    private readonly WarehouseItemDef item;
    private readonly Color accent;
    private readonly string finalText;
    private Texture2D icon;

    //青辉石使用晶蓝色，信用点和其余道具沿用各自的物品框色。
    internal KillRewardLine(WarehouseItemDef item, int total)
    {
        this.item = item;
        finalText = $"+{total:N0}";
        accent = item == WarehouseItemDef.Stones ? new Color(.38f, .94f, 1f) : item.frame switch
        {
            WarehouseFrame.Gold => new Color(1f, .84f, .33f),
            WarehouseFrame.Purple => new Color(.86f, .7f, 1f),
            _ => new Color(.52f, .8f, 1f)
        };
    }

    //按图标和完整的实收数量测量一行，保留图文间距。
    internal float MeasureWidth(float height)
    {
        icon = ContentFinder<Texture2D>.Get(BAUIImagePath.NativePath(BAUIImagePath.Key(item.iconPath)));
        return height + 7f + Mathf.Ceil(Text.CalcSize(finalText).x);
    }

    //透明飘字只绘制图标和数量，给数字留一像素阴影以便在浅色地形上辨认。
    internal void Draw(Rect row, float opacity)
    {
        GUI.color = Color.white;
        var iconRect = new Rect(row.x, row.y, row.height, row.height);
        if (icon != null) Widgets.DrawTextureFitted(iconRect, icon, 1f, opacity);
        var label = new Rect(iconRect.xMax + 5f, row.y, row.width - row.height - 5f, row.height);
        GUI.color = new Color(0f, 0f, 0f, .8f * opacity);
        Widgets.Label(new Rect(label.x + 1f, label.y + 1f, label.width, label.height), finalText);
        GUI.color = new Color(accent.r, accent.g, accent.b, opacity);
        Widgets.Label(label, finalText);
    }
}
