#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _MainTex_ST;
    vec4 _Color;
    float _RimUnitySrgb_MainTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_COLOR0;
layout(location = 1) in vec2 vs_TEXCOORD0;
layout(location = 0) out vec4 SV_TARGET0;
vec4 u_xlat16_0;
void main()
{
    u_xlat16_0 = baSample(texture(_MainTex, vec2((vs_TEXCOORD0.xy).x, 1.0-(vs_TEXCOORD0.xy).y), 0.0), material._RimUnitySrgb_MainTex);
    SV_TARGET0 = u_xlat16_0 * vs_COLOR0;
    return;
}
