#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec4 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(location = 2) in vec4 in_COLOR0; // @vertex Color optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _TEX1_ST;
    vec4 _TEX2_ST;
    vec4 _Color;
    float _Float0;
    float _RimUnitySrgb_TEX1;
    float _RimUnitySrgb_TEX2;
} material;
layout(set = 2, binding = 1) uniform sampler2D _TEX1;
layout(set = 2, binding = 2) uniform sampler2D _TEX2;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_TEXCOORD3;
layout(location = 1) out vec4 vs_COLOR0;
vec4 u_xlat0;
vec4 u_xlat1;
void main()
{
    u_xlat0.xyz = in_POSITION0.yyy * push.modelMatrix[1].xyz;
    u_xlat0.xyz = push.modelMatrix[0].xyz * in_POSITION0.xxx + u_xlat0.xyz;
    u_xlat0.xyz = push.modelMatrix[2].xyz * in_POSITION0.zzz + u_xlat0.xyz;
    u_xlat0.xyz = u_xlat0.xyz + push.modelMatrix[3].xyz;
    u_xlat1 = u_xlat0.yyyy * view.ViewProj[1];
    u_xlat1 = view.ViewProj[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat0 = view.ViewProj[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = u_xlat0 + view.ViewProj[3];
    vs_TEXCOORD3.xy = in_TEXCOORD0.xy;
    vs_TEXCOORD3.zw = vec2(0.0, 0.0);
    vs_COLOR0 = in_COLOR0;
    return;
}
