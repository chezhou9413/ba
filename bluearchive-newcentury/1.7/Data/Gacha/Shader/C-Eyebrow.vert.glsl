#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    vec4 _WorldSpaceCameraPos;
    vec4 _MxCharLightTone;
    vec4 _MxCharLightData;
    vec4 _Tint;
    vec4 _CodeAddColor;
    vec4 _CodeMultiplyColor;
    vec4 _CodeAddRimColor;
    float _ZCorrection;
    float _RimUnitySrgb_MainTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_TEXCOORD0;
layout(location = 1) out vec2 vs_TEXCOORD1;
vec4 u_xlat0;
vec4 u_xlat1;
vec3 u_xlat16_2;
float u_xlat9;
void main()
{
    u_xlat0.xyz = material._WorldSpaceCameraPos.yyy * inverse(push.modelMatrix)[1].xyz;
    u_xlat0.xyz = inverse(push.modelMatrix)[0].xyz * material._WorldSpaceCameraPos.xxx + u_xlat0.xyz;
    u_xlat0.xyz = inverse(push.modelMatrix)[2].xyz * material._WorldSpaceCameraPos.zzz + u_xlat0.xyz;
    u_xlat0.xyz = u_xlat0.xyz + inverse(push.modelMatrix)[3].xyz;
    u_xlat0.xyz = u_xlat0.xyz + (-in_POSITION0.xyz);
    u_xlat9 = dot(u_xlat0.xyz, u_xlat0.xyz);
    u_xlat9 = max(u_xlat9, 1.17549435e-38);
    u_xlat9 = inversesqrt(u_xlat9);
    u_xlat0.xyz = vec3(u_xlat9) * u_xlat0.xyz;
    u_xlat0.xyz = u_xlat0.xyz * vec3(material._ZCorrection) + in_POSITION0.xyz;
    u_xlat1 = u_xlat0.yyyy * push.modelMatrix[1];
    u_xlat1 = push.modelMatrix[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat0 = push.modelMatrix[2] * u_xlat0.zzzz + u_xlat1;
    u_xlat0 = u_xlat0 + push.modelMatrix[3];
    u_xlat1 = u_xlat0.yyyy * view.ViewProj[1];
    u_xlat1 = view.ViewProj[0] * u_xlat0.xxxx + u_xlat1;
    u_xlat1 = view.ViewProj[2] * u_xlat0.zzzz + u_xlat1;
    gl_Position = view.ViewProj[3] * u_xlat0.wwww + u_xlat1;
    u_xlat16_2.xyz = material._MxCharLightTone.xyz * material._MxCharLightData.xxx;
    vs_TEXCOORD0.xyz = u_xlat16_2.xyz * material._Tint.xyz;
    vs_TEXCOORD0.w = 0.0;
    vs_TEXCOORD1.xy = in_TEXCOORD0.xy;
    return;
}
