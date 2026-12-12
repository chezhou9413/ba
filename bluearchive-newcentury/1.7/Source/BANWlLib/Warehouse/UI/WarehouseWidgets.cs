using System;
using BANWlLib.mainUI.Audio;
using BANWlLib.mainUI.Images;
using BANWlLib.mainUI.MonoComp;
using RimUnity;
using RimUnity.UI;
using newpro;

namespace BANWlLib.Warehouse;

//仓库以主画布设计分辨率排版，使用原有图片缓存和中文正文字体。
internal static class WarehouseWidgets
{
    internal static readonly Color Ink = new Color32(50, 50, 50, 255);
    internal static readonly Color DetailBlue = new Color32(46, 77, 115, 255);
    internal static readonly Color Navy = new(.16f, .28f, .40f);
    internal static readonly Color Paper = new(.94f, .97f, .98f);
    internal static readonly Vector2 TopLeft = new(0, 1);
    internal const string Art = "1.7/UIAssets/Warehouse/";
    private static Transform ShopPanel => UiMapData.goumaiMack.transform.Find("pilianggoumai");

    //仓库页面和弹层逐层加入首页导航，保留当前背景音乐。
    internal static void OpenLayer(GameObject layer)
    {
        var back = MonoComp_BackButton.instance;
        if (back.backObj == layer) return;
        layer.SetActive(true);
        back.setNewObj(layer, back.currentBgm);
    }

    //关闭当前一层，鼠标和退出键沿用同一个返回栈。
    internal static void GoBack() => MonoComp_BackButton.instance.onback();

    //以左上角定位控件，跨两个锚点时宽高是相对父区域的增量。
    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h,
        Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = parent.gameObject.layer;
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin ?? TopLeft;
        rect.anchorMax = anchorMax ?? rect.anchorMin;
        rect.pivot = TopLeft;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, -y);
        return rect;
    }

    //四边随父节点伸缩，内边距使用画布单位。
    internal static void Fill(RectTransform rect, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(-left - right, -top - bottom);
        rect.anchoredPosition = new Vector2((left - right) * .5f, (bottom - top) * .5f);
    }

    //水平行铺满可用宽度，保留两端间距。
    internal static RectTransform Row(Transform parent, string name, float left, float top, float right, float height) =>
        Box(parent, name, left, top, -left - right, height, TopLeft, Vector2.one);

    //让固定尺寸的详情组和弹窗居中。
    internal static void Center(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
    }

    //添加纯色底板，可按需拦截底层点击。
    internal static Image Paint(RectTransform rect, Color color, bool hit = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = hit;
        return image;
    }

    //保持原有占位，将图标按原图宽高比居中绘制。
    internal static Image Picture(RectTransform rect)
    {
        var center = new Vector2(.5f, .5f);
        var position = rect.anchoredPosition + Vector2.Scale(center - rect.pivot, rect.sizeDelta);
        rect.pivot = center;
        rect.anchoredPosition = position;
        var image = Paint(rect, Color.white);
        image.preserveAspect = true;
        return image;
    }

    //详情图标在框内居中，并保持原图比例。
    internal static Image ItemIcon(RectTransform frame) =>
        Picture(Box(frame, "图标", 0, 0, 0, 0,
            new Vector2(.07f, -.045f), new Vector2(.93f, 1.045f)));

    //物品框也用于裁剪子节点，底层纹理由游戏内容库持有，切页时仍可供相机采样。
    internal static void SetItemFrame(Image image, WarehouseItemDef item) =>
        BAUIImageCache.SetImmediateImage(image, "1.7/Textures/UI/BAWarehouse/" + item.FrameImage);

    //绑定仓库素材，切换状态时沿用同一图片控件。
    internal static void Skin(Image image, string name) => BAUIImageCache.SetImage(image, Art + name);

    //用原图边距保留圆角、装饰和轨道端点，中间的空白随容器延展。
    internal static void SlicedSkin(Image image, string name, Vector4 border, float pixelsPerUnit)
    {
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = pixelsPerUnit;
        BAUIImageCache.SetImage(image, Art + name, border);
    }

    //数量框两侧的斜边按实际框高等比缩放。
    internal static void QuantitySkin(Image image) =>
        SlicedSkin(image, "数字输入框", new Vector4(28, 7, 28, 7), 91f / image.rectTransform.rect.height);

    //标题和数值沿用名册的粗体，长说明和搜索框可单独使用正体。
    internal static Text Label(Transform parent, string value, float x, float y, float w, float h, int size,
        TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, FontStyle style = FontStyle.Bold)
    {
        return Label(Box(parent, "文字", x, y, w, h), value, size, align, color, style);
    }

    //为已经设置锚点的区域绑定文本。
    internal static Text Label(RectTransform rect, string value, int size,
        TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, FontStyle style = FontStyle.Bold)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = UiMapData.qinghuishitext1.font;
        label.fontSize = size;
        label.fontStyle = style;
        label.alignment = align;
        label.color = color ?? Ink;
        label.raycastTarget = false;
        label.supportRichText = false;
        label.text = value;
        return label;
    }

    //标题在页签可用的宽度内居中，留出图标位置并补偿中文字形基线。
    internal static Text TabLabel(RectTransform face, string value, int size, FontStyle style = FontStyle.Italic,
        float left = .05f, float right = .05f)
    {
        var rect = Box(face, "文字", 0, -size * .18f, 0, 0,
            new Vector2(left, 0), new Vector2(1 - right, 1));
        return Label(rect, value, size, style: style);
    }

    //长道具名和大额数量只在占位空间不足时缩小字号，保持在一行。
    internal static void FitLine(Text label, int minimum)
    {
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = minimum;
        label.resizeTextMaxSize = label.fontSize;
    }

    //顶栏和养成页都优先用大号粗体，长余额按实际字形宽度缩小，保留完整数字。
    internal static void FitBalance(Text label, int size)
    {
        label.fontStyle = FontStyle.Bold;
        label.fontSize = size;
        FitLine(label, 24);
    }

    //仓库的货币数量沿用顶栏的千位分隔，普通材料沿用原有计数。
    internal static string QuantityText(WarehouseItemDef item, int count) =>
        item.category == WarehouseCategory.Currency ? count.ToString("N0") : count.ToString();

    //给已绘制的底图添加按钮。
    internal static Button Click(Image image, Action action)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = UiMapData.mainUI.transform.Find("Buttom/cangku").GetComponent<Button>().colors;
        return BAUiClick.Bind(button, action);
    }

    //工具栏和数量键的文字或符号已经画在素材上。
    internal static Button IconButton(Transform parent, string skin, float x, float y, float w, float h,
        Action click, Vector2? anchor = null)
    {
        var rect = Box(parent, skin, x, y, w, h, anchor);
        var image = Picture(rect);
        Skin(image, skin);
        return Click(image, click);
    }

    //购买窗口的底图包含标题栏和黄线，标题与关闭图标直接使用同一预制体的节点。
    internal static RectTransform ShopWindow(Transform parent, string title, float scale, Action close)
    {
        var template = (RectTransform)ShopPanel;
        var rect = Box(parent, title, 0, 0, template.rect.width, template.rect.height);
        Center(rect);
        rect.localScale = Vector3.one * scale;
        Paint(rect, Color.white, true).sprite = template.GetComponent<Image>().sprite;
        var heading = RimUnity.Object.Instantiate(template.Find("title").GetComponent<Text>(), rect, false);
        heading.text = title;
        heading.raycastTarget = false;
        var dismiss = RimUnity.Object.Instantiate(template.Find("Close").GetComponent<Button>(), rect, false);
        BAUiClick.Bind(dismiss, close);
        return rect;
    }

    //复用商店整颗确认或取消按钮，等比缩放卡面、文字、按压状态和点击区域。
    internal static Button ShopAction(Transform parent, string part, string caption, float x, float y,
        float width, Action click)
    {
        var button = RimUnity.Object.Instantiate(ShopPanel.Find(part).GetComponent<Button>(), parent, false);
        var rect = (RectTransform)button.transform;
        float scale = width / rect.rect.width;
        rect.anchorMin = rect.anchorMax = rect.pivot = TopLeft;
        rect.localScale = Vector3.one * scale;
        rect.anchoredPosition = new Vector2(x, -y);
        var label = rect.Find("Text").GetComponent<Text>();
        label.text = caption;
        label.raycastTarget = false;
        return BAUiClick.Bind(button, click);
    }

    //物品摘要使用购买窗口的原尺寸内框。
    internal static void ShopItemBand(RectTransform rect)
    {
        var image = Picture(rect);
        image.sprite = ShopPanel.Find("shaidback").GetComponent<Image>().sprite;
    }

    //竖向滚动列表共用原图轨道、滑块和剪裁视口。
    internal static ScrollRect Scroll(RectTransform root, out RectTransform content)
    {
        var view = Box(root, "视口", 0, 0, 0, 0);
        Fill(view, right: 25);
        Paint(view, Color.clear, true);
        view.gameObject.AddComponent<RectMask2D>();
        content = Row(view, "列表内容", 0, 0, 0, 0);
        var barRect = Box(root, "滚动轴", -18, 0, 17, 0, new Vector2(1, 0), Vector2.one);
        var track = Paint(barRect, Color.white, true);
        var caps = new Vector4(0, 10, 0, 10);
        SlicedSkin(track, "滚动轴", caps, 19f / 17f);
        var handle = Box(barRect, "滑块", 0, 0, 0, 0);
        Fill(handle);
        var knob = Paint(handle, Color.white, true);
        SlicedSkin(knob, "滚动条", caps, 19f / 17f);
        var bar = barRect.gameObject.AddComponent<Scrollbar>();
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.handleRect = handle;
        bar.targetGraphic = knob;
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 52;
        scroll.verticalScrollbar = bar;
        return scroll;
    }
}
