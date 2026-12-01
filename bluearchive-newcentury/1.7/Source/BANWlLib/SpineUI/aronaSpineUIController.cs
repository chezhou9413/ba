using System.Collections;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.UI;
#else
using RimUnity;
using RimUnity.UI;
#endif

//控制阿罗娜的互动台词、语音和表情。
public class aronaSpineUIController : MonoBehaviour
{
    public AudioSource audioSource;
    public Button Button;
    public aronaSpineUI AronaSpineUI;
    public AudioClip audioClip;

    public Image targetImage;
    private Text targetIext;
    
    public List<aronaAnimation> oneClick = new List<aronaAnimation>();
    public List<aronaAnimation> start = new List<aronaAnimation>();
    public bool isStartPlay = false;
    public string MouseDefaultName;
    public string defAnimName;
    public string bikeAnimName;
    public int nextIndex = 0;
    public int nextIndex2 = 0;
    //在界面启用前绑定交互控件。
    void Awake()
    {
        Button = GetComponent<Button>();
        Button.onClick.AddListener(() =>
        {
            ControllerArona();
        });
        targetIext = targetImage.transform.Find("Text").GetComponent<Text>();
    }

    //打开界面后安排播放入场台词。
    void OnEnable()
    {
        StartCoroutine(PlayOnEnableRoutine());
    }

    //等一帧后选择并播放入场台词。
    private IEnumerator PlayOnEnableRoutine()
    {
        // 等一帧，让 Awake 等初始化先跑
        yield return null;

        // 额外再检查一次依赖，避免 null
        if (start == null || start.Count == 0)
        {
            Warn("aronaSpineUIController: start 列表为空，无法播放。");
            yield break;
        }
        int count = start.Count;
        if (count <= 1)
        {
            nextIndex2 = 0;
        }
        else
        {
            nextIndex2 = (nextIndex2 + Random.Range(1, count)) % count;
        }
        var anim = start[nextIndex2];
        if (anim == null)
        {
            Warn("aronaSpineUIController: 从 start 列表取到 null 元素。");
            yield break;
        }

        PlayArona(anim);
    }
    //在制作工程的控制台中关联发出警告的组件。
    private void Warn(string message)
    {
#if UNITY_5_3_OR_NEWER
        Debug.LogWarning(message, this);
#else
        Debug.LogWarning(message);
#endif
    }

    //语音播放完毕后响应下一次点击。
    public void ControllerArona()
    {
        if (!audioSource.isPlaying)
        {
            int count = oneClick.Count;
            if (count <= 1)
            {
                nextIndex = 0;
            }
            else
            {
                nextIndex = (nextIndex + Random.Range(1, count)) % count;
            }
            PlayArona(oneClick[nextIndex]);
        }
    }

    //同步触发表情、语音、口型和台词。
    public void PlayArona(aronaAnimation aronaAnimation)
    {
        //对话表情只播放一次，语音结束后由口型组件恢复待机，避免短动作反复抽动。
        AronaSpineUI.graphic.AnimationState.SetAnimation(2, aronaAnimation.spineAnimationName, false);
        audioSource.PlayOneShot(aronaAnimation.aronaAudioClip);
        AronaSpineUI.MouseImage = aronaAnimation.Mouth_Tex;
        AronaSpineUI.defMouseImage = aronaAnimation.defMouse_Tex;
        AronaSpineUI.isBlink = aronaAnimation.isBlink;
        StartFadeOut(aronaAnimation.aronaAudioClip.length + 3f, 0.5f, aronaAnimation.text);
    }
    //按帧更新交互状态。
    void Update()
    {

    }

    //显示台词，并按播放时间安排淡出。
    public void StartFadeOut(float delay, float fadeDuration, string text)
    {
        delay -= 2f;
        targetIext.text = text;
        var color = targetImage.color;
        var color2 = targetIext.color;
        color.a = 1f;
        color2.a = 1f;
        targetImage.color = color;
        targetIext.color = color2;
        targetImage.gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(FadeOutAndDisable(delay, fadeDuration));
    }

    //等待台词结束后淡出并收起对话框。
    private IEnumerator FadeOutAndDisable(float delay, float fadeDuration)
    {
        // 等待 delay 秒后开始淡出
        yield return new WaitForSeconds(delay);
        var color = targetImage.color;
        var color2 = targetIext.color;
        float startAlpha = color.a;
        float time = 0f;

        // 逐渐降低 alpha
        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            float t = time / fadeDuration;
            color.a = Mathf.Lerp(startAlpha, 0f, t);
            color2.a = Mathf.Lerp(startAlpha, 0f, t);
            targetImage.color = color;
            targetIext.color = color2;
            yield return null;
        }

        color.a = 0f;
        targetImage.color = color;

        // 禁用整个物体
        targetImage.gameObject.SetActive(false);
    }
}
