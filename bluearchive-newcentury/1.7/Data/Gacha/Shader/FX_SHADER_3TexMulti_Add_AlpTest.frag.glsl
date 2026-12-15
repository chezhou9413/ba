#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _TEX1_ST;
    vec4 _TEX2_ST;
    vec4 _Color;
    float _Float0;
    float _RimUnitySrgb_TEX1;
    float _RimUnitySrgb_TEX2;
} material;
layout(set = 2, binding = 1) uniform sampler2D _TEX1;
layout(set = 2, binding = 2) uniform sampler2D _TEX2;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_TEXCOORD3;
layout(location = 1) in vec4 vs_COLOR0;
layout(location = 0) out vec4 SV_Target0;
vec4 u_xlat0;
vec4 u_xlat16_0;
bool u_xlatb0;
vec4 u_xlat1;
vec4 u_xlat16_1;
float u_xlat6;
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._TEX2_ST.zwxy.xy + material._TEX2_ST.zwxy.zw;
    u_xlat16_0 = baSample(texture(_TEX2, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_TEX2);
    u_xlat6 = u_xlat16_0.w * vs_COLOR0.w;
    u_xlat1.xy = vs_TEXCOORD3.xy * material._TEX1_ST.zwxy.xy + material._TEX1_ST.zwxy.zw;
    u_xlat16_1 = baSample(texture(_TEX1, vec2((u_xlat1.xy).x, 1.0-(u_xlat1.xy).y)), material._RimUnitySrgb_TEX1);
    u_xlat0.w = u_xlat6 * u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_0.xyz * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat0.xyz * vs_COLOR0.xyz;
    u_xlat1 = u_xlat0 * material._Color;
    u_xlat0.x = u_xlat0.w * material._Color.w + (-material._Float0);
    SV_Target0 = u_xlat1;
    u_xlatb0 = u_xlat0.x<0.0;
    if(u_xlatb0){discard;}
    return;
}
