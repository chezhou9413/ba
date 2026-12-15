#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _WorldSpaceCameraPos;
    vec4 unity_SHAr;
    vec4 unity_SHAg;
    vec4 unity_SHAb;
    vec4 unity_SHBr;
    vec4 unity_SHBg;
    vec4 unity_SHBb;
    vec4 unity_SHC;
    vec4 _MxCharLightTone;
    vec4 _MxCharLightData;
    vec4 _Tint;
    float _WhiteIntensity;
    float _CenterU;
    float _CenterV;
    float _FxMoveAmount;
    float _FxStrength;
    float _RimUnitySrgb_MainTex;
    float _RimUnitySrgb_FxTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _FxTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec3 vs_TEXCOORD0;
layout(location = 1) in vec4 vs_TEXCOORD1;
layout(location = 0) out vec4 SV_TARGET0;
vec3 u_xlat16_0;
vec3 u_xlat1;
vec3 u_xlat16_1;
vec3 u_xlat16_2;
vec3 u_xlat3;
bvec3 u_xlatb3;
float u_xlat5;
int u_xlati5;
float u_xlat16_8;
float u_xlat9;
int u_xlati9;
bool u_xlatb9;
float u_xlat13;
void main()
{
    u_xlat16_0.xy = vs_TEXCOORD0.xy + (-vec2(material._CenterU, material._CenterV));
    u_xlat16_8 = dot(u_xlat16_0.xy, u_xlat16_0.xy);
    u_xlat16_8 = sqrt(u_xlat16_8);
    u_xlat16_0.x = u_xlat16_0.x / u_xlat16_8;
    u_xlat1.x = abs(u_xlat16_0.x) * -0.0187292993 + 0.0742610022;
    u_xlat1.x = u_xlat1.x * abs(u_xlat16_0.x) + -0.212114394;
    u_xlat1.x = u_xlat1.x * abs(u_xlat16_0.x) + 1.57072878;
    u_xlat5 = -abs(u_xlat16_0.x) + 1.0;
    u_xlatb9 = u_xlat16_0.x<(-u_xlat16_0.x);
    u_xlat5 = sqrt(u_xlat5);
    u_xlat13 = u_xlat5 * u_xlat1.x;
    u_xlat13 = u_xlat13 * -2.0 + 3.14159274;
    u_xlat9 = u_xlatb9 ? u_xlat13 : float(0.0);
    u_xlat1.x = u_xlat1.x * u_xlat5 + u_xlat9;
    u_xlati5 = int((0.0<u_xlat16_0.y) ? 0xFFFFFFFFu : uint(0));
    u_xlati9 = int((u_xlat16_0.y<0.0) ? 0xFFFFFFFFu : uint(0));
    u_xlati5 = (-u_xlati5) + u_xlati9;
    u_xlat16_0.x = float(u_xlati5);
    u_xlat5 = vs_TEXCOORD0.z * material._FxMoveAmount;
    u_xlat1.x = u_xlat16_0.x * u_xlat1.x + (-u_xlat5);
    u_xlat16_0.x = sin(u_xlat1.x);
    u_xlat16_2.x = cos(u_xlat1.x);
    u_xlat16_2.x = u_xlat16_8 * u_xlat16_2.x + material._CenterU;
    u_xlat16_2.y = u_xlat16_8 * u_xlat16_0.x + material._CenterV;
    u_xlat16_1.xyz = baSample(texture(_FxTex, vec2((u_xlat16_2.xy).x, 1.0-(u_xlat16_2.xy).y), 0.0), material._RimUnitySrgb_FxTex).xyz;
    u_xlat16_0.xyz = u_xlat16_1.xyz * vec3(vec3(material._FxStrength, material._FxStrength, material._FxStrength));
    u_xlat1.xyz = baSample(texture(_MainTex, vec2((vs_TEXCOORD0.xy).x, 1.0-(vs_TEXCOORD0.xy).y), 0.0), material._RimUnitySrgb_MainTex).xyz;
    u_xlatb3.xyz = greaterThanEqual(u_xlat1.xyzx, vec4(0.996100008, 0.996100008, 0.996100008, 0.0)).xyz;
    u_xlat3.x = u_xlatb3.x ? float(1.0) : 0.0;
    u_xlat3.y = u_xlatb3.y ? float(1.0) : 0.0;
    u_xlat3.z = u_xlatb3.z ? float(1.0) : 0.0;
;
    u_xlat13 = u_xlat3.y * u_xlat3.x;
    u_xlat13 = u_xlat3.z * u_xlat13;
    u_xlat16_0.xyz = vec3(u_xlat13) * vec3(vec3(material._WhiteIntensity, material._WhiteIntensity, material._WhiteIntensity)) + u_xlat16_0.xyz;
    u_xlat16_2.xyz = vs_TEXCOORD1.xyz + material._MxCharLightTone.xyz;
    u_xlat16_2.xyz = u_xlat1.xyz * u_xlat16_2.xyz;
    u_xlat16_0.xyz = u_xlat16_0.xyz * material._MxCharLightData.xxx + u_xlat16_2.xyz;
    SV_TARGET0.xyz = u_xlat16_0.xyz * material._Tint.xyz;
    SV_TARGET0.w = 1.0;
    return;
}
