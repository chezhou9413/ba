using System;
using System.IO;
using RimUnity;

namespace BANWlLib.mainUI.Gaka;

//绑定一次目标，播放时直接更新原始层级，不逐帧搜索骨骼或材质。
internal sealed class GachaCurve
{
    private readonly Transform target;
    private readonly string kind;
    private readonly int first;
    private readonly float[] keys;
    private readonly Action<float> apply;
    private int lastFrame = -1;

    //验证并绑定当前轨道，缺失组件在抽卡扣费前报告。
    internal GachaCurve(GachaStage stage, GachaMotion.Track track)
    {
        target = stage.Nodes[track.Node];
        kind = track.Kind;
        first = track.Start;
        keys = track.Values;
        int channel = track.Component;
        switch (kind)
        {
            case "position":
            case "rotation":
            case "scale":
            case "euler":
                return;
            case "active":
                apply = v => target.gameObject.SetActive(v >= .5f);
                break;
            case "visible":
                MeshRenderer renderer = target.GetComponent<MeshRenderer>();
                apply = v => renderer.enabled = v >= .5f;
                break;
            case "fov":
                apply = v => stage.FieldOfView = v;
                break;
            case "roll":
                apply = v => stage.Roll = v;
                break;
            case "background":
                apply = v =>
                {
                    Vector4 color = stage.Camera.backgroundColor;
                    color[channel] = v;
                    stage.Camera.backgroundColor = color;
                };
                break;
            case "volume":
                apply = v => stage.Volume = v;
                break;
            case "startSize":
            case "startSizeY":
            case "startLifetime":
            case "startSpeed":
            case "minColor":
            case "maxColor":
                var main = target.GetComponent<ParticleSystem>().main;
                apply = v => ApplyParticle(main, channel, v);
                break;
            default:
                Material mat = stage.AnimatedMaterial(target);
                int property = Shader.PropertyToID(kind[(kind.IndexOf(':') + 1)..]);
                if (kind.StartsWith("float:", StringComparison.Ordinal))
                    apply = v => mat.SetFloat(property, v);
                else if (kind.StartsWith("vector:", StringComparison.Ordinal))
                    apply = v =>
                    {
                        Vector4 value = mat.GetVector(property);
                        value[channel] = v;
                        mat.SetVector(property, value);
                    };
                else throw new InvalidDataException("未知抽卡动画轨道：" + kind);
                break;
        }
    }

    //按真实时间插值。可见性使用阶跃采样，旋转沿四元数的短弧过渡。
    internal void Sample(float frame)
    {
        frame -= first;
        if (frame < 0) return;
        int width = kind == "rotation" ? 4 : apply == null ? 3 : 1;
        int last = keys.Length / width - 1;
        int i = Math.Min((int)frame, last);
        if (lastFrame == i && i == last) return;
        lastFrame = i;
        float t = frame - i;
        int a = i * width;
        int b = Math.Min(i + 1, last) * width;
        if (width == 1)
        {
            apply(kind is "active" or "visible" ? keys[a] : Mathf.Lerp(keys[a], keys[b], t));
            return;
        }
        if (width == 4)
        {
            target.localRotation = Quaternion.Slerp(Rotation(a), Rotation(b), t);
            return;
        }
        Vector3 v = Vector3.Lerp(Vector(a), Vector(b), t);
        if (kind == "position") target.localPosition = v;
        else if (kind == "scale") target.localScale = v;
        else target.localRotation = Quaternion.Euler(v);
    }

    //读取位置、缩放或欧拉角。
    private Vector3 Vector(int i) => new(keys[i], keys[i + 1], keys[i + 2]);

    //源动画以 XYZW 顺序保存旋转。
    private Quaternion Rotation(int i) => new(keys[i], keys[i + 1], keys[i + 2], keys[i + 3]);

    //还原粒子随镜头变化的尺寸、寿命、速度和颜色区间。
    private void ApplyParticle(ParticleSystem.MainModule main, int channel, float v)
    {
        if (kind is "minColor" or "maxColor")
        {
            Vector4 color = kind == "minColor" ? main.startColor.colorMin : main.startColor.colorMax;
            color[channel] = v;
            if (kind == "minColor") main.startColor.colorMin = color;
            else main.startColor.colorMax = color;
            return;
        }
        ref ParticleSystem.MinMaxCurve curve = ref main.startSize;
        if (kind == "startLifetime") curve = ref main.startLifetime;
        if (kind == "startSpeed") curve = ref main.startSpeed;
        if (kind == "startSizeY") curve = ref main.startSizeY;
        if (channel == 0) curve.constantMin = v;
        else curve.constantMax = v;
        if (kind == "startSize") main.startSizeX = curve;
    }
}
