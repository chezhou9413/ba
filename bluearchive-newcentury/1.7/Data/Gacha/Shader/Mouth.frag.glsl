#version 450
layout(location = 0) in vec2 faceUV;
layout(location = 1) in vec4 mouthTint;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    float _RimUnitySrgb_MainTex; // @default = 1.0
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;

//口内的顶点色和脸图均为原包的暖色，按本色合成后输出到线性浮点画面。
void main()
{
    vec3 swatch = textureLod(_MainTex, faceUV, 0.0).rgb;
    vec3 rgb = mix(swatch, mouthTint.rgb, mouthTint.a);
    vec3 linear = pow((rgb + .055) / 1.055, vec3(2.4));
    outColor = vec4(mix(rgb, linear, material._RimUnitySrgb_MainTex), 1.0);
}
