using RimUnity;
using RimUnity.UI;

namespace BANWlLib.StudentEquipment;

//一次成长开关同步显示当前勾选状态和文字。
internal sealed class EquipmentGrowthModeToggle
{
    private readonly GameObject tick;
    private readonly Text state;
    private readonly Color onColor;
    private static readonly Color OffColor = new Color32(108, 123, 136, 255);

    //勾线和文字都由按钮预制体提供，整块按钮共用原来的点击区域。
    internal EquipmentGrowthModeToggle(Transform button)
    {
        tick = button.Find("Box/Tick").gameObject;
        state = button.Find("State").GetComponent<Text>();
        onColor = state.color;
    }

    //点击或重新打开窗口时，整枚勾和 ON/OFF 同时切换。
    internal void Set(bool enabled)
    {
        tick.SetActive(enabled);
        state.text = enabled ? "ON" : "OFF";
        state.color = enabled ? onColor : OffColor;
    }
}
