#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Color0;
    vec4 _Texture_ST;
    float _Float0;
    float _RimUnitySrgb_Texture;
    float _BASquareFade; // @default = 0.0
} material;
layout(set = 2, binding = 1) uniform sampler2D _Texture;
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
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._Texture_ST.zwxy.xy + material._Texture_ST.zwxy.zw;
    u_xlat16_0 = baSample(texture(_Texture, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_Texture);
    u_xlat0 = u_xlat16_0 * vs_COLOR0;
    u_xlat0 = u_xlat0 * material._Color0;
    u_xlat0.xyz = u_xlat0.xyz * vec3(material._Float0);
    SV_Target0 = u_xlat0;
    if (material._BASquareFade > 0.0)
    {
        vec2 edge = min(vs_TEXCOORD3.xy, 1.0 - vs_TEXCOORD3.xy);
        SV_Target0.a *= smoothstep(0.0, material._BASquareFade, min(edge.x, edge.y));
    }
    return;
}
