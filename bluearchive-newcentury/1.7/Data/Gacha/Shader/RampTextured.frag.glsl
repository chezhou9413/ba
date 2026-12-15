#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    float _FromHaloIndex;
    float _ToHaloIndex;
    float _BlendRatio;
    float _GlowStrength;
    float _RimUnitySrgb_MainTex;
    float _BAHalo2;
    float _BAHalo5;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_TEXCOORD0;
layout(location = 0) out vec4 SV_TARGET0;
vec4 u_xlat0;
vec3 u_xlat16_0;
vec3 u_xlat16_1;
vec3 u_xlat16_2;
void main()
{
    u_xlat0.xz = vs_TEXCOORD0.xx;
    u_xlat0.yw = vec2(material._FromHaloIndex, material._ToHaloIndex);
    u_xlat16_1.xyz = baSample(texture(_MainTex, vec2((u_xlat0.zw).x, 1.0-(u_xlat0.zw).y), 0.0), material._RimUnitySrgb_MainTex).xyz;
    u_xlat16_0.xyz = baSample(texture(_MainTex, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y), 0.0), material._RimUnitySrgb_MainTex).xyz;
    u_xlat16_2.xyz = (-u_xlat16_0.xyz) + u_xlat16_1.xyz;
    u_xlat16_2.xyz = vec3(material._BlendRatio) * u_xlat16_2.xyz + u_xlat16_0.xyz;
    SV_TARGET0.xyz = u_xlat16_2.xyz * vec3(vec3(material._GlowStrength, material._GlowStrength, material._GlowStrength));
    SV_TARGET0.w = 1.0;
    return;
}
