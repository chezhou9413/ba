#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Time;
    vec4 _Color;
    vec4 _Tex_Main_ST;
    vec4 _Tex_Mask_ST;
    float _Multiply;
    float _Custom_Data_Mask_Offset_Use;
    float _Mask_Speed_Y;
    float _Mask_Speed_X;
    float _Step_Custom_DataVertex_color_Use;
    float _Step_Power;
    float _Step_Scroll_Use;
    float _Custom_Data_Main_Offset_Use;
    float _Main_Speed_Y;
    float _Main_Speed_X;
    float _RGBRGBA;
    float _Vertex_Alpha_Use;
    float _RimUnitySrgb_Tex_Main;
    float _RimUnitySrgb_Tex_Mask;
} material;
layout(set = 2, binding = 1) uniform sampler2D _Tex_Main;
layout(set = 2, binding = 2) uniform sampler2D _Tex_Mask;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec4 vs_TEXCOORD3;
layout(location = 1) in vec4 vs_TEXCOORD4;
layout(location = 2) in vec4 vs_COLOR0;
layout(location = 3) in vec4 vs_TEXCOORD5;
layout(location = 0) out vec4 SV_Target0;
vec2 u_xlat0;
bool u_xlatb0;
vec2 u_xlat1;
vec4 u_xlat16_1;
vec4 u_xlat2;
vec3 u_xlat3;
bool u_xlatb3;
bool u_xlatb4;
vec2 u_xlat6;
bvec2 u_xlatb6;
bool u_xlatb9;
void main()
{
    u_xlat0.xy = vs_TEXCOORD3.xy * material._Tex_Mask_ST.zwxy.xy + material._Tex_Mask_ST.zwxy.zw;
    u_xlat1.x = material._Time.y * material._Mask_Speed_X;
    u_xlat1.y = material._Time.y * material._Mask_Speed_Y;
    u_xlat0.xy = u_xlat0.xy + u_xlat1.xy;
    u_xlatb6.x = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._Custom_Data_Mask_Offset_Use);
    u_xlat6.xy = u_xlatb6.x ? vs_TEXCOORD5.xy : vec2(0.0, 0.0);
    u_xlat0.xy = u_xlat6.xy + u_xlat0.xy;
    u_xlat0.x = baSample(texture(_Tex_Mask, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y)), material._RimUnitySrgb_Tex_Mask).x;
    u_xlat3.x = (-vs_COLOR0.w) + 1.0;
    u_xlatb6.xy = notEqual(vec4(0.0, 0.0, 0.0, 0.0), vec4(material._Step_Scroll_Use, material._Step_Custom_DataVertex_color_Use, material._Step_Scroll_Use, material._Step_Custom_DataVertex_color_Use)).xy;
    u_xlat3.x = (u_xlatb6.y) ? u_xlat3.x : vs_TEXCOORD4.x;
    u_xlat3.x = (u_xlatb6.x) ? u_xlat3.x : material._Step_Power;
    u_xlatb0 = u_xlat0.x>=u_xlat3.x;
    u_xlat0.x = u_xlatb0 ? 1.0 : float(0.0);
    u_xlat3.xy = vs_TEXCOORD3.xy * material._Tex_Main_ST.zwxy.xy + material._Tex_Main_ST.zwxy.zw;
    u_xlat3.xy = material._Time.yy * vec2(material._Main_Speed_X, material._Main_Speed_Y) + u_xlat3.xy;
    u_xlatb9 = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._Custom_Data_Main_Offset_Use);
    u_xlat1.xy = bool(u_xlatb9) ? vs_TEXCOORD4.zw : vec2(0.0, 0.0);
    u_xlat3.xy = u_xlat3.xy + u_xlat1.xy;
    u_xlat16_1 = baSample(texture(_Tex_Main, vec2((u_xlat3.xy).x, 1.0-(u_xlat3.xy).y)), material._RimUnitySrgb_Tex_Main);
    u_xlat3.xyz = u_xlat16_1.xyz * vs_COLOR0.xyz;
    u_xlat3.xyz = u_xlat0.xxx * u_xlat3.xyz;
    u_xlat0.x = u_xlat0.x * material._Color.w;
    u_xlat3.xyz = u_xlat3.xyz * material._Color.xyz;
    u_xlat3.xyz = u_xlat3.xyz * vec3(vec3(material._Multiply, material._Multiply, material._Multiply));
    u_xlatb4 = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._RGBRGBA);
    u_xlat1.x = (u_xlatb4) ? u_xlat16_1.w : u_xlat16_1.x;
    u_xlat2.xyz = u_xlat3.xyz * u_xlat1.xxx;
    u_xlat0.x = u_xlat0.x * u_xlat1.x;
    u_xlatb3 = vec4(0.0, 0.0, 0.0, 0.0)!=vec4(material._Vertex_Alpha_Use);
    u_xlat3.x = (u_xlatb3) ? 1.0 : vs_COLOR0.w;
    u_xlat0.x = u_xlat3.x * u_xlat0.x;
    u_xlat2.w = u_xlat0.x * material._Multiply;
    u_xlat2.w = clamp(u_xlat2.w, 0.0, 1.0);
    SV_Target0 = u_xlat2;
    return;
}
