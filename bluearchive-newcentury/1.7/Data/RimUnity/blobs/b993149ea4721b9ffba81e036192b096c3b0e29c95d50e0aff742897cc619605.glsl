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
    float _Custom_Data_Main_Offset_Use; // @default = 0
    float _Custom_Data_Mask_Offset_Use; // @default = 0
    float _Main_Speed_X; // @default = 0
    float _Main_Speed_Y; // @default = 0
    float _Mask_Speed_X; // @default = 0
    float _Mask_Speed_Y; // @default = 0
    float _Multiply; // @default = 1
    float _RGBRGBA; // @default = 0
    float _RimGlow; // @default = 0
    float _RimStart; // @default = 0
    float _Step_Custom_DataVertex_color_Use; // @default = 0
    float _Step_Power; // @default = 0
    float _Step_Scroll_Use; // @default = 0
    vec4 _Tex_Main_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Mask_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Time;
    float _Vertex_Alpha_Use; // @default = 0
};


#line 77
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _Custom_Data_Main_Offset_Use; // @default = 0
    float _Custom_Data_Mask_Offset_Use; // @default = 0
    float _Main_Speed_X; // @default = 0
    float _Main_Speed_Y; // @default = 0
    float _Mask_Speed_X; // @default = 0
    float _Mask_Speed_Y; // @default = 0
    float _Multiply; // @default = 1
    float _RGBRGBA; // @default = 0
    float _RimGlow; // @default = 0
    float _RimStart; // @default = 0
    float _Step_Custom_DataVertex_color_Use; // @default = 0
    float _Step_Power; // @default = 0
    float _Step_Scroll_Use; // @default = 0
    vec4 _Tex_Main_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Mask_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Time;
    float _Vertex_Alpha_Use; // @default = 0

    float _UiMaskCount; // @default = 0.0
    float _UiRectMaskCount; // @default = 0.0
}RU_Material_0;

#line 108
layout(binding = 3, set = 2)
uniform sampler2D _Tex_Mask; // @default = white


#line 110



#line 97
layout(binding = 1, set = 2)
uniform sampler2D _Tex_Main; // @default = white


#line 99



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 112 0
vec4 RU_tex2D_Tex_Mask_0(vec2 uv_0)
{

#line 112
    return (texture(_Tex_Mask, (vec2(uv_0.x, 1.0 - uv_0.y))));
}


#line 101
vec4 RU_tex2D_Tex_Main_0(vec2 uv_1)
{

#line 101
    return (texture(_Tex_Main, (vec2(uv_1.x, 1.0 - uv_1.y))));
}


#line 101
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 101
layout(location = 2) in vec4 i_color_0; // @vertex Color optional


#line 101
layout(location = 1) in vec4 i_uv0_0; // @vertex TexCoord0 optional


#line 101
layout(location = 5) in vec4 i_uv1_0; // @vertex TexCoord1 optional


#line 101
layout(location = 6) in vec4 i_uv2_0; // @vertex TexCoord2 optional


#line 120
void ruUiOriginalMain()
{

#line 120
    vec2 maskUV_0 = i_uv0_0.xy * RU_Material_0._Tex_Mask_ST.zwxy.xy + RU_Material_0._Tex_Mask_ST.zwxy.zw + RU_Material_0._Time.y * vec2(RU_Material_0._Mask_Speed_X, RU_Material_0._Mask_Speed_Y);

#line 120
    vec2 maskUV_1;

#line 120
    if((RU_Material_0._Custom_Data_Mask_Offset_Use) != 0.0)
    {

#line 120
        maskUV_1 = maskUV_0 + i_uv2_0.xy;

#line 120
    }
    else
    {

#line 120
        maskUV_1 = maskUV_0;

#line 120
    }

#line 120
    float cut_0;

#line 120
    if((RU_Material_0._Step_Custom_DataVertex_color_Use) != 0.0)
    {

#line 120
        cut_0 = 1.0 - i_color_0.w;

#line 120
    }
    else
    {

#line 120
        cut_0 = i_uv1_0.x;

#line 120
    }

#line 120
    float threshold_0;

#line 120
    if((RU_Material_0._Step_Scroll_Use) != 0.0)
    {

#line 120
        threshold_0 = cut_0;

#line 120
    }
    else
    {

#line 120
        threshold_0 = RU_Material_0._Step_Power;

#line 120
    }

#line 120
    float field_0 = RU_tex2D_Tex_Mask_0(maskUV_1).x;

#line 120
    float strength_0;

#line 120
    if((RU_Material_0._RimStart) > 0.0)
    {

#line 120
        float progress_0 = saturate_0(threshold_0);

#line 120
        float edge_0 = mix(RU_Material_0._RimStart, 0.99699997901916504, progress_0);

#line 120
        float _S1 = max((fwidth((field_0))) * 1.79999995231628418, 0.01999999955296516);

#line 120
        float rim_0 = RU_CompatSmoothstep(edge_0 - _S1, edge_0 + _S1, field_0);

#line 120
        float halo_0 = RU_Material_0._RimGlow * RU_CompatSmoothstep(edge_0 - 0.28999999165534973, edge_0, field_0);

#line 120
        vec3 color_0 = i_color_0.xyz * RU_Material_0._Color.xyz;

#line 120
        float _S2 = max(color_0.x, max(color_0.y, color_0.z));

#line 120
        vec3 hue_0 = color_0 / max(_S2, 0.00100000004749745);

#line 120
        float strength_1 = saturate_0((1.0 - progress_0) * 5.5) * saturate_0(_S2 * 1.60000002384185791);

#line 120
        if((RU_Material_0._RimStart) > 0.89999997615814209)
        {

#line 120
            strength_0 = strength_1 * mix(1.0, 0.23000000417232513 + 0.54000002145767212 * RU_CompatSmoothstep(0.17000000178813934, 0.73000001907348633, 0.51999998092651367 + 0.47999998927116394 * cos(i_uv0_0.x * 6.28319978713989258 + 0.81999999284744263)), RU_CompatSmoothstep(0.46000000834465027, 0.86000001430511475, progress_0));

#line 120
        }
        else
        {

#line 120
            strength_0 = strength_1;

#line 120
        }

#line 120
        float front_0 = rim_0 * 0.95999997854232788 * strength_0;

#line 120
        float inner_0 = halo_0 * strength_0 * (1.0 - front_0);

#line 120
        const vec3 _S3 = vec3(1.0, 1.0, 1.0);

#line 120
        entryPointParam_frag_0 = vec4(mix(hue_0, _S3, vec3(0.87999999523162842)) * (front_0 * 1.08000004291534424) + mix(hue_0, _S3, vec3(0.34000000357627869)) * inner_0, front_0 + inner_0 * 0.8399999737739563);

#line 120
        return;
    }

#line 120
    float mask_0 = step(threshold_0, field_0);

#line 120
    vec2 mainUV_0 = i_uv0_0.xy * RU_Material_0._Tex_Main_ST.zwxy.xy + RU_Material_0._Tex_Main_ST.zwxy.zw + RU_Material_0._Time.y * vec2(RU_Material_0._Main_Speed_X, RU_Material_0._Main_Speed_Y);

#line 120
    vec2 mainUV_1;

#line 120
    if((RU_Material_0._Custom_Data_Main_Offset_Use) != 0.0)
    {

#line 120
        mainUV_1 = mainUV_0 + i_uv1_0.zw;

#line 120
    }
    else
    {

#line 120
        mainUV_1 = mainUV_0;

#line 120
    }

#line 120
    vec4 pixel_0 = RU_tex2D_Tex_Main_0(mainUV_1);

#line 120
    if((RU_Material_0._RGBRGBA) != 0.0)
    {

#line 120
        strength_0 = pixel_0.w;

#line 120
    }
    else
    {

#line 120
        strength_0 = pixel_0.x;

#line 120
    }

#line 120
    float alpha_0;

#line 120
    if((RU_Material_0._Vertex_Alpha_Use) != 0.0)
    {

#line 120
        alpha_0 = 1.0;

#line 120
    }
    else
    {

#line 120
        alpha_0 = i_color_0.w;

#line 120
    }

#line 120
    entryPointParam_frag_0 = vec4(pixel_0.xyz * i_color_0.xyz * RU_Material_0._Color.xyz * mask_0 * strength_0 * RU_Material_0._Multiply, saturate_0(alpha_0 * mask_0 * RU_Material_0._Color.w * strength_0 * RU_Material_0._Multiply));

#line 120
    return;
}


// @rimunity-host-matrices 1

layout(std430, set = 2, binding = 4) readonly buffer _UiMasks { vec4 rows[]; } masks;
layout(set = 2, binding = 5) uniform sampler2D _UiMaskAtlas;
layout(std430, set = 2, binding = 6) readonly buffer _UiMaskRegions { vec4 rows[]; } regions;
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
layout(std430, set = 2, binding = 7) readonly buffer _UiRectMasks { vec4 rows[]; } rectangles;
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
