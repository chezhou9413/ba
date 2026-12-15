using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentEquipment;

//选择阶级时只改变预览条，结算后金色进度与实际穿戴的阶级一致。
internal sealed class EquipmentTierPreview
{
    private readonly Image current, preview;
    private float from, target, start;

    //每个装备槽保留自己的进度条。
    internal EquipmentTierPreview(RectTransform row)
    {
        var bar = row.Find("Band/TierProgress");
        current = bar.Find("Current").GetComponent<Image>();
        preview = bar.Find("Preview").GetComponent<Image>();
    }

    //连续改选时从当前长度过渡，重开弹窗和结算时直接显示目标。
    internal void SetTiers(int tier, int next, int limit, bool snap)
    {
        current.fillAmount = (float)tier / limit;
        float goal = (float)next / limit;
        if (!snap && goal == target) return;
        if (snap) preview.fillAmount = goal;
        from = preview.fillAmount;
        target = goal;
        start = Time.unscaledTime;
    }

    //真实时间驱动预览，暂停游戏时仍能调整阶级。
    internal void UpdatePreview()
    {
        if (preview.fillAmount == target) return;
        float t = (Time.unscaledTime - start) / .20f;
        preview.fillAmount = t >= 1f ? target : Mathf.SmoothStep(from, target, t);
    }
}
