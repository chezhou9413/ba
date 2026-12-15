#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    float _FromHaloIndex;
    float _ToHaloIndex;
    float _BlendRatio;
    float _GlowStrength;
    float _RimUnitySrgb_MainTex;
    float _BAHalo2;
    float _BAHalo5;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_TEXCOORD0;
vec4 u_xlat0;
vec4 u_xlat1;
layout(location = 2) in vec4 halo2; // @vertex TexCoord4 required
layout(location = 3) in vec4 halo5; // @vertex TexCoord5 required
void main()
{
    vec4 haloPosition = in_POSITION0 + .01*(halo2*material._BAHalo2 + halo5*material._BAHalo5);
    u_xlat0 = haloPosition.yyyy * push.modelMatrix[1];
    u_xlat0 = push.modelMatrix[0] * haloPosition.xxxx + u_xlat0;
    u_xlat0 = push.modelMatrix[2] * haloPosition.zzzz + u_xlat0;
    u_xlat0 = u_xlat0 + push.modelMatrix[3];
    u_xlat1 = u_xlat0.yyyy * view.ViewProj[1];
    u_xlat1 = view.ViewProj[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = view.ViewProj[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = view.ViewProj[3] * u_xlat0.wwww + u_xlat1;
    vs_TEXCOORD0.x = in_TEXCOORD0.x;
    vs_TEXCOORD0.yzw = vec3(0.0, 0.0, 0.0);
    return;
}
