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
    private const float ResultFadeStart = 45f / 30f;
    private const float ResultHold = .5f;

    internal readonly GameObject Root;
    internal readonly Transform[] Nodes;
    internal readonly Camera Camera;
    internal readonly float Duration;
    internal float FieldOfView;
    internal float Roll;
    internal float Volume;

    private readonly Transform lookAt;
    private readonly bool isResult;
    private readonly bool isReveal;
    private readonly List<Sequence> sequences = new();
    private readonly Dictionary<Transform, Material> skinMaterials = new();

    //实例沿用加载页准备的模板和时间轴，控件与播放游标由本次抽取独占。
    internal GachaStage(string name, Transform parent, int[] ranks, RenderTexture output)
    {
        var (template, source) = GachaAssets.Stages[name];
        isResult = name.StartsWith("Result", StringComparison.Ordinal);
        isReveal = isResult || name.StartsWith("Signature_ConFirm", StringComparison.Ordinal);
        Root = Object.Instantiate(template, parent, false);
        Nodes = Root.GetComponentsInChildren<Transform>(true);
        Camera = Root.GetComponentInChildren<Camera>(true);
        Camera.targetTexture = output;
        FieldOfView = Camera.fieldOfView;
        Volume = source.Volume;
        Duration = source.Duration + (isResult ? ResultHold : 0f);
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
        //原片第 45 帧开始泛白。落齐后只延后主镜头，让各卡位的光效和声音继续播放。
        float mainTime = isResult && time > ResultFadeStart ? Math.Max(ResultFadeStart, time - ResultHold) : time;
        sequences[0].Sample(mainTime, Nodes);
        for (int i = 1; i < sequences.Count; i++) sequences[i].Sample(time, Nodes);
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

    //独立导演按各自的激活时间采样动画和触发声音。
    private sealed class Sequence
    {
        private readonly float delay;
        private readonly GachaCurve[] curves;
        private readonly GachaMotion.Control[] controls;
        private readonly List<(float start, AudioSource source, float volume)> sounds = new();
        private float previous = -1;

        //绑定当前导演的动画和音源，落卡短音由各张档案的位移轨道触发。
        internal Sequence(GachaStage stage, GachaMotion.Sequence entry, float delay)
        {
            this.delay = delay;
            curves = entry.Tracks.Select(t => new GachaCurve(stage, t)).ToArray();
            controls = entry.Controls;
            foreach (var cue in entry.Audio)
            {
                //档案拍出声在前摇末尾起音，重音落在签名入场，需跨镜头播完。
                Transform owner = cue.Name == "UI_Gacha_Normal_02b" ? stage.Root.transform.parent : stage.Nodes[entry.Node];
                AudioSource source = owner.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.clip = GachaAssets.Sounds[cue.Name];
                source.pitch = cue.Pitch;
                //短音峰值比转场声低约 26 分贝，分开调整两者的音量，避免落点被盖住。
                if (cue.Name != "UI_Gacha_Result10_01")
                {
                    float volume = cue.Name == "UI_Gacha_Normal_05" ? cue.Volume * .5f : cue.Volume;
                    sounds.Add((cue.Start, source, volume));
                    continue;
                }
                //首张与后续卡的间隔不同，取每张档案位移曲线的最后一帧。
                foreach (var track in entry.Tracks)
                {
                    if (track.Kind != "position" ||
                        !stage.Nodes[track.Node].gameObject.name.StartsWith("Card", StringComparison.Ordinal)) continue;
                    int frame = track.Start + track.Values.Length / 3 - 1;
                    sounds.Add((frame / 30f, source, cue.Volume * 6f));
                }
            }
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
            foreach (var (start, source, volume) in sounds)
                if (start > previous && start <= time) source.PlayOneShot(source.clip, volume);
            previous = time;
        }
    }
}
