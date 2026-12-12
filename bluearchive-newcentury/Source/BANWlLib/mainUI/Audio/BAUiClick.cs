using System;
using MyCoolMusicMod.MyCoolMusicMod;
using RimUnity.UI;

namespace BANWlLib.mainUI.Audio;

//学生手册和仓库共用主界面缓存的点击音效。
internal static class BAUiClick
{
    //按下就生效的控件在接受输入后直接播放。
    internal static void Play() => LoopBGMManager.playEffAudio("鼠标点击音效");

    //只在按钮接受操作时播放，演出期间的输入锁同时拦住音效和操作。
    internal static Button Bind(Button button, Action action, Func<bool> canClick = null)
    {
        button.onClick.AddListener(() =>
        {
            if (canClick?.Invoke() == false) return;
            Play();
            action();
        });
        return button;
    }
}
