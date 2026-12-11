#version 450
float RU_CompatSmoothstep(float low, float high, float x) {
    if (low == high) return step(low, x);
    float t = clamp((x - low) / (high - low), 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
vec2 RU_CompatSmoothstep(vec2 low, vec2 high, vec2 x) {
    return vec2(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y));
}
vec2 RU_CompatSmoothstep(float low, float high, vec2 x) { return RU_CompatSmoothstep(vec2(low), vec2(high), x); }
vec3 RU_CompatSmoothstep(vec3 low, vec3 high, vec3 x) {
    return vec3(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z));
}
vec3 RU_CompatSmoothstep(float low, float high, vec3 x) { return RU_CompatSmoothstep(vec3(low), vec3(high), x); }
vec4 RU_CompatSmoothstep(vec4 low, vec4 high, vec4 x) {
    return vec4(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z), RU_CompatSmoothstep(low.w, high.w, x.w));
}
vec4 RU_CompatSmoothstep(float low, float high, vec4 x) { return RU_CompatSmoothstep(vec4(low), vec4(high), x); }


#line 57 0
struct RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _Custom_Data_Distort_Power_Use; // @default = 0
    float _Custom_Data_MainMask_Offset_Use; // @default = 0
    float _Dis_Speed_X; // @default = 0
    float _Dis_Speed_Y; // @default = 0
    float _Distortion_Power_X; // @default = 0
    float _Distortion_Power_Y; // @default = 0
    float _Main_Distortion_Use; // @default = 0
    float _Main_Speed_X; // @default = 0
    float _Main_Speed_Y; // @default = 0
    float _Mask_Distortion_Use; // @default = 0
    float _Mask_Speed_X; // @default = 0
    float _Mask_Speed_Y; // @default = 0
    float _Multiply; // @default = 1
    float _RGBRGBA; // @default = 0
    vec4 _Tex_Distort_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Main_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Mask_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Time;
};


#line 78
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _Custom_Data_Distort_Power_Use; // @default = 0
    float _Custom_Data_MainMask_Offset_Use; // @default = 0
    float _Dis_Speed_X; // @default = 0
    float _Dis_Speed_Y; // @default = 0
    float _Distortion_Power_X; // @default = 0
    float _Distortion_Power_Y; // @default = 0
    float _Main_Distortion_Use; // @default = 0
    float _Main_Speed_X; // @default = 0
    float _Main_Speed_Y; // @default = 0
    float _Mask_Distortion_Use; // @default = 0
    float _Mask_Speed_X; // @default = 0
    float _Mask_Speed_Y; // @default = 0
    float _Multiply; // @default = 1
    float _RGBRGBA; // @default = 0
    vec4 _Tex_Distort_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Main_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Mask_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Time;

    float _UiMaskCount; // @default = 0.0
    float _UiRectMaskCount; // @default = 0.0
}RU_Material_0;

#line 99
layout(binding = 1, set = 2)
uniform sampler2D _Tex_Distort; // @default = white


#line 101



#line 110
layout(binding = 3, set = 2)
uniform sampler2D _Tex_Main; // @default = white


#line 112



#line 121
layout(binding = 5, set = 2)
uniform sampler2D _Tex_Mask; // @default = white


#line 123



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 103 0
vec4 RU_tex2D_Tex_Distort_0(vec2 uv_0)
{

#line 103
    return (texture(_Tex_Distort, (vec2(uv_0.x, 1.0 - uv_0.y))));
}


#line 114
vec4 RU_tex2D_Tex_Main_0(vec2 uv_1)
{

#line 114
    return (texture(_Tex_Main, (vec2(uv_1.x, 1.0 - uv_1.y))));
}


#line 125
vec4 RU_tex2D_Tex_Mask_0(vec2 uv_2)
{

#line 125
    return (texture(_Tex_Mask, (vec2(uv_2.x, 1.0 - uv_2.y))));
}


#line 125
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 125
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 125
layout(location = 1) in vec4 i_uv0_0; // @vertex TexCoord0 optional


#line 125
layout(location = 5) in vec4 i_uv1_0; // @vertex TexCoord1 optional


#line 125
layout(location = 6) in vec4 i_uv2_0; // @vertex TexCoord2 optional


#line 133
void ruUiOriginalMain()
{

#line 133
    vec2 noiseUV_0 = i_uv0_0.xy * RU_Material_0._Tex_Distort_ST.zwxy.xy + RU_Material_0._Tex_Distort_ST.zwxy.zw + RU_Material_0._Time.y * vec2(RU_Material_0._Dis_Speed_X, RU_Material_0._Dis_Speed_Y);

#line 133
    vec2 power_0 = vec2(RU_Material_0._Distortion_Power_X, RU_Material_0._Distortion_Power_Y);

#line 133
    vec2 power_1;

#line 133
    if((RU_Material_0._Custom_Data_Distort_Power_Use) != 0.0)
    {

#line 133
        power_1 = power_0 + i_uv2_0.xy;

#line 133
    }
    else
    {

#line 133
        power_1 = power_0;

#line 133
    }

#line 133
    vec2 distortion_0 = RU_tex2D_Tex_Distort_0(noiseUV_0).xy * power_1;

#line 133
    vec4 offset_0;

#line 133
    if((RU_Material_0._Custom_Data_MainMask_Offset_Use) != 0.0)
    {

#line 133
        offset_0 = i_uv1_0;

#line 133
    }
    else
    {

#line 133
        offset_0 = vec4(0.0, 0.0, 0.0, 0.0);

#line 133
    }

#line 133
    vec2 mainUV_0 = i_uv0_0.xy * RU_Material_0._Tex_Main_ST.zwxy.xy + RU_Material_0._Tex_Main_ST.zwxy.zw + offset_0.xy + RU_Material_0._Time.y * vec2(RU_Material_0._Main_Speed_X, RU_Material_0._Main_Speed_Y);

#line 133
    vec2 maskUV_0 = i_uv0_0.xy * RU_Material_0._Tex_Mask_ST.zwxy.xy + RU_Material_0._Tex_Mask_ST.zwxy.zw + offset_0.zw + RU_Material_0._Time.y * vec2(RU_Material_0._Mask_Speed_X, RU_Material_0._Mask_Speed_Y);

#line 133
    vec2 mainUV_1;

#line 133
    if((RU_Material_0._Main_Distortion_Use) != 0.0)
    {

#line 133
        mainUV_1 = mainUV_0 + distortion_0;

#line 133
    }
    else
    {

#line 133
        mainUV_1 = mainUV_0;

#line 133
    }

#line 133
    vec2 maskUV_1;

#line 133
    if((RU_Material_0._Mask_Distortion_Use) != 0.0)
    {

#line 133
        maskUV_1 = maskUV_0 + distortion_0;

#line 133
    }
    else
    {

#line 133
        maskUV_1 = maskUV_0;

#line 133
    }

#line 133
    vec4 pixel_0 = RU_tex2D_Tex_Main_0(mainUV_1);

#line 133
    float mask_0 = RU_tex2D_Tex_Mask_0(maskUV_1).x;

#line 133
    float channel_0;

#line 133
    if((RU_Material_0._RGBRGBA) != 0.0)
    {

#line 133
        channel_0 = pixel_0.w;

#line 133
    }
    else
    {

#line 133
        channel_0 = pixel_0.x;

#line 133
    }

#line 133
    float side_0 = abs(2.0 * i_uv0_0.y - 1.0);

#line 133
    float core_0 = (exp2((-6.19999980926513672 * side_0 * side_0)));

#line 133
    vec3 radiance_0 = pixel_0.xyz * i_color_0.xyz * RU_Material_0._Color.xyz * RU_Material_0._Multiply;

#line 133
    float _S1 = max(radiance_0.x, max(radiance_0.y, radiance_0.z));

#line 133
    vec3 hue_0 = radiance_0 / max(_S1, 0.00100000004749745);

#line 133
    float surface_0 = saturate_0(mask_0 * channel_0 * pixel_0.w);

#line 133
    float coverage_0 = (exp2((-2.15000009536743164 * side_0 * side_0))) * (1.0 - RU_CompatSmoothstep(0.77999997138977051, 1.0, side_0)) * surface_0 * (1.0 - (exp2((- _S1))));

#line 133
    const vec3 _S2 = vec3(1.0, 1.0, 1.0);

#line 133
    float alpha_0 = coverage_0 * mix(0.56999999284744263, 0.95999997854232788, saturate_0(i_color_0.w * RU_Material_0._Color.w));

#line 133
    entryPointParam_frag_0 = vec4(mix(hue_0, _S2, vec3(core_0 * surface_0 * 0.69999998807907104)) * alpha_0 + mix(hue_0, _S2, vec3(core_0 * 0.44999998807907104)) * (coverage_0 * 0.43000000715255737), alpha_0);

#line 133
    return;
}


// @rimunity-host-matrices 1

layout(std430, set = 2, binding = 6) readonly buffer _UiMasks { vec4 rows[]; } masks;
layout(set = 2, binding = 7) uniform sampler2D _UiMaskAtlas;
layout(std430, set = 2, binding = 8) readonly buffer _UiMaskRegions { vec4 rows[]; } regions;
//图集内按原图的环绕和过滤规则取样，避免相邻区域串色。
ivec2 maskTexel(ivec2 p, ivec2 size, int wrap)
{
    if (wrap == 0) return (p % size + size) % size;
    if (wrap == 2) { p = (p % (size * 2) + size * 2) % (size * 2); return min(p, size * 2 - 1 - p); }
    if (wrap == 3) p = max(p, -p - 1);
    return clamp(p, ivec2(0), size - 1);
}
float maskAlpha(int i, vec2 uv)
{
    ivec4 r = ivec4(regions.rows[i * 2]);
    vec4 options = regions.rows[i * 2 + 1];
    int wrap = int(options.y);
    vec2 p = uv * vec2(r.zw) - 0.5;
    if (options.x < 0.5) return texelFetch(_UiMaskAtlas, r.xy + maskTexel(ivec2(floor(p + 0.5)), r.zw, wrap), 0).a;
    ivec2 b = ivec2(floor(p)); vec2 f = fract(p);
    float a = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b, r.zw, wrap), 0).a;
    float c = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b + ivec2(1, 0), r.zw, wrap), 0).a;
    float d = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b + ivec2(0, 1), r.zw, wrap), 0).a;
    float e = texelFetch(_UiMaskAtlas, r.xy + maskTexel(b + ivec2(1, 1), r.zw, wrap), 0).a;
    return mix(mix(a, c, f.x), mix(d, e, f.x), f.y);
}
//GUI 没有 Stencil 附件，按每层 Mask 的字形透明覆盖率裁切。
float slicedCoordinate(float p, float first, float last, float uvFirst, float uvLast)
{
    if (p < first) return p / max(first, 0.000001) * uvFirst;
    if (p > 1.0 - last) return 1.0 - (1.0 - p) / max(last, 0.000001) * uvLast;
    return uvFirst + (p - first) / max(1.0 - first - last, 0.000001) * (1.0 - uvFirst - uvLast);
}
void applyUiMasks()
{
    for (int i = 0; i < int(RU_Material_0._UiMaskCount); ++i)
    {
        vec3 p = vec3(gl_FragCoord.xy, 1.0);
        vec2 q = vec2(dot(masks.rows[i * 7].xyz, p), dot(masks.rows[i * 7 + 1].xyz, p)) / dot(masks.rows[i * 7 + 2].xyz, p);
        if (q.x < 0.0 || q.y < 0.0 || q.x > 1.0 || q.y > 1.0) discard;
        vec4 d = masks.rows[i * 7 + 4], b = masks.rows[i * 7 + 5];
        vec4 options = masks.rows[i * 7 + 6];
        if (options.x > 0.5)
        {
            if (options.y < 0.5 && q.x > d.x && q.x < 1.0 - d.z && q.y > d.y && q.y < 1.0 - d.w) discard;
            q.x = slicedCoordinate(q.x, d.x, d.z, b.x, b.z);
            q.y = slicedCoordinate(q.y, d.y, d.w, b.y, b.w);
        }
        vec4 r = masks.rows[i * 7 + 3];
        vec2 t = q * r.zw + r.xy; t.y = 1.0 - t.y;
        float a = maskAlpha(i, t);
        if (a < 0.001) discard;
    }
}
//矩形裁切和羽化使用与 Mask 相同的屏幕到局部投影约定。
layout(std430, set = 2, binding = 9) readonly buffer _UiRectMasks { vec4 rows[]; } rectangles;
float rectCoverage()
{
    float coverage = 1.0;
    for (int i = 0; i < int(RU_Material_0._UiRectMaskCount); ++i)
    {
        vec3 p = vec3(gl_FragCoord.xy, 1.0);
        vec2 q = vec2(dot(rectangles.rows[i * 4].xyz, p), dot(rectangles.rows[i * 4 + 1].xyz, p)) / dot(rectangles.rows[i * 4 + 2].xyz, p);
        if (q.x < 0.0 || q.y < 0.0 || q.x > 1.0 || q.y > 1.0) discard;
        vec2 edge = min(q, 1.0 - q);
        vec2 softness = rectangles.rows[i * 4 + 3].xy;
        vec2 alpha = clamp(edge / max(softness, vec2(0.000001)), 0.0, 1.0);
        coverage *= alpha.x * alpha.y;
    }
    return coverage;
}

void main() { applyUiMasks(); ruUiOriginalMain(); entryPointParam_frag_0.a *= rectCoverage(); }
