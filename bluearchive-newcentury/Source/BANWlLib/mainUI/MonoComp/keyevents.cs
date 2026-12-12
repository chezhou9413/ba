using System.Collections.Generic;
using BANWlLib.mainUI.Gaka;
using BANWlLib.mainUI.MonoComp;
using newpro;
using RimUnity;
using Verse;
//处理主界面的退出按键和鼠标点击特效。
public class keyevents : MonoBehaviour
{
    private readonly List<ParticleSystem> clicks = new();

    //点击位置投影到独立UI画布，粒子与界面保持同一深度。
    void Update()
    {
        if (UiMapData.uiclose)
        {
            //抽卡期间由过场处理跳过，Esc 不触发下层页面的返回操作。
            if (GakaMapData.activeAnimation == null && Input.GetKeyDown(global::UnityEngine.KeyCode.Escape)
                && !BANWlLib.Warehouse.WarehouseInput.HandlesEscape)
            {
                MonoComp_BackButton.instance.onback();
            }
            if (Input.GetMouseButtonDown(0)) // 0 = 左键
            {
                Camera camera = UiMapData.uiCamera;
                float depth = Vector3.Dot(UiMapData.mainUI.transform.position - camera.transform.position, camera.transform.forward);
                Vector3 worldPos = camera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, depth));
                SpawnParticleAtPosition(worldPos);
            }
        }
    }

    //点击粒子播完会自行隐藏，连点时只为仍在重叠播放的效果增加实例。
    public void SpawnParticleAtPosition(Vector3 worldPos)
    {
        if (UiMapData.buyParticle == null) return;
        var effect = clicks.Find(static particle => !particle.gameObject.activeSelf);
        if (effect == null)
        {
            var instance = Object.Instantiate(UiMapData.buyParticle, worldPos, Quaternion.identity);
            instance.transform.SetParent(transform, true);
            effect = instance.GetComponent<ParticleSystem>();
            if (effect == null)
            {
                Object.Destroy(instance);
                Log.Error("[BA UI] 点击特效预制体缺少根粒子系统。");
                return;
            }
            effect.main.useUnscaledTime = true;
            effect.main.stopAction = ParticleSystemStopAction.Disable;
            clicks.Add(effect);
        }
        effect.transform.position = worldPos;
        effect.transform.SetAsLastSibling();
        effect.gameObject.SetActive(true);
        effect.Play(false);
    }

    //关闭主界面时清空尚未结束的点击特效，避免下次打开时继续播放。
    private void OnDisable()
    {
        foreach (var effect in clicks)
        {
            if (effect == null || !effect.gameObject.activeSelf) continue;
            effect.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.gameObject.SetActive(false);
        }
    }
}

