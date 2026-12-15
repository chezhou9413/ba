#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec4 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(location = 2) in vec4 in_TEXCOORD1; // @vertex TexCoord1 optional
layout(location = 3) in vec4 in_COLOR0; // @vertex Color optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _Texture_ST;
    vec4 _Color;
    float _Custom_Data_Offset_Use;
    float _RimUnitySrgb_Texture;
    float _BASquareFade; // @default = 0.0
    float _BAEdgeFade; // @default = 0.0
} material;
layout(set = 2, binding = 1) uniform sampler2D _Texture;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_TEXCOORD3;
layout(location = 1) out vec4 vs_TEXCOORD4;
layout(location = 2) out vec4 vs_COLOR0;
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
    vs_TEXCOORD4 = in_TEXCOORD1;
    vs_COLOR0 = in_COLOR0;
    return;
}
