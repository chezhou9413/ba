#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Texture_ST;
    vec4 _Color;
    float _Custom_Data_Offset_Use;
    float _RimUnitySrgb_Texture;
    float _BASquareFade; // @default = 0.0
    float _BAEdgeFade; // @default = 0.0
} material;
layout(set = 2, binding = 1) uniform sampler2D _Texture;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_TEXCOORD3;
layout(location = 1) in vec4 vs_TEXCOORD4;
layout(location = 2) in vec4 vs_COLOR0;
layout(location = 0) out vec4 SV_Target0;
vec3 u_xlat0;
vec4 u_xlat16_0;
bool u_xlatb0;
vec2 u_xlat1;
vec2 u_xlat2;
void main()
{
    u_xlatb0 = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._Custom_Data_Offset_Use);
    u_xlat2.xy = vs_TEXCOORD3.xy * material._Texture_ST.zwxy.xy + material._Texture_ST.zwxy.zw;
    u_xlat1.xy = u_xlat2.xy + vs_TEXCOORD4.xy;
    u_xlat0.xy = (bool(u_xlatb0)) ? u_xlat1.xy : u_xlat2.xy;
    u_xlat16_0 = baSample(texture(_Texture, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_Texture);
    u_xlat0.xyz = u_xlat16_0.xyz * vs_COLOR0.xyz;
    u_xlat0.xyz = u_xlat0.xyz * material._Color.xyz;
    u_xlat0.xyz = u_xlat0.xyz * vs_COLOR0.www;
    u_xlat0.xyz = u_xlat16_0.www * u_xlat0.xyz;
    SV_Target0.xyz = u_xlat0.xyz;
    SV_Target0.w = 1.0;
    if (material._BASquareFade > 0.0)
    {
        vec2 edge = min(vs_TEXCOORD3.xy, 1.0 - vs_TEXCOORD3.xy);
        SV_Target0.rgb *= smoothstep(0.0, material._BASquareFade, min(edge.x, edge.y));
    }
    if (material._BAEdgeFade > 0.0)
    {
        float edge = min(vs_TEXCOORD3.x, 1.0 - vs_TEXCOORD3.x);
        SV_Target0 *= smoothstep(0.0, material._BAEdgeFade, edge);
    }
    return;
}
