using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimUnity;
using Object = RimUnity.Object;

namespace BANWlLib.mainUI.Gaka;

//一个原版导演场次。只绑定本次稀有度需要的卡位、音效与子导演。
internal sealed class GachaStage
{
    internal readonly GameObject Root;
    internal readonly Transform[] Nodes;
    internal readonly Camera Camera;
    internal readonly float Duration;
    internal float FieldOfView;
    internal float Roll;
    internal float Volume;

    private readonly Transform lookAt;
    private readonly bool isReveal;
    private readonly List<Sequence> sequences = new();
    private readonly Dictionary<Transform, Material> skinMaterials = new();

    //实例沿用加载页准备的模板和时间轴，控件与播放游标由本次抽取独占。
    internal GachaStage(string name, Transform parent, int[] ranks, RenderTexture output)
    {
        var (template, source) = GachaAssets.Stages[name];
        isReveal = name.StartsWith("Signature_ConFirm", StringComparison.Ordinal)
            || name.StartsWith("Result", StringComparison.Ordinal);
        Root = Object.Instantiate(template, parent, false);
        Nodes = Root.GetComponentsInChildren<Transform>(true);
        Camera = Root.GetComponentInChildren<Camera>(true);
        Camera.targetTexture = output;
        FieldOfView = Camera.fieldOfView;
        Volume = source.Volume;
        Duration = source.Duration;
        lookAt = source.Target < 0 ? null : Nodes[source.Target];
        foreach (var entry in source.Sequences)
        {
            float delay = 0;
            if (entry.Slot != 0)
            {
                Transform rarity = Nodes[entry.Node].parent;
                bool selected = ranks[entry.Slot - 1] == entry.Rank;
                rarity.gameObject.SetActive(selected);
                if (!selected) continue;
                //同一张卡的粒子与音效从它在主轨道首次出现时开始计时。
                var active = source.Sequences[0].Tracks.Single(t => t.Kind == "active" && Nodes[t.Node] == rarity.parent);
                delay = (active.Start + Array.FindIndex(active.Values, x => x >= .5f)) / 30f;
            }
            sequences.Add(new Sequence(this, entry, delay));
        }
    }

    //普通网格和粒子由渲染器管理副本。蒙皮网格自行保留实例材质。
    internal Material AnimatedMaterial(Transform node)
    {
        if (node.GetComponent<MeshRenderer>() is { } mesh) return mesh.material;
        if (node.GetComponent<ParticleSystemRenderer>() is { } particle) return particle.material;
        if (skinMaterials.TryGetValue(node, out var instance)) return instance;
        var skin = node.GetComponent<SkinnedMeshRenderer>();
        if (skin == null) throw new InvalidDataException("抽卡动画节点缺少渲染器：" + node.name);
        instance = new Material(skin.sharedMaterial);
        //保留虹膜等其它子网格的材质槽，不修改模板共享的数组。
        var materials = (Material[])skin.sharedMaterials.Clone();
        materials[0] = instance;
        skin.sharedMaterials = materials;
        skinMaterials.Add(node, instance);
        return instance;
    }

    //先同步所有轨道，再计算镜头朝向和纸面构图，保持原始横屏视野。
    internal void Sample(float time, Material display)
    {
        foreach (var sequence in sequences) sequence.Sample(time, Nodes);
        if (lookAt != null)
        {
            Vector3 direction = lookAt.position - Camera.transform.position;
            Camera.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.AngleAxis(-Roll, Vector3.forward);
        }
        float fit = Math.Max(1f, (16f / 9f) / Camera.aspect);
        Camera.fieldOfView = MathF.Atan(MathF.Tan(FieldOfView * MathF.PI / 360f) * fit) * 360f / MathF.PI;
        display.SetFloat("_ChromaticAberration", .2f * Volume);
        //翻面和落卡共享局部泛光，两个镜头收尾时都平滑回到原片白场。
        display.SetFloat("_RevealMix", isReveal ? Mathf.SmoothStep(0f, 1f, (Duration - time) / .2f) : 0f);
    }

    //释放渲染器未接管的材质。
    internal void ReleaseMaterials()
    {
        foreach (Material mat in skinMaterials.Values) Object.Destroy(mat);
        skinMaterials.Clear();
    }

    //独立导演可拥有不同的激活时间和音频。父节点关闭后不继续发声。
    private sealed class Sequence
    {
        private readonly float delay;
        private readonly GachaCurve[] curves;
        private readonly GachaMotion.Control[] controls;
        private readonly (GachaMotion.Cue cue, AudioSource source)[] sounds;
        private float previous = -1;

        //实例音源附着到导演节点，跳过阶段时与节点一起停止。
        internal Sequence(GachaStage stage, GachaMotion.Sequence entry, float delay)
        {
            this.delay = delay;
            curves = entry.Tracks.Select(t => new GachaCurve(stage, t)).ToArray();
            controls = entry.Controls;
            sounds = entry.Audio.Select(cue =>
            {
                AudioSource source = stage.Nodes[entry.Node].gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.clip = GachaAssets.Sounds[cue.Name];
                source.pitch = cue.Pitch;
                source.volume = cue.Volume;
                return (cue, source);
            }).ToArray();
        }

        //低帧率跨越触发点时只执行一次，等待签名循环时重置游标。
        internal void Sample(float elapsed, Transform[] nodes)
        {
            float time = elapsed - delay;
            if (time < 0) return;
            if (time < previous) previous = -1;
            foreach (var curve in curves) curve.Sample(time * 30);
            foreach (var control in controls)
            {
                GameObject group = nodes[control.Node].gameObject;
                bool active = time >= control.Start && time < control.End;
                if (group.activeSelf == active) continue;
                group.SetActive(active);
                if (active)
                    foreach (var particle in group.GetComponentsInChildren<ParticleSystem>())
                    {
                        particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                        particle.Play(false);
                    }
            }
            foreach (var (cue, source) in sounds)
                if (cue.Start > previous && cue.Start <= time) source.Play();
            previous = time;
        }
    }
}
