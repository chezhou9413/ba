using System;
using RimUnity;
using RimUnity.UI;
using RimUnity.EventSystems;
using newpro;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.Warehouse;

//输入、剪贴板和中文输入法由 RimUnity 编辑器处理，文字使用主页的游戏字体绘制。
internal sealed class WarehouseInput : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    internal TMP_InputField Field { get; private set; }
    private static int canceledFrame = -1;
    internal static bool HandlesEscape => canceledFrame == Time.frameCount ||
        EventSystem.current?.currentSelectedGameObject?.GetComponent<WarehouseInput>()?.Field.isFocused == true;
    private RectTransform view, highlight, caret;
    private Text text, measure;
    private string hint, lastText;
    private int lastCaret = -1, lastAnchor = -1;
    private bool lastFocus;
    private Vector2 lastSize;
    private float offset;
    private Color ink;

    //在搜索框或数字框的图片上创建可编辑区域。
    internal static WarehouseInput Create(RectTransform rect, string placeholder, int left, bool digits)
    {
        var bg = Paint(rect, Color.white, true);
        if (digits) QuantitySkin(bg);
        else SlicedSkin(bg, "搜索框", new Vector4(108, 12, 22, 12), 105f / rect.rect.height);
        var field = rect.gameObject.AddComponent<TMP_InputField>();
        field.targetGraphic = bg;
        field.characterLimit = digits ? 10 : 64;
        field.characterValidation = digits ? TMP_InputField.CharacterValidation.Digit : TMP_InputField.CharacterValidation.None;
        field.richText = false;
        var input = rect.gameObject.AddComponent<WarehouseInput>();
        input.Field = field;
        field.onDeselect.AddListener(_ => { if (field.wasCanceled) canceledFrame = Time.frameCount; });
        input.ink = digits ? Color.white : Ink;
        input.hint = placeholder;
        input.view = Box(rect, "文字区域", 0, 0, 0, 0);
        Fill(input.view, left, 4, 14, 4);
        input.view.gameObject.AddComponent<RectMask2D>();
        field.textViewport = input.view;
        Vector2 size = input.view.rect.size;
        float height = size.y;
        input.highlight = Box(input.view, "选区", 0, 5, 0, height - 10);
        Paint(input.highlight, new Color(.24f, .58f, .91f, .42f));
        var style = digits ? FontStyle.Bold : FontStyle.Normal;
        input.text = Label(input.view, "", 0, 0, size.x, height, 30, TextAnchor.MiddleLeft, input.ink, style);
        input.text.horizontalOverflow = HorizontalWrapMode.Overflow;
        input.measure = Label(input.view, "", 0, 0, 1, height, 30, TextAnchor.MiddleLeft, style: style);
        input.measure.enabled = false;
        input.caret = Box(input.view, "光标", 0, 6, 2, height - 12);
        Paint(input.caret, input.ink);
        return input;
    }

    //按游戏字体测量子串，与画布显示使用相同的字宽。
    private float Width(string value, int length)
    {
        if (length <= 0) return 0;
        measure.text = length == value.Length ? value : value.Substring(0, length);
        return measure.preferredWidth;
    }

    //使用字符的中点定位鼠标，选择时跳过 UTF-16 代理对内侧。
    private int Hit(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(view, data.position, data.pressEventCamera, out var point);
        float x = point.x - view.rect.xMin + offset;
        int previous = 0;
        float prevWidth = 0;
        for (int end = 1; end <= Field.text.Length; end++)
        {
            if (end < Field.text.Length && char.IsLowSurrogate(Field.text[end])) continue;
            float width = Width(Field.text, end);
            if (x < (prevWidth + width) * .5f) return previous;
            previous = end;
            prevWidth = width;
        }
        return Field.text.Length;
    }

    //单击定位光标，双击选中文本。
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !Field.interactable) return;
        if (data.clickCount >= 2) { Field.stringSelectPosition = 0; Field.stringPosition = Field.text.Length; }
        else Field.stringSelectPosition = Field.stringPosition = Hit(data);
    }

    //拖动选择沿用输入组件的选区和键盘操作。
    public void OnDrag(PointerEventData data)
    {
        if (Field.isFocused && data.button == PointerEventData.InputButton.Left) Field.stringPosition = Hit(data);
    }

    //输入内容、选区或可用宽度变化时重新排布文字与光标。
    private void LateUpdate()
    {
        bool focus = Field.isFocused;
        string composition = focus ? UnityEngine.Input.compositionString : "";
        string value = Field.text;
        int active = Field.stringPosition, anchor = Field.stringSelectPosition;
        if (!string.IsNullOrEmpty(composition))
        {
            int start = Math.Min(active, anchor);
            value = value.Remove(start, Math.Abs(active - anchor)).Insert(start, composition);
            active = anchor = start + Math.Clamp(UnityStubs.Internal.ImeComposition.Cursor, 0, composition.Length);
        }
        Vector2 size = view.rect.size;
        if (size.x <= 3 || size.y <= 12) return;
        if (lastText != value || lastCaret != active || lastAnchor != anchor || lastFocus != focus || lastSize != size)
        {
            float at = Width(value, active), from = Width(value, anchor), width = size.x;
            offset = focus ? Math.Clamp(offset, Math.Max(0, at - width + 3), at) : 0;
            text.text = value.Length == 0 ? hint : value;
            text.rectTransform.sizeDelta = new Vector2(Math.Max(width, Width(value, value.Length)), size.y);
            text.color = value.Length == 0 ? new Color(.39f, .48f, .55f) : ink;
            text.rectTransform.anchoredPosition = new Vector2(-offset, 0);
            highlight.anchoredPosition = new Vector2(Math.Min(at, from) - offset, -5);
            highlight.sizeDelta = new Vector2(Math.Abs(at - from), size.y - 10);
            highlight.gameObject.SetActive(focus && active != anchor);
            caret.anchoredPosition = new Vector2(at - offset, -6);
            caret.sizeDelta = new Vector2(2, size.y - 12);
            lastSize = size;
            lastText = value; lastCaret = active; lastAnchor = anchor; lastFocus = focus;
        }
        caret.gameObject.SetActive(focus && active == anchor && Time.unscaledTime % 1f < .65f);
        if (focus)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(UiMapData.uiCamera, caret.TransformPoint(new Vector3(0, -caret.sizeDelta.y, 0)));
            UnityStubs.Internal.ImeComposition.SetCandidatePos(new UnityEngine.Vector2(screen.x, UnityEngine.Screen.height - screen.y));
        }
    }
}
