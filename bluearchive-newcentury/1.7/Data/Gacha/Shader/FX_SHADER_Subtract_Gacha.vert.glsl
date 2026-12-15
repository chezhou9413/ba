#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec3 in_POSITION0; // @vertex Position required
layout(location = 1) in vec3 in_NORMAL0; // @vertex Normal optional
layout(location = 2) in vec4 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _WorldSpaceCameraPos;
    vec4 unity_OrthoParams;
    vec4 Color_D20A2F66;
    vec4 Vector2_238296F2;
    vec4 Vector2_19C008D3;
    vec4 Vector2_3E57B019;
    vec4 Vector2_32EDBDC4;
    float _RimUnitySrgbTexture2D_59799BE;
    float _RimUnitySrgbTexture2D_AD649FB;
} material;
layout(set = 2, binding = 1) uniform sampler2D Texture2D_59799BE;
layout(set = 2, binding = 2) uniform sampler2D Texture2D_AD649FB;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_INTERP0;
layout(location = 1) out vec3 vs_INTERP1;
layout(location = 2) out vec3 vs_INTERP2;
layout(location = 3) out vec3 vs_INTERP3;
vec3 u_xlat0;
vec4 u_xlat1;
float u_xlat6;
bool u_xlatb6;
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
    vs_INTERP0 = in_TEXCOORD0;
    vs_INTERP1.xyz = u_xlat0.xyz;
    u_xlat0.xyz = (-u_xlat0.xyz) + material._WorldSpaceCameraPos.xyz;
    u_xlat1.x = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[0].xyz);
    u_xlat1.y = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[1].xyz);
    u_xlat1.z = dot(in_NORMAL0.xyz, inverse(push.modelMatrix)[2].xyz);
    u_xlat6 = dot(u_xlat1.xyz, u_xlat1.xyz);
    u_xlat6 = max(u_xlat6, 1.17549435e-38);
    u_xlat6 = inversesqrt(u_xlat6);
    vs_INTERP2.xyz = vec3(u_xlat6) * u_xlat1.xyz;
    u_xlatb6 = material.unity_OrthoParams.w==0.0;
    vs_INTERP3.x = (u_xlatb6) ? u_xlat0.x : material._RimUnity_View[0].z;
    vs_INTERP3.y = (u_xlatb6) ? u_xlat0.y : material._RimUnity_View[1].z;
    vs_INTERP3.z = (u_xlatb6) ? u_xlat0.z : material._RimUnity_View[2].z;
    return;
}
