#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _WorldSpaceCameraPos;
    vec4 _MxCharLightTone;
    vec4 _MxCharLightData;
    vec4 _Tint;
    vec4 _CodeAddColor;
    vec4 _CodeMultiplyColor;
    vec4 _CodeAddRimColor;
    float _ZCorrection;
    float _RimUnitySrgb_MainTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_TEXCOORD0;
layout(location = 1) in vec2 vs_TEXCOORD1;
layout(location = 0) out vec4 SV_TARGET0;
vec4 u_xlat16_0;
vec3 u_xlat16_1;
void main()
{
    u_xlat16_0 = baSample(texture(_MainTex, vec2((vs_TEXCOORD1.xy).x, 1.0-(vs_TEXCOORD1.xy).y), 0.0), material._RimUnitySrgb_MainTex);
    u_xlat16_1.xyz = u_xlat16_0.xyz * vs_TEXCOORD0.xyz;
    SV_TARGET0.w = u_xlat16_0.w;
    u_xlat16_1.xyz = u_xlat16_1.xyz * material._CodeMultiplyColor.xyz + material._CodeAddColor.xyz;
    SV_TARGET0.xyz = material._CodeAddRimColor.xyz * vec3(0.5, 0.5, 0.5) + u_xlat16_1.xyz;
    return;
}
