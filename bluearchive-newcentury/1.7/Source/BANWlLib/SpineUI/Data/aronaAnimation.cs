using System;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#else
using RimUnity;
#endif

//保存一句台词对应的动画、口型和语音。
[Serializable]
public class aronaAnimation
{
    public string spineAnimationName;
    public string Mouth_Tex;
    public string defMouse_Tex;
    public AudioClip aronaAudioClip;
    public bool isBlink = true;
    public string text;
}

