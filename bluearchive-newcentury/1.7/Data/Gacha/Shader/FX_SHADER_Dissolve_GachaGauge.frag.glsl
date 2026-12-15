#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _WorldSpaceCameraPos;
    vec4 unity_OrthoParams;
    vec4 Color_D20A2F66;
    float Vector1_F39FD680;
    float _RimUnitySrgbTexture2D_59799BE;
    float _RimUnitySrgbTexture2D_AD649FB;
} material;
layout(set = 2, binding = 1) uniform sampler2D Texture2D_59799BE;
layout(set = 2, binding = 2) uniform sampler2D Texture2D_AD649FB;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_INTERP0;
layout(location = 0) out vec4 SV_TARGET0;
vec4 u_xlat16_0;
float u_xlat1;
vec3 u_xlat16_1;
bool u_xlatb1;
void main()
{
    u_xlat16_0.w = baSample(texture(Texture2D_AD649FB, vec2((vs_INTERP0.xy).x, 1.0-(vs_INTERP0.xy).y), 0.0), material._RimUnitySrgbTexture2D_AD649FB).w;
    u_xlat1 = u_xlat16_0.w + (-material.Vector1_F39FD680);
    u_xlatb1 = u_xlat1<0.0;
    if(u_xlatb1){discard;}
    u_xlat16_1.xyz = baSample(texture(Texture2D_59799BE, vec2((vs_INTERP0.xy).x, 1.0-(vs_INTERP0.xy).y), 0.0), material._RimUnitySrgbTexture2D_59799BE).xyz;
    u_xlat16_0.xyz = u_xlat16_1.xyz * material.Color_D20A2F66.xyz;
    SV_TARGET0 = u_xlat16_0;
    return;
}
