#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _WorldSpaceCameraPos;
    vec4 unity_OrthoParams;
    vec4 _Tint;
    vec4 Maintex_Tilling;
    vec4 Maintex_Offset;
    vec4 Mask_Tilling;
    vec4 Mask_Offset;
    float _RimUnitySrgbMaintex;
    float _RimUnitySrgbMask;
} material;
layout(set = 2, binding = 1) uniform sampler2D Maintex;
layout(set = 2, binding = 2) uniform sampler2D Mask;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_INTERP0;
layout(location = 0) out vec4 SV_TARGET0;
vec4 u_xlat0;
float u_xlat16_0;
float u_xlat1;
bool u_xlatb1;
vec2 u_xlat2;
float u_xlat16_2;
void main()
{
    u_xlat0.xy = vs_INTERP0.xy * material.Maintex_Tilling.xy + vec2(material.Maintex_Offset.x, material.Maintex_Offset.y);
    u_xlat16_0 = baSample(texture(Maintex, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y), 0.0), material._RimUnitySrgbMaintex).x;
    u_xlat2.xy = vs_INTERP0.xy * material.Mask_Tilling.xy + vec2(material.Mask_Offset.x, material.Mask_Offset.y);
    u_xlat16_2 = baSample(texture(Mask, vec2((u_xlat2.xy).x, 1.0-(u_xlat2.xy).y), 0.0), material._RimUnitySrgbMask).x;
    u_xlat0.w = (-u_xlat16_2) + u_xlat16_0;
    u_xlat1 = u_xlat0.w + -0.5;
    u_xlatb1 = u_xlat1<0.0;
    if(u_xlatb1){discard;}
    u_xlat0.xyz = material._Tint.xyz;
    SV_TARGET0 = u_xlat0;
    return;
}
