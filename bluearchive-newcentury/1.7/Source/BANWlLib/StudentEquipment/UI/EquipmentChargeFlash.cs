using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentEquipment;

//让蓄光沿实际材料卡或确认按钮的轮廓播放，并随滚动视口一起裁剪。
internal sealed class EquipmentChargeFlash
{
    private readonly RectTransform home, charge;
    private readonly Animator animator;
    private Image mask, face;
    private CanvasGroup opacity;

    //保留剪辑的裁剪框和序列帧，两者的相对位置由原动画驱动。
    internal EquipmentChargeFlash(RectTransform material, Animator animator)
    {
        home = material;
        charge = (RectTransform)material.Find("Charge");
        this.animator = animator;
    }

    //首次播放才创建遮罩，避免把运行中的层级复制给其他装备槽。
    internal void Attach(Image face)
    {
        this.face = face;
        if (mask == null)
        {
            var host = new GameObject("ChargeMask", typeof(RectTransform)) { layer = face.gameObject.layer };
            host.SetActive(false);
            mask = host.AddComponent<Image>();
            mask.raycastTarget = false;
            host.AddComponent<Mask>().showMaskGraphic = false;
            opacity = host.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = false;
            animator.avatarBindings = new[]
            {
                new AnimatorBinding { path = "Material/Charge", target = charge },
                new AnimatorBinding { path = "Material/Charge/Sheet", target = charge.Find("Sheet") }
            };
            charge.SetParent(mask.rectTransform, false);
            animator.Rebind();
        }

        mask.sprite = face.overrideSprite;
        var area = mask.rectTransform;
        area.SetParent(face.rectTransform, false);
        area.SetAsFirstSibling();
        area.anchorMin = area.anchorMax = area.pivot = face.rectTransform.pivot;
        area.sizeDelta = home.rect.size;
        area.anchoredPosition = Vector2.zero;
        opacity.alpha = 0f;
        mask.gameObject.SetActive(true);
    }

    //整段剪辑连同每帧裁剪偏移一起缩放，贴合卡面实际绘出的精灵范围。
    internal void Draw(float elapsed)
    {
        var size = face.rectTransform.rect.size;
        if (face.preserveAspect)
        {
            var art = mask.sprite.rect.size;
            size = art * Mathf.Min(size.x / art.x, size.y / art.y);
        }
        var area = mask.rectTransform;
        area.localScale = new Vector3(size.x / area.sizeDelta.x, size.y / area.sizeDelta.y, 1f);
        opacity.alpha = .70f * Mathf.SmoothStep(0f, 1f, elapsed / .10f);
    }

    //提前关窗也清除卡面上的光层，方便材料行复用。
    internal void Stop()
    {
        if (face == null) return;
        face = null;
        mask.gameObject.SetActive(false);
        mask.rectTransform.SetParent(home, false);
    }
}
