#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _WorldSpaceCameraPos;
    vec4 unity_OrthoParams;
    vec4 Color_D20A2F66;
    vec4 Vector2_238296F2;
    vec4 Vector2_19C008D3;
    vec4 Vector2_3E57B019;
    vec4 Vector2_32EDBDC4;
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
vec4 u_xlat0;
float u_xlat16_0;
float u_xlat1;
bool u_xlatb1;
vec2 u_xlat2;
float u_xlat16_2;
void main()
{
    u_xlat0.xy = vs_INTERP0.xy * material.Vector2_238296F2.xy + vec2(material.Vector2_19C008D3.x, material.Vector2_19C008D3.y);
    u_xlat16_0 = baSample(texture(Texture2D_59799BE, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y), 0.0), material._RimUnitySrgbTexture2D_59799BE).x;
    u_xlat2.xy = vs_INTERP0.xy * material.Vector2_3E57B019.xy + vec2(material.Vector2_32EDBDC4.x, material.Vector2_32EDBDC4.y);
    u_xlat16_2 = baSample(texture(Texture2D_AD649FB, vec2((u_xlat2.xy).x, 1.0-(u_xlat2.xy).y), 0.0), material._RimUnitySrgbTexture2D_AD649FB).x;
    u_xlat0.w = (-u_xlat16_2) + u_xlat16_0;
    u_xlat1 = u_xlat0.w + -0.5;
    u_xlatb1 = u_xlat1<0.0;
    if(u_xlatb1){discard;}
    u_xlat0.xyz = material.Color_D20A2F66.xyz;
    SV_TARGET0 = u_xlat0;
    return;
}
