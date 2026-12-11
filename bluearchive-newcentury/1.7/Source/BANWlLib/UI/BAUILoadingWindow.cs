using UnityEngine;
using Verse;

namespace BANWlLib.mainUI.Initialization;

//什亭之匣的开局加载窗口，在两次绘制之间执行一项主线程初始化。
internal sealed class BAUILoadingWindow : Window
{
    private const float ProgressPerSecond = 1.5f;
    private static readonly Color Paper = new Color32(237, 247, 251, 255);
    private static readonly Color Ink = new Color32(46, 77, 115, 255);
    private static readonly Color Cyan = new Color32(0, 188, 216, 255);
    private static readonly Color Rule = new Color32(207, 228, 237, 255);
    private static readonly Color Yellow = new Color32(255, 216, 76, 255);
    private readonly Texture2D emblem = ContentFinder<Texture2D>.Get("Player/Schale/Schale");
    private readonly BAUIInitialization initialization = new();
    private float displayedProgress;
    private bool progressDrawn;

    protected override float Margin => 0f;
    public override Vector2 InitialSize => new(
        Mathf.Min(560f, Verse.UI.screenWidth * .85f),
        Mathf.Min(300f, Verse.UI.screenHeight * .8f));

    //加载时暂停模拟并拦截地图输入，窗口外仍可看到地图。
    internal BAUILoadingWindow()
    {
        layer = WindowLayer.Super;
        forcePause = true;
        preventSave = true;
        absorbInputAroundWindow = true;
        ignoreScreenFader = true;
        closeOnAccept = closeOnCancel = false;
        doWindowBackground = false;
        soundAppear = soundClose = null;
    }

    //每次重绘后继续加载，进度条追上实际完成量并显示满格后关闭。
    public override void WindowUpdate()
    {
        if (!progressDrawn) return;
        progressDrawn = false;
        if (displayedProgress >= 1f || (!initialization.IsComplete && !initialization.RunNext()))
        {
            Close(false);
            return;
        }

        //按真实帧时推进，限制耗时步骤结束后单帧填充的距离。
        float frameSeconds = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        displayedProgress = Mathf.MoveTowards(displayedProgress, initialization.Progress, ProgressPerSecond * frameSeconds);
    }

    //关闭时由本次初始化决定开放入口或清理半成品。
    public override void PostClose() => initialization.Dispose();

    //底部为阶段名称、百分比和进度条预留空间，剩余区域显示夏莱徽标。
    public override void DoWindowContents(Rect inRect)
    {
        if (Event.current.type != EventType.Repaint) return;
        using var text = new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, true, Ink);
        string status = initialization.IsComplete && displayedProgress < 1f ? "正在完成加载" : initialization.Status;
        float width = inRect.width * .86f;
        float left = inRect.center.x - width * .5f;
        float numberWidth = Mathf.Ceil(Text.CalcSize("100%").x) + 8f;
        float statusWidth = width - numberWidth - 12f;
        float rowHeight = Mathf.Max(Text.LineHeight, Text.CalcHeight(status, statusWidth)) + 4f;
        float padding = Mathf.Clamp(inRect.height * .04f, 12f, 30f);
        const float trackHeight = 8f;
        float trackY = inRect.yMax - padding - trackHeight;
        float rowY = trackY - 8f - rowHeight;
        float dividerY = rowY - padding;

        Widgets.DrawBoxSolid(inRect, Color.white);
        DrawEmblem(new Rect(inRect.x, inRect.y, inRect.width, dividerY - inRect.y));
        Widgets.DrawLineHorizontal(inRect.x, dividerY, inRect.width, Rule);
        Widgets.Label(new Rect(left, rowY, statusWidth, rowHeight), status);
        using (new TextBlock(TextAnchor.MiddleRight))
            Widgets.Label(new Rect(left + width - numberWidth, rowY, numberWidth, rowHeight), $"{Mathf.FloorToInt(displayedProgress * 100f)}%");

        Widgets.DrawBoxSolid(new Rect(left, trackY, width, trackHeight), Rule);
        if (displayedProgress > 0f)
            Widgets.DrawBoxSolid(new Rect(left, trackY, width * displayedProgress, trackHeight), Cyan);
        progressDrawn = true;
    }

    //蓝白斜线和黄色短线沿用 BA 界面的配色，徽标直接取自模组的原版贴图库。
    private void DrawEmblem(Rect area)
    {
        Widgets.DrawBoxSolid(area, Paper);
        float edge = Mathf.Min(area.width * .34f, area.height * .8f);
        Widgets.DrawLine(new Vector2(area.x, area.yMax - edge), new Vector2(area.x + edge, area.yMax), Rule, 1f);
        Widgets.DrawLine(new Vector2(area.x, area.yMax - edge * .82f), new Vector2(area.x + edge * .82f, area.yMax), Rule, 3f);
        Widgets.DrawLine(new Vector2(area.xMax - edge, area.y), new Vector2(area.xMax, area.y + edge), Rule, 1f);
        Widgets.DrawLine(new Vector2(area.xMax - edge * .70f, area.y), new Vector2(area.xMax, area.y + edge * .70f), Color.white, 5f);

        using var title = new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, false, Color.white);
        float titleHeight = Text.LineHeight + 6f;
        float logoSize = Mathf.Min(210f, Mathf.Min(area.width * .34f, area.height * .46f));
        float top = area.center.y - (logoSize + 14f + titleHeight + 8f) * .5f;
        Widgets.DrawTextureFitted(new Rect(area.center.x - logoSize * .5f, top, logoSize, logoSize), emblem, 1f);
        float titleY = top + logoSize + 14f;
        GUI.color = Ink;
        Widgets.Label(new Rect(area.x, titleY, area.width, titleHeight), "什亭之匣");
        Widgets.DrawBoxSolid(new Rect(area.center.x - 16f, titleY + titleHeight + 4f, 32f, 3f), Yellow);
    }
}
