#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Color0;
    vec4 _MainTex_ST;
    vec4 _SubTex_ST;
    float _RimUnitySrgb_MainTex;
    float _RimUnitySrgb_SubTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _SubTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_TEXCOORD3;
layout(location = 0) out vec4 SV_Target0;
vec4 u_xlat0;
float u_xlat16_0;
vec4 u_xlat16_1;
vec2 u_xlat2;
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._SubTex_ST.zwxy.xy + material._SubTex_ST.zwxy.zw;
    u_xlat16_0 = baSample(texture(_SubTex, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_SubTex).w;
    u_xlat2.xy = vs_TEXCOORD3.xy * material._MainTex_ST.zwxy.xy + material._MainTex_ST.zwxy.zw;
    u_xlat16_1 = baSample(texture(_MainTex, vec2((u_xlat2.xy).x, 1.0-(u_xlat2.xy).y)), material._RimUnitySrgb_MainTex);
    u_xlat0.w = (-u_xlat16_0) + u_xlat16_1.w;
    u_xlat0.xyz = u_xlat16_1.xyz * material._Color0.xyz;
    SV_Target0 = u_xlat0;
    return;
}
