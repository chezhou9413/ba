#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec3 in_NORMAL0; // @vertex Normal optional
layout(location = 2) in vec4 in_COLOR0; // @vertex Color optional
layout(location = 3) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _WorldSpaceCameraPos;
    vec4 _MxCharShadowTone;
    vec4 _MxCharLightData;
    vec4 _ShadowTint;
    vec4 _ShadowLightDir;
    vec4 unity_SHAr;
    vec4 unity_SHAg;
    vec4 unity_SHAb;
    vec4 unity_SHBr;
    vec4 unity_SHBg;
    vec4 unity_SHBb;
    vec4 unity_SHC;
    vec4 _MxCharLightDir;
    vec4 _MxCharLightTone;
    vec4 _Tint;
    vec4 _CodeAddColor;
    vec4 _CodeMultiplyColor;
    vec4 _CodeAddRimColor;
    vec4 _BlushColor;
    float _ShadowThreshold;
    float _MaskGSensitivity;
    float _RimAreaMultiplier;
    float _RimAreaLeveler;
    float _RimStrength;
    float _SpecMultiplier;
    float _SpecLeveler;
    float _SpecStrength;
    float _BlushStrength;
    float _RimUnitySrgb_MainTex;
    float _RimUnitySrgb_MaskTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _MaskTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec2 vs_TEXCOORD0;
layout(location = 1) out vec4 vs_TEXCOORD1;
layout(location = 2) out vec3 vs_TEXCOORD2;
layout(location = 3) out vec4 vs_TEXCOORD3;
layout(location = 4) out vec4 vs_TEXCOORD4;
layout(location = 5) out vec3 vs_TEXCOORD5;
vec4 u_xlat0;
vec3 u_xlat1;
vec3 u_xlat2;
vec4 u_xlat16_2;
vec3 u_xlat16_3;
vec3 u_xlat16_4;
float u_xlat15;
float u_xlat16;
float u_xlat16_18;
void main()
{
    vs_TEXCOORD0.xy = in_TEXCOORD0.xy;
    vs_TEXCOORD1.w = in_COLOR0.w;
    u_xlat0.x = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[0].xyz);
    u_xlat0.y = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[1].xyz);
    u_xlat0.z = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[2].xyz);
    u_xlat15 = dot(u_xlat0.xyz, u_xlat0.xyz);
    u_xlat15 = max(u_xlat15, 1.17549435e-38);
    u_xlat15 = inversesqrt(u_xlat15);
    u_xlat0.xyz = vec3(u_xlat15) * u_xlat0.xyz;
    vs_TEXCOORD1.xyz = u_xlat0.xyz;
    u_xlat1.xyz = in_POSITION0.yyy * push.modelMatrix[1].xyz;
    u_xlat1.xyz = push.modelMatrix[0].xyz * in_POSITION0.xxx + u_xlat1.xyz;
    u_xlat1.xyz = push.modelMatrix[2].xyz * in_POSITION0.zzz + u_xlat1.xyz;
    u_xlat1.xyz = u_xlat1.xyz + push.modelMatrix[3].xyz;
    u_xlat2.xyz = (-u_xlat1.xyz) + material._WorldSpaceCameraPos.xyz;
    u_xlat16 = dot(u_xlat2.xyz, u_xlat2.xyz);
    u_xlat16 = max(u_xlat16, 1.17549435e-38);
    u_xlat16 = inversesqrt(u_xlat16);
    u_xlat2.xyz = vec3(u_xlat16) * u_xlat2.xyz;
    vs_TEXCOORD2.xyz = u_xlat2.xyz;
    u_xlat16_3.x = u_xlat0.y * u_xlat0.y;
    u_xlat16_3.x = u_xlat0.x * u_xlat0.x + (-u_xlat16_3.x);
    u_xlat16_2 = u_xlat0.yzzx * u_xlat0.xyzz;
    u_xlat16_4.x = dot(material.unity_SHBr, u_xlat16_2);
    u_xlat16_4.y = dot(material.unity_SHBg, u_xlat16_2);
    u_xlat16_4.z = dot(material.unity_SHBb, u_xlat16_2);
    u_xlat16_3.xyz = material.unity_SHC.xyz * u_xlat16_3.xxx + u_xlat16_4.xyz;
    u_xlat0.w = 1.0;
    u_xlat16_4.x = dot(material.unity_SHAr, u_xlat0);
    u_xlat16_4.y = dot(material.unity_SHAg, u_xlat0);
    u_xlat16_4.z = dot(material.unity_SHAb, u_xlat0);
    u_xlat16_3.xyz = u_xlat16_3.xyz + u_xlat16_4.xyz;
    u_xlat16_3.xyz = max(u_xlat16_3.xyz, vec3(0.0, 0.0, 0.0));
    u_xlat16_18 = u_xlat16_3.y + u_xlat16_3.x;
    u_xlat16_18 = u_xlat16_3.z + u_xlat16_18;
    u_xlat16_18 = max(u_xlat16_18, 0.300000012);
    u_xlat16_18 = 0.300000012 / u_xlat16_18;
    vs_TEXCOORD3.xyz = vec3(u_xlat16_18) * u_xlat16_3.xyz;
    vs_TEXCOORD3.w = 0.0;
    u_xlat16_3.x = (-material._MxCharLightData.y) + 1.0;
    vs_TEXCOORD4.w = u_xlat16_3.x * 0.150000006 + material._ShadowThreshold;
    vs_TEXCOORD4.xyz = material._MxCharShadowTone.xyz * material._ShadowTint.xyz;
    u_xlat0.xyz = material._ShadowLightDir.yyy * push.modelMatrix[1].xyz;
    u_xlat0.xyz = push.modelMatrix[0].xyz * material._ShadowLightDir.xxx + u_xlat0.xyz;
    u_xlat0.xyz = push.modelMatrix[2].xyz * material._ShadowLightDir.zzz + u_xlat0.xyz;
    u_xlat15 = dot(u_xlat0.xyz, u_xlat0.xyz);
    u_xlat15 = max(u_xlat15, 1.17549435e-38);
    u_xlat15 = inversesqrt(u_xlat15);
    u_xlat0.xyz = vec3(u_xlat15) * u_xlat0.xyz;
    vs_TEXCOORD5.xyz = u_xlat0.xyz;
    u_xlat0 = u_xlat1.yyyy * view.ViewProj[1];
    u_xlat0 = view.ViewProj[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = view.ViewProj[2] * u_xlat1.zzzz + u_xlat0;
    gl_Position = u_xlat0 + view.ViewProj[3];
    return;
}
