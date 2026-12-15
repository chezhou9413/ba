#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec4 in_COLOR0; // @vertex Color optional
layout(location = 2) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _MainTex_ST;
    vec4 _Color;
    float _RimUnitySrgb_MainTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_COLOR0;
layout(location = 1) out vec2 vs_TEXCOORD0;
vec4 u_xlat0;
vec4 u_xlat1;
void main()
{
    u_xlat0 = in_POSITION0.yyyy * push.modelMatrix[1];
    u_xlat0 = push.modelMatrix[0] * in_POSITION0.xxxx + u_xlat0;
    u_xlat0 = push.modelMatrix[2] * in_POSITION0.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + push.modelMatrix[3];
    u_xlat1 = u_xlat0.yyyy * view.ViewProj[1];
    u_xlat1 = view.ViewProj[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = view.ViewProj[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = view.ViewProj[3] * u_xlat0.wwww + u_xlat1;
    vs_COLOR0 = in_COLOR0 * material._Color;
    u_xlat0.xy = in_TEXCOORD0.xy * material._MainTex_ST.zwxy.xy + material._MainTex_ST.zwxy.zw;
    vs_TEXCOORD0.xy = u_xlat0.xy;
    return;
}
