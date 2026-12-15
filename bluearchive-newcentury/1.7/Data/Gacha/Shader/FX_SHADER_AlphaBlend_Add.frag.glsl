#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Color;
    vec4 _Texture_ST;
    float _Multiply;
    float _RGBRGBA;
    float _Custom_Data_Offset_Use;
    float _Main_Texture_No;
    float _RimUnitySrgb_Texture;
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
layout(location = 1) in vec4 vs_COLOR0;
layout(location = 0) out vec4 SV_Target0;
vec4 u_xlat0;
vec3 u_xlat1;
bvec2 u_xlatb1;
vec4 u_xlat2;
vec2 u_xlat6;
float u_xlat9;
bool u_xlatb9;
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._Texture_ST.zwxy.xy + material._Texture_ST.zwxy.zw;
    u_xlat6.xy = u_xlat0.xy + vs_TEXCOORD3.zw;
    u_xlatb1.xy = notEqual(vec4(0.0, 0.0, 0.0, 0.0), vec4(material._Custom_Data_Offset_Use, material._RGBRGBA, material._Custom_Data_Offset_Use, material._Custom_Data_Offset_Use)).xy;
    u_xlat0.xy = (u_xlatb1.x) ? u_xlat6.xy : u_xlat0.xy;
    u_xlat0 = baSample(texture(_Texture, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_Texture);
    u_xlat9 = (u_xlatb1.y) ? u_xlat0.w : u_xlat0.x;
    u_xlat1.xyz = material._Color.xyz * vec3(vec3(material._Multiply, material._Multiply, material._Multiply));
    u_xlat1.xyz = vec3(u_xlat9) * u_xlat1.xyz;
    u_xlat9 = u_xlat9 * vs_COLOR0.w;
    u_xlat9 = u_xlat9 * material._Color.w;
    u_xlat2.w = u_xlat9 * material._Multiply;
    u_xlat2.w = clamp(u_xlat2.w, 0.0, 1.0);
    u_xlatb9 = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._Main_Texture_No);
    u_xlat0.xyz = (bool(u_xlatb9)) ? vec3(1.0, 1.0, 1.0) : u_xlat0.xyz;
    u_xlat0.xyz = u_xlat0.xyz * vs_COLOR0.xyz;
    u_xlat2.xyz = u_xlat0.xyz * u_xlat1.xyz;
    SV_Target0 = u_xlat2;
    SV_Target0.rgb *= vs_COLOR0.a * material._Color.a;
    if (material._BAEdgeFade > 0.0)
    {
        float edge = min(vs_TEXCOORD3.y, 1.0 - vs_TEXCOORD3.y);
        SV_Target0 *= smoothstep(0.0, material._BAEdgeFade, edge);
    }
    return;
}
