using System;
using BANWlLib.mainUI.Audio;
using RimUnity;
using RimUnity.EventSystems;
using RimUnity.UI;

namespace BANWlLib.StudentGrowth;

//点按选一本，长按连续选十本。离开卡片、松手和关闭页面都会停止连选。
internal sealed class ReportCardInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISubmitHandler
{
    internal Func<int, bool> Select;
    private Button button;
    private Animator pulse;
    private bool holding;
    private float repeatAt;

    //使用卡片预制体中的按钮与触点动画。
    private void Awake()
    {
        button = GetComponent<Button>();
        pulse = transform.Find("Tap").GetComponent<Animator>();
    }

    //只响应主键，首次按下立即显示经验变化。
    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        var card = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(card, e.position, e.pressEventCamera, out var point)) return;
        ((RectTransform)pulse.transform).anchoredPosition = point - card.rect.center;
        holding = Pick(1);
        if (holding) BAUiClick.Play();
        repeatAt = Time.unscaledTime + .4f;
    }

    //释放后保留已选择的数量。
    public void OnPointerUp(PointerEventData e) => holding = false;

    //把指针拖出卡片可提前结束连选。
    public void OnPointerExit(PointerEventData e) => holding = false;

    //键盘聚焦在书卡上时也能逐本选择。
    public void OnSubmit(BaseEventData e)
    {
        ((RectTransform)pulse.transform).anchoredPosition = Vector2.zero;
        if (Pick(1)) BAUiClick.Play();
    }

    //页面隐藏时停止旧学生的输入反馈。
    private void OnDisable()
    {
        holding = false;
        if (pulse != null) pulse.gameObject.SetActive(false);
    }

    //使用界面时钟，游戏暂停也能长按。
    private void Update()
    {
        if (!holding || Time.unscaledTime < repeatAt) return;
        holding = Pick(10);
        repeatAt = Time.unscaledTime + .16f;
    }

    //只有选入报告时才重播原生按压动画。
    private bool Pick(int amount)
    {
        if (!button.interactable || !Select(amount)) return false;
        pulse.gameObject.SetActive(true);
        pulse.Play("ReportPress", 0, 0f);
        return true;
    }
}
