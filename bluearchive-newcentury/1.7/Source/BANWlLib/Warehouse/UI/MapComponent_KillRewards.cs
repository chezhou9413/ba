using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace BANWlLib.Warehouse;

//每张地图只暂存本次战斗的飘字，库存由仓库独立存档。
public sealed class MapComponent_KillRewards : MapComponent
{
    private const float Duration = 1.1f;
    private const float Lift = 40f;
    private readonly List<Popup> active = new();
    private readonly List<Rect> occupied = new();

    //同一次击杀的所有条目共用锚点和退场时刻。
    private sealed class Popup
    {
        internal IntVec3 cell;
        internal float start, width;
        internal readonly List<KillRewardLine> lines = new();
    }

    //由游戏随地图创建。
    public MapComponent_KillRewards(Map map) : base(map) { }

    //仅记录已入库的奖励，图标和文字尺寸在重绘时读取。
    internal void Show(IntVec3 cell, Dictionary<WarehouseItemDef, int> rewards)
    {
        if (cell.Fogged(map)) return;
        var popup = new Popup { cell = cell, start = Time.unscaledTime };
        foreach (var pair in rewards)
            popup.lines.Add(new KillRewardLine(pair.Key, pair.Value));
        active.Add(popup);
    }

    //使用实际时间清理，切换地图或暂停时也不会留下过期提示。
    public override void MapComponentUpdate()
    {
        if (active.Count == 0) return;
        float now = Time.unscaledTime;
        for (int i = active.Count - 1; i >= 0; i--)
            if (now - active[i].start >= Duration) active.RemoveAt(i);
    }

    //同一次击杀的所有实收数量同时出现，向上飘动并在末段淡出。
    public override void MapComponentOnGUI()
    {
        if (active.Count == 0 || Event.current.type != EventType.Repaint) return;
        using var text = new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, false, Color.white);
        float now = Time.unscaledTime;
        float height = Mathf.Max(26f, Text.LineHeightOf(GameFont.Small) + 4f);
        occupied.Clear();
        foreach (var popup in active)
        {
            Vector2 anchor = popup.cell.ToUIPosition();
            if (anchor.x < 0f || anchor.x > UI.screenWidth || anchor.y < 0f || anchor.y > UI.screenHeight) continue;
            float progress = (now - popup.start) / Duration;
            if (progress >= 1f) continue;
            if (popup.width == 0f)
                foreach (var line in popup.lines)
                    popup.width = Mathf.Max(popup.width, line.MeasureWidth(height));

            float totalHeight = (height + 3f) * popup.lines.Count - 3f;
            float lift = Lift * progress * (2f - progress);
            float opacity = Mathf.Clamp01((1f - progress) / .35f);
            float x = Mathf.Clamp(anchor.x - popup.width / 2f, 8f, UI.screenWidth - popup.width - 8f);
            float y = Mathf.Max(8f, anchor.y - totalHeight - 24f - lift);
            var area = Place(new Rect(x, y, popup.width, totalHeight));
            occupied.Add(area);
            for (int i = 0; i < popup.lines.Count; i++)
            {
                var row = new Rect(Mathf.Round(area.x), Mathf.Round(area.y + i * (height + 3f)), area.width, height);
                popup.lines[i].Draw(row, opacity);
            }
        }
    }

    //密集击杀时优先向上错开，靠近屏幕顶端时改向下排列。
    private Rect Place(Rect rect)
    {
        Rect above = rect, below = rect;
        foreach (var used in occupied)
        {
            if (above.Overlaps(used)) above.y = used.yMin - rect.height - 5f;
            if (below.Overlaps(used)) below.y = used.yMax + 5f;
        }
        if (above.y >= 5f) return above;
        return below.yMax <= UI.screenHeight - 5f ? below : rect;
    }
}
