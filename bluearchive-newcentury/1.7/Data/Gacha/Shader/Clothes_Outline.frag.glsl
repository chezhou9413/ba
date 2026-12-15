#version 450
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
layout(location = 0) in vec4 vs_COLOR0;
layout(location = 0) out vec4 SV_TARGET0;
void main()
{
    SV_TARGET0 = vs_COLOR0;
    return;
}
