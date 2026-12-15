using System.Collections.Generic;
using System.Runtime.InteropServices;
using RimUnity;
using RimUnity.UI;
using static RimUnity.Mathf;

namespace BANWlLib.StudentEquipment;

//结算的前后光层分别合批绘制，光环、星芒和光束共用画布坐标与白色纹理。
internal sealed class EquipmentGrowthLights : MeshGraphic
{
    private static readonly Color Ice = new(.47f, 1f, 1f), Blue = new(.12f, .46f, 1f), Gold = new(1f, .91f, .44f);
    private static readonly Vector2[] Circle = CirclePoints();
    private static readonly Vector2[] Glints =
    {
        new(-.76f, .66f), new(-.52f, .78f), new(-.78f, .02f), new(.36f, .84f), new(.42f, .96f),
        new(.82f, .05f), new(-.22f, -.60f), new(.43f, -.90f), new(.65f, -.59f), new(-.18f, -.96f)
    };
    private readonly List<GuiVertex> vertices = new(4096);
    internal bool Foreground;
    internal int Count;
    internal float Elapsed;
    internal Rect Materials;

    //只按实际升阶的件数排列，单件时放在屏幕中央。
    internal static Vector2 Seat(int index, int count) => new((index - (count - 1) * .5f) * 436f, 22f);

    //每件错开三帧入场，随后一起点亮。
    internal static float EntryTime(int index) => .82f + .05f * index;

    //只持有当前帧的几何，下一帧复用原有容量。
    protected override void PopulateMesh(UiMeshWriter output)
    {
        vertices.Clear();
        if (Foreground)
        {
            for (int i = 0; i < Count; i++) Reveal(Seat(i, Count), i);
            Sweep();
        }
        else
        {
            Charge();
            for (int i = 0; i < Count; i++) Aura(Seat(i, Count), i);
        }
        if (vertices.Count != 0) output.Submit(CollectionsMarshal.AsSpan(vertices), Texture2D.whiteTexture, null);
    }

    //整块材料区先泛白，随后向边缘收成细框，中心光球向外扩散。
    private void Charge()
    {
        float t = Elapsed;
        if (t < .10f || t >= 1.14f) return;
        Vector2 p = Materials.center, half = Materials.size * .5f;
        float light = SmoothStep(0, 1, (t - .10f) / .07f);
        float border = light * SmoothStep(1, 0, (t - .41f) / .26f);
        if (border > 0f)
        {
            float fill = light * SmoothStep(1, 0, (t - .19f) / .24f);
            Strip(Materials.min, new Vector2(Materials.xMax, Materials.yMin), Vector2.up * Materials.height,
                Fade(Ice, fill), Fade(Ice, fill));
            float width = 4f + SmoothStep(112f, 0f, (t - .22f) / .16f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 normal = Circle[i * 16], side = new(-normal.y, normal.x);
                Vector2 edge = p + Vector2.Scale(normal, half), extent = Vector2.Scale(side, half);
                Vector2 a = edge - extent, b = edge + extent;
                Strip(a, b, normal * 56f, Fade(Blue, .8f * border), Fade(Blue, 0));
                Strip(a, b, -normal * 68f, Fade(Ice, .72f * border), Fade(Ice, 0));
                Strip(a, b, -normal * width, Fade(Color.white, border), Fade(Ice, border));
            }
        }
        float unit = Min(half.x / 400f, half.y / 240f);
        float burst = light * SmoothStep(1f, 0f, (t - .32f) / .26f);
        if (burst > 0)
        {
            Glow(p, 323f * unit, Fade(Blue, burst));
            Glow(p, 176f * unit, Fade(Ice, burst));
            Glow(p, 94f * unit, Fade(Color.white, burst));
            float pull = InverseLerp(.22f, .54f, t);
            for (int i = 0; i < 21; i++)
            {
                Vector2 dir = Circle[(i * 13 + 2) % 64];
                float radius = (362f + i * 47 % 188) * (1f - pull) * unit;
                float tail = (90f + i * 29 % 135) * unit * Sin(PI * pull);
                Ray(p + dir * radius, dir, tail, 3f * unit, Fade(Color.white, burst));
            }
        }
        float wave = SmoothStep(0, 1, (t - .25f) / .12f) * SmoothStep(1, 0, (t - .51f) / .25f);
        if (wave > 0)
            Ring(p, unit * (56f + 116f * SmoothStep(0, 1, (t - .25f) / .25f)),
                unit * (3f + SmoothStep(106f, 0f, (t - .34f) / .12f)), wave);
        float tailLight = SmoothStep(0, 1, (t - .43f) / .10f) * SmoothStep(1, 0, (t - .75f) / .39f);
        if (tailLight <= 0) return;
        for (int i = 0; i < Glints.Length; i++)
            Spark(p + Vector2.Scale(Glints[i], half), unit * (15 + i * 11 % 29) * tailLight, Ice);
    }

    //环形冲击波散去后，背光和扇形光线在装备下方缓慢明灭。
    private void Aura(Vector2 p, int index)
    {
        float t = Elapsed;
        if (t < EntryTime(index)) return;
        float power = SmoothStep(0, 1, (t - EntryTime(index)) / .26f);
        float peak = SmoothStep(0, 1, (t - 1.14f) / .50f) * SmoothStep(1, 0, (t - 1.66f) / .76f);
        float pulse = Sin(3.5f * t + index * 2f);
        Glow(p, 270 + peak * 142 + pulse * 12, Fade(new Color(.14f, .30f, 1), .87f * power));
        Glow(p, 171 + peak * 79, Fade(Blue, power));
        Glow(p, 109 + peak * 26, Fade(Ice, power * .82f));
        for (int i = 0; i < 12; i++)
        {
            float angle = i * PI / 6f + index + t * .24f;
            float radius = 270f + (i * 97 % 123) + peak * 205f;
            Ray(p, new Vector2(Cos(angle), Sin(angle)), radius, radius * .12f,
                Fade(i % 4 == 0 ? Gold : Ice, power * (.09f + .14f * peak)));
        }
        float ring = SmoothStep(0, 1, (t - 1.04f) / .10f) * SmoothStep(1, 0, (t - 1.48f) / .29f);
        if (ring > 0f)
            Ring(p, SmoothStep(75, 194, (t - 1.02f) / .34f), SmoothStep(26, 4, (t - 1.09f) / .25f), ring);
    }

    //依次点亮每件成品，再在统一的冲击帧露出图标，余下星光持续闪动。
    private void Reveal(Vector2 p, int index)
    {
        float t = Elapsed;
        float age = t - EntryTime(index);
        if (age <= 0) return;
        float flash = SmoothStep(0, 1, age / .11f) * SmoothStep(1, 0, (t - 1.15f) / .16f);
        if (flash > 0f)
        {
            float radius = 115f * flash;
            Glow(p, radius * 1.85f, Fade(Ice, flash));
            Radial(p, 0, radius, Fade(Color.white, flash), Fade(Color.white, flash * .7f));
        }
        if (t < 1.11f) return;
        for (int i = 0; i < 11; i++)
        {
            float phase = i * 4.37f + index * 1.3f;
            float life = (t - 1.11f) * (.72f + (i % 3) * .09f) + (i * 17 % 11) * .084f;
            float f = life - (int)life;
            float pulse = Sin(PI * f);
            float distance = 104f + (i * 41 % 117) + 17f * f;
            Vector2 offset = new(Cos(phase) * distance, Sin(phase) * distance + 65f * f);
            if (offset.y < -63 && Abs(offset.x) < 124) offset.y = -188f - f * 37f;
            var tint = (i + index) % 3 == 0 ? Gold : Color.white;
            Spark(p + offset, (12f + i * 7 % 23) * pulse * pulse, tint);
        }
    }

    //全屏光带压成一条细线，碎光沿水平方向飞散。
    private void Sweep()
    {
        float t = Elapsed;
        if (t <= 1.00f || t >= 1.76f) return;
        float pulse = SmoothStep(0, 1, (t - 1f) / .12f) * SmoothStep(1, 0, (t - 1.29f) / .32f);
        float half = SmoothStep(72f, 3f, (t - 1.06f) / .23f);
        Vector2 left = new(rectTransform.rect.xMin, 22), right = new(rectTransform.rect.xMax, 22);
        var core = Color.Lerp(Blue, Color.white, InverseLerp(1.02f, 1.13f, t));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 dir = Vector2.up * sign;
            Strip(left, right, dir * (half + 130f), Fade(Blue, pulse), Fade(Blue, 0));
            Strip(left, right, dir * (half + 44f), Fade(Ice, pulse), Fade(Ice, 0));
            Strip(left, right, dir * half, Fade(core, pulse), Fade(core, pulse));
        }
        float progress = InverseLerp(1.15f, 1.76f, t);
        float part = Sin(PI * progress);
        for (int i = 0; i < 39 && part > 0; i++)
        {
            float x = ((i * 413 % 1901) - 950) * (.51f + .76f * progress);
            Vector2 p = new(x, 22f + (i * 17 % 73 - 36) * (progress + .22f));
            Glow(p, 26 * part, Blue, 8);
            Strip(p + Vector2.left * 7f, p + Vector2.right * 7f, Vector2.up * (6 + i % 6), Fade(Ice, part), Fade(Color.white, part));
        }
    }

    //单位圆供光环和辉光共享，最后一点闭合到首点。
    private static Vector2[] CirclePoints()
    {
        var points = new Vector2[65];
        for (int i = 0; i < 64; i++) points[i] = new Vector2(Cos(i * PI / 32), Sin(i * PI / 32));
        points[64] = points[0];
        return points;
    }

    //渐变只改变透明度，保留边缘的亮色。
    private static Color Fade(Color c, float alpha) => new(c.r, c.g, c.b, c.a * alpha);

    //白色核心两侧各有一圈蓝色柔光。
    private void Ring(Vector2 p, float radius, float width, float alpha)
    {
        float inner = Max(0, radius - width);
        Radial(p, Max(0, inner - 42), inner, Fade(Blue, 0), Fade(Ice, .77f * alpha));
        Radial(p, inner, radius, Fade(Color.white, alpha), Fade(Color.white, alpha));
        Radial(p, radius, radius + 32, Fade(Ice, .68f * alpha), Fade(Blue, 0));
    }

    //小星芒只需要低分段的辉光。
    private void Glow(Vector2 p, float radius, Color tint, int step = 2) =>
        Radial(p, 0f, radius, tint, Fade(tint, 0), step);

    //沿内外半径插值，实心圆省略内侧的退化三角形。
    private void Radial(Vector2 p, float inner, float outer, Color inside, Color outside, int step = 1)
    {
        for (int i = 0; i < 64; i += step)
        {
            Vector2 a = Circle[i], b = Circle[i + step];
            Triangle(p + a * inner, p + a * outer, p + b * outer, inside, outside, outside);
            if (inner > 0f) Triangle(p + a * inner, p + b * outer, p + b * inner, inside, outside, inside);
        }
    }

    //用四对内凹三角形勾出细长的四角星。
    private void Spark(Vector2 p, float size, Color tint)
    {
        if (size < 1f) return;
        Glow(p, size * 2.15f, Fade(tint, .34f), 8);
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = Circle[16 * i], b = Circle[16 * (i + 1)];
            Vector2 middle = p + (a + b) * (.22f * size);
            Triangle(p, p + a * (i % 2 == 0 ? size * .72f : size), middle, Color.white, tint, tint);
            Triangle(p, middle, p + b * (i % 2 == 0 ? size : size * .72f), Color.white, tint, tint);
        }
    }

    //光线从亮端向远端衰减。
    private void Ray(Vector2 p, Vector2 dir, float length, float spread, Color tint)
    {
        Vector2 end = p + dir * length, side = new Vector2(-dir.y, dir.x) * spread;
        Triangle(p, end - side, end + side, tint, Fade(tint, 0), Fade(tint, 0));
    }

    //沿指定方向铺开矩形光带。
    private void Strip(Vector2 a, Vector2 b, Vector2 delta, Color near, Color far)
    {
        Triangle(a, b, b + delta, near, near, far);
        Triangle(a, b + delta, a + delta, near, far, far);
    }

    //颜色直接写入画布顶点。
    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        vertices.Add(new GuiVertex { position = a, color = ca });
        vertices.Add(new GuiVertex { position = b, color = cb });
        vertices.Add(new GuiVertex { position = c, color = cc });
    }
}
