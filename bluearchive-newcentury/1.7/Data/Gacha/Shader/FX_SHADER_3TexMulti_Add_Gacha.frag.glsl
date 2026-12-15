#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _TEX1_ST;
    vec4 _TEX2_ST;
    vec4 _Color;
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
vec3 u_xlat0;
vec3 u_xlat16_0;
vec2 u_xlat1;
vec3 u_xlat16_1;
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._TEX1_ST.zwxy.xy + material._TEX1_ST.zwxy.zw;
    u_xlat16_0.xyz = baSample(texture(_TEX1, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_TEX1).xyz;
    u_xlat1.xy = vs_TEXCOORD3.xy * material._TEX2_ST.zwxy.xy + material._TEX2_ST.zwxy.zw;
    u_xlat16_1.xyz = baSample(texture(_TEX2, vec2((u_xlat1.xy).x, 1.0-(u_xlat1.xy).y)), material._RimUnitySrgb_TEX2).xyz;
    u_xlat0.xyz = u_xlat16_0.xyz * u_xlat16_1.xyz;
    u_xlat0.xyz = u_xlat0.xyz * vs_COLOR0.xyz;
    u_xlat0.xyz = u_xlat0.xyz * material._Color.xyz;
    SV_Target0.xyz = u_xlat0.xyz;
    SV_Target0.w = 1.0;
    return;
}
