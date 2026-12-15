#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Texture_ST;
    vec4 _Color;
    float _Main_Texture_No;
    float _Custom_Data_Offset_Use;
    float _Multiply;
    float _RGBRGBA;
    float _RimUnitySrgb_Texture;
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
vec4 u_xlat0;
vec4 u_xlat1;
bvec2 u_xlatb1;
bool u_xlatb2;
vec2 u_xlat4;
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._Texture_ST.zwxy.xy + material._Texture_ST.zwxy.zw;
    u_xlat4.xy = u_xlat0.xy + vs_TEXCOORD4.xy;
    u_xlatb1.xy = notEqual(vec4(0.0, 0.0, 0.0, 0.0), vec4(material._Custom_Data_Offset_Use, material._Main_Texture_No, material._Custom_Data_Offset_Use, material._Custom_Data_Offset_Use)).xy;
    u_xlat0.xy = (u_xlatb1.x) ? u_xlat4.xy : u_xlat0.xy;
    u_xlat0 = baSample(texture(_Texture, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_Texture);
    u_xlat1.xyz = (u_xlatb1.y) ? vec3(1.0, 1.0, 1.0) : u_xlat0.xyz;
    u_xlat1.xyz = u_xlat1.xyz * material._Color.xyz;
    u_xlat1.xyz = u_xlat1.xyz * vs_COLOR0.xyz;
    u_xlat1.xyz = u_xlat1.xyz * vec3(vec3(material._Multiply, material._Multiply, material._Multiply));
    u_xlatb2 = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._RGBRGBA);
    u_xlat0.x = (u_xlatb2) ? u_xlat0.w : u_xlat0.x;
    u_xlat0.x = u_xlat0.x * vs_COLOR0.w;
    u_xlat1.w = u_xlat0.x * material._Multiply;
    u_xlat1.w = clamp(u_xlat1.w, 0.0, 1.0);
    SV_Target0 = u_xlat1;
    return;
}
