#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec3 in_NORMAL0; // @vertex Normal optional
layout(location = 2) in vec4 in_COLOR0; // @vertex Color optional
layout(location = 3) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _WorldSpaceCameraPos;
    vec4 _MxCharLightDir;
    vec4 _MxCharShadowTone;
    vec4 _MxCharLightData;
    vec4 _ShadowTint;
    vec4 unity_SHAr;
    vec4 unity_SHAg;
    vec4 unity_SHAb;
    vec4 unity_SHBr;
    vec4 unity_SHBg;
    vec4 unity_SHBb;
    vec4 unity_SHC;
    vec4 _Time;
    vec4 _MxCharLightTone;
    vec4 _Tint;
    vec4 _FxTex_ST;
    vec4 _CodeAddColor;
    vec4 _CodeMultiplyColor;
    vec4 _CodeAddRimColor;
    vec4 _TwoSideTint;
    vec4 _SpecDirMultiplier;
    vec4 _GlowTint;
    vec4 _FxTint;
    float _ShadowThreshold;
    float _MaskGSensitivity;
    float _RimAreaMultiplier;
    float _RimAreaLeveler;
    float _RimStrength;
    float _FxSpeed;
    float _Fx0Strength;
    float _Fx1Strength;
    float _SpecTopMultiplier;
    float _SpecTopLeveler;
    float _SpecBotArea;
    float _SpecBotMultiplier;
    float _SpecStrength;
    float _GlowStrength;
    float _RimUnitySrgb_MainTex;
    float _RimUnitySrgb_MaskTex;
    float _RimUnitySrgb_FxTex;
    float _RimUnitySrgb_HairSpecTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _MaskTex;
layout(set = 2, binding = 3) uniform sampler2D _FxTex;
layout(set = 2, binding = 4) uniform sampler2D _HairSpecTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 9) out vec4 baAxis2;
layout(location = 8) out vec4 baAxis1;
layout(location = 7) out vec4 baAxis0;




layout(location = 0) out vec2 vs_TEXCOORD0;
layout(location = 1) out vec4 vs_TEXCOORD1;
layout(location = 2) out vec3 vs_TEXCOORD2;
layout(location = 3) out vec4 vs_TEXCOORD3;
layout(location = 4) out vec4 vs_TEXCOORD4;
layout(location = 5) out vec4 vs_TEXCOORD5;
layout(location = 6) out vec3 vs_TEXCOORD6;
vec4 u_xlat0;
vec3 u_xlat1;
vec3 u_xlat2;
vec3 u_xlat3;
vec4 u_xlat16_3;
vec3 u_xlat16_4;
vec3 u_xlat16_5;
vec2 u_xlat6;
float u_xlat21;
float u_xlat22;
float u_xlat16_25;
void main()
{
    baAxis2 = push.modelMatrix[2];
    baAxis1 = push.modelMatrix[1];
    baAxis0 = push.modelMatrix[0];
    vs_TEXCOORD0.xy = in_TEXCOORD0.xy;
    vs_TEXCOORD1.w = in_COLOR0.w;
    u_xlat0.x = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[0].xyz);
    u_xlat0.y = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[1].xyz);
    u_xlat0.z = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[2].xyz);
    u_xlat21 = dot(u_xlat0.xyz, u_xlat0.xyz);
    u_xlat21 = max(u_xlat21, 1.17549435e-38);
    u_xlat21 = inversesqrt(u_xlat21);
    u_xlat0.xyz = vec3(u_xlat21) * u_xlat0.xyz;
    vs_TEXCOORD1.xyz = u_xlat0.xyz;
    u_xlat1.xyz = in_POSITION0.yyy * push.modelMatrix[1].xyz;
    u_xlat1.xyz = push.modelMatrix[0].xyz * in_POSITION0.xxx + u_xlat1.xyz;
    u_xlat1.xyz = push.modelMatrix[2].xyz * in_POSITION0.zzz + u_xlat1.xyz;
    u_xlat1.xyz = u_xlat1.xyz + push.modelMatrix[3].xyz;
    u_xlat2.xyz = (-u_xlat1.xyz) + material._WorldSpaceCameraPos.xyz;
    u_xlat22 = dot(u_xlat2.xyz, u_xlat2.xyz);
    u_xlat22 = max(u_xlat22, 1.17549435e-38);
    u_xlat22 = inversesqrt(u_xlat22);
    u_xlat3.xyz = vec3(u_xlat22) * u_xlat2.xyz;
    u_xlat2.xyz = u_xlat2.xyz * vec3(u_xlat22) + vec3(material._MxCharLightDir.x, material._MxCharLightDir.y, material._MxCharLightDir.z);
    vs_TEXCOORD2.xyz = u_xlat3.xyz;
    u_xlat16_4.x = u_xlat0.y * u_xlat0.y;
    u_xlat16_4.x = u_xlat0.x * u_xlat0.x + (-u_xlat16_4.x);
    u_xlat16_3 = u_xlat0.yzzx * u_xlat0.xyzz;
    u_xlat16_5.x = dot(material.unity_SHBr, u_xlat16_3);
    u_xlat16_5.y = dot(material.unity_SHBg, u_xlat16_3);
    u_xlat16_5.z = dot(material.unity_SHBb, u_xlat16_3);
    u_xlat16_4.xyz = material.unity_SHC.xyz * u_xlat16_4.xxx + u_xlat16_5.xyz;
    u_xlat0.w = 1.0;
    u_xlat16_5.x = dot(material.unity_SHAr, u_xlat0);
    u_xlat16_5.y = dot(material.unity_SHAg, u_xlat0);
    u_xlat16_5.z = dot(material.unity_SHAb, u_xlat0);
    u_xlat16_4.xyz = u_xlat16_4.xyz + u_xlat16_5.xyz;
    u_xlat16_4.xyz = max(u_xlat16_4.xyz, vec3(0.0, 0.0, 0.0));
    u_xlat16_25 = u_xlat16_4.y + u_xlat16_4.x;
    u_xlat16_25 = u_xlat16_4.z + u_xlat16_25;
    u_xlat16_25 = max(u_xlat16_25, 0.300000012);
    u_xlat16_25 = 0.300000012 / u_xlat16_25;
    vs_TEXCOORD3.xyz = vec3(u_xlat16_25) * u_xlat16_4.xyz;
    vs_TEXCOORD3.w = 0.0;
    u_xlat0.xy = u_xlat1.yy * material._RimUnity_View[1].xy;
    u_xlat0.xy = material._RimUnity_View[0].xy * u_xlat1.xx + u_xlat0.xy;
    u_xlat0.xy = material._RimUnity_View[2].xy * u_xlat1.zz + u_xlat0.xy;
    u_xlat0.xy = u_xlat0.xy + material._RimUnity_View[3].xy;
    u_xlat6.xy = material._RimUnity_View[1].xy * push.modelMatrix[3].yy;
    u_xlat6.xy = material._RimUnity_View[0].xy * push.modelMatrix[3].xx + u_xlat6.xy;
    u_xlat6.xy = material._RimUnity_View[2].xy * push.modelMatrix[3].zz + u_xlat6.xy;
    u_xlat0.zw = u_xlat6.xy + material._RimUnity_View[3].xy;
    vs_TEXCOORD4 = u_xlat0;
    u_xlat16_4.x = (-material._MxCharLightData.y) + 1.0;
    vs_TEXCOORD5.w = u_xlat16_4.x * 0.150000006 + material._ShadowThreshold;
    vs_TEXCOORD5.xyz = material._MxCharShadowTone.xyz * material._ShadowTint.xyz;
    u_xlat0.x = dot(u_xlat2.xyz, u_xlat2.xyz);
    u_xlat0.x = max(u_xlat0.x, 1.17549435e-38);
    u_xlat0.x = inversesqrt(u_xlat0.x);
    u_xlat0.xyz = u_xlat0.xxx * u_xlat2.xyz;
    vs_TEXCOORD6.xyz = u_xlat0.xyz;
    u_xlat0 = u_xlat1.yyyy * view.ViewProj[1];
    u_xlat0 = view.ViewProj[0] * u_xlat1.xxxx + u_xlat0;
    u_xlat0 = view.ViewProj[2] * u_xlat1.zzzz + u_xlat0;
    gl_Position = u_xlat0 + view.ViewProj[3];
    return;
}
