#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec3 in_NORMAL0; // @vertex Normal optional
layout(location = 2) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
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
layout(location = 0) out vec3 vs_TEXCOORD0;
layout(location = 1) out vec4 vs_TEXCOORD1;
vec4 u_xlat0;
vec4 u_xlat1;
vec4 u_xlat16_1;
vec4 u_xlat2;
vec3 u_xlat16_3;
vec3 u_xlat16_4;
float u_xlat15;
float u_xlat16;
float u_xlat16_18;
void main()
{
    u_xlat0.xyz = in_POSITION0.yyy * push.modelMatrix[1].xyz;
    u_xlat0.xyz = push.modelMatrix[0].xyz * in_POSITION0.xxx + u_xlat0.xyz;
    u_xlat0.xyz = push.modelMatrix[2].xyz * in_POSITION0.zzz + u_xlat0.xyz;
    u_xlat0.xyz = u_xlat0.xyz + push.modelMatrix[3].xyz;
    u_xlat1.xyz = (-u_xlat0.xyz) + material._WorldSpaceCameraPos.xyz;
    u_xlat15 = dot(u_xlat1.xyz, u_xlat1.xyz);
    u_xlat15 = max(u_xlat15, 1.17549435e-38);
    u_xlat15 = inversesqrt(u_xlat15);
    u_xlat1.xyz = vec3(u_xlat15) * u_xlat1.xyz;
    u_xlat2.xyz = u_xlat1.yyy * inverse(push.modelMatrix)[1].xyz;
    u_xlat2.xyz = inverse(push.modelMatrix)[0].xyz * u_xlat1.xxx + u_xlat2.xyz;
    u_xlat2.xyz = inverse(push.modelMatrix)[2].xyz * u_xlat1.zzz + u_xlat2.xyz;
    u_xlat15 = dot(u_xlat2.xyz, u_xlat2.xyz);
    u_xlat15 = inversesqrt(u_xlat15);
    u_xlat15 = (-u_xlat2.x) * u_xlat15 + in_NORMAL0.x;
    u_xlat2.x = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[0].xyz);
    u_xlat2.y = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[1].xyz);
    u_xlat2.z = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[2].xyz);
    u_xlat16 = dot(u_xlat2.xyz, u_xlat2.xyz);
    u_xlat16 = max(u_xlat16, 1.17549435e-38);
    u_xlat16 = inversesqrt(u_xlat16);
    u_xlat2.xyz = vec3(u_xlat16) * u_xlat2.xyz;
    u_xlat16_3.x = dot(u_xlat2.xyz, u_xlat1.xyz);
    vs_TEXCOORD0.z = u_xlat15 * u_xlat16_3.x;
    vs_TEXCOORD0.xy = in_TEXCOORD0.xy;
    u_xlat16_3.x = u_xlat2.y * u_xlat2.y;
    u_xlat16_3.x = u_xlat2.x * u_xlat2.x + (-u_xlat16_3.x);
    u_xlat16_1 = u_xlat2.yzzx * u_xlat2.xyzz;
    u_xlat16_4.x = dot(material.unity_SHBr, u_xlat16_1);
    u_xlat16_4.y = dot(material.unity_SHBg, u_xlat16_1);
    u_xlat16_4.z = dot(material.unity_SHBb, u_xlat16_1);
    u_xlat16_3.xyz = material.unity_SHC.xyz * u_xlat16_3.xxx + u_xlat16_4.xyz;
    u_xlat2.w = 1.0;
    u_xlat16_4.x = dot(material.unity_SHAr, u_xlat2);
    u_xlat16_4.y = dot(material.unity_SHAg, u_xlat2);
    u_xlat16_4.z = dot(material.unity_SHAb, u_xlat2);
    u_xlat16_3.xyz = u_xlat16_3.xyz + u_xlat16_4.xyz;
    u_xlat16_3.xyz = max(u_xlat16_3.xyz, vec3(0.0, 0.0, 0.0));
    u_xlat16_18 = u_xlat16_3.y + u_xlat16_3.x;
    u_xlat16_18 = u_xlat16_3.z + u_xlat16_18;
    u_xlat16_18 = max(u_xlat16_18, 0.300000012);
    u_xlat16_18 = 0.300000012 / u_xlat16_18;
    vs_TEXCOORD1.xyz = vec3(u_xlat16_18) * u_xlat16_3.xyz;
    vs_TEXCOORD1.w = 0.0;
    u_xlat1 = u_xlat0.yyyy * view.ViewProj[1];
    u_xlat1 = view.ViewProj[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat0 = view.ViewProj[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = u_xlat0 + view.ViewProj[3];
    return;
}
