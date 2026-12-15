#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    float _Unused;
} material;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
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
    return;
}
