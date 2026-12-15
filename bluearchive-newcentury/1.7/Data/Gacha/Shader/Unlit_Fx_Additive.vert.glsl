#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _MainTex_ST;
    vec4 _Time;
    vec4 _Tint;
    vec4 _FxTex_ST;
    vec4 _FxTint;
    float _FxSpeed;
    float _Fx0Strength;
    float _Fx1Strength;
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
layout(location = 0) out vec2 vs_TEXCOORD0;
layout(location = 1) out vec4 vs_TEXCOORD1;
vec4 u_xlat0;
vec4 u_xlat1;
vec3 u_xlat2;
void main()
{
    u_xlat0.xyz = in_POSITION0.yyy * push.modelMatrix[1].xyz;
    u_xlat0.xyz = push.modelMatrix[0].xyz * in_POSITION0.xxx + u_xlat0.xyz;
    u_xlat0.xyz = push.modelMatrix[2].xyz * in_POSITION0.zzz + u_xlat0.xyz;
    u_xlat0.xyz = u_xlat0.xyz + push.modelMatrix[3].xyz;
    u_xlat1 = u_xlat0.yyyy * view.ViewProj[1];
    u_xlat1 = view.ViewProj[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = view.ViewProj[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = u_xlat1 + view.ViewProj[3];
    u_xlat1.xy = in_TEXCOORD0.xy * material._MainTex_ST.zwxy.xy + material._MainTex_ST.zwxy.zw;
    vs_TEXCOORD0.xy = u_xlat1.xy;
    u_xlat2.xz = u_xlat0.yy * material._RimUnity_View[1].xy;
    u_xlat0.xy = material._RimUnity_View[0].xy * u_xlat0.xx + u_xlat2.xz;
    u_xlat0.xy = material._RimUnity_View[2].xy * u_xlat0.zz + u_xlat0.xy;
    u_xlat0.xy = u_xlat0.xy + material._RimUnity_View[3].xy;
    u_xlat1.xy = material._RimUnity_View[1].xy * push.modelMatrix[3].yy;
    u_xlat1.xy = material._RimUnity_View[0].xy * push.modelMatrix[3].xx + u_xlat1.xy;
    u_xlat1.xy = material._RimUnity_View[2].xy * push.modelMatrix[3].zz + u_xlat1.xy;
    u_xlat0.zw = u_xlat1.xy + material._RimUnity_View[3].xy;
    vs_TEXCOORD1 = u_xlat0;
    return;
}
