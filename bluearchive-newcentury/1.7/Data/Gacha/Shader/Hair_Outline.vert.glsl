#version 450
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) in vec4 in_POSITION0; // @vertex Position required
layout(location = 1) in vec4 in_COLOR0; // @vertex Color optional
layout(location = 2) in vec4 in_TANGENT0; // @vertex Tangent optional
layout(location = 3) in vec2 in_TEXCOORD0; // @vertex TexCoord0 optional
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    mat4 _RimUnity_Projection;
    vec4 _ProjectionParams;
    float _OutlineZCorrection;
    float _RimUnitySrgb_MainTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex; // @vertex
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) out vec4 vs_COLOR0;
layout(location = 1) out float vs_TEXCOORD0;
vec4 u_xlat0;
vec4 u_xlat1;
vec4 u_xlat2;
float u_xlat16_3;
float u_xlat8;
float u_xlat12;
void main()
{
    u_xlat0.xyz = inverse(material._RimUnity_View)[0].yyy * inverse(push.modelMatrix)[1].xyz;
    u_xlat0.xyz = inverse(push.modelMatrix)[0].xyz * inverse(material._RimUnity_View)[0].xxx + u_xlat0.xyz;
    u_xlat0.xyz = inverse(push.modelMatrix)[2].xyz * inverse(material._RimUnity_View)[0].zzz + u_xlat0.xyz;
    u_xlat0.xyz = inverse(push.modelMatrix)[3].xyz * inverse(material._RimUnity_View)[0].www + u_xlat0.xyz;
    u_xlat0.x = dot(u_xlat0.xyz, in_TANGENT0.xyz);
    u_xlat0.x = u_xlat0.x * material._RimUnity_Projection[0].x;
    u_xlat1.xyz = inverse(material._RimUnity_View)[1].yyy * inverse(push.modelMatrix)[1].xyz;
    u_xlat1.xyz = inverse(push.modelMatrix)[0].xyz * inverse(material._RimUnity_View)[1].xxx + u_xlat1.xyz;
    u_xlat1.xyz = inverse(push.modelMatrix)[2].xyz * inverse(material._RimUnity_View)[1].zzz + u_xlat1.xyz;
    u_xlat1.xyz = inverse(push.modelMatrix)[3].xyz * inverse(material._RimUnity_View)[1].www + u_xlat1.xyz;
    u_xlat8 = dot(u_xlat1.xyz, in_TANGENT0.xyz);
    u_xlat0.y = u_xlat8 * material._RimUnity_Projection[1].y;
    u_xlat1 = in_POSITION0.yyyy * push.modelMatrix[1];
    u_xlat1 = push.modelMatrix[0] * in_POSITION0.xxxx + u_xlat1;
    u_xlat1 = push.modelMatrix[2] * in_POSITION0.zzzz + u_xlat1;
    u_xlat1 = u_xlat1 + push.modelMatrix[3];
    u_xlat2 = u_xlat1.yyyy * view.ViewProj[1];
    u_xlat2 = view.ViewProj[0] * u_xlat1.xxxx + u_xlat2;
    u_xlat2 = view.ViewProj[2] * u_xlat1.zzzz + u_xlat2;
    u_xlat1 = view.ViewProj[3] * u_xlat1.wwww + u_xlat2;
    u_xlat8 = u_xlat1.w - material._ProjectionParams.y;
    u_xlat12 = material._ProjectionParams.y + material._ProjectionParams.z;
    u_xlat8 = u_xlat8 / u_xlat12;
    u_xlat8 = u_xlat8 * material._ProjectionParams.z;
    u_xlat8 = max(u_xlat8, 0.0);
    u_xlat8 = u_xlat8 / abs(material._RimUnity_Projection[1].y);
    u_xlat16_3 = max(u_xlat8, 0.273636371);
    u_xlat16_3 = min(u_xlat16_3, 4.0);
    u_xlat16_3 = u_xlat16_3 * in_COLOR0.w;
    u_xlat16_3 = u_xlat16_3 * 0.00419999985;
    gl_Position.xy = vec2(u_xlat16_3) * u_xlat0.xy + u_xlat1.xy;
    gl_Position.z = material._OutlineZCorrection + u_xlat1.z;
    gl_Position.w = u_xlat1.w;
    u_xlat0 = baSample(textureLod(_MainTex, vec2((in_TEXCOORD0.xy).x, 1.0-(in_TEXCOORD0.xy).y), 0.0), material._RimUnitySrgb_MainTex);
    u_xlat0.xyz = u_xlat0.xyz * in_COLOR0.xyz;
    vs_COLOR0.w = u_xlat0.w;
    vs_COLOR0.xyz = u_xlat0.xyz * vec4(1.0).xyz;
    vs_TEXCOORD0 = 0.0;
    return;
}
