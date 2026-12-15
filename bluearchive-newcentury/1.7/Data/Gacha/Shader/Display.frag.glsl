#version 450
layout(location = 0) in vec2 screenUV;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    float _ChromaticAberration;
    float _RevealMix;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;

//只散射超出白纸亮度的彩光，纯白卡面和背景不向周围发光。
vec3 highlight(vec2 offset)
{
    vec3 c = texture(_MainTex, clamp(screenUV + offset, vec2(0.0), vec2(1.0))).rgb;
    float peak = max(max(c.r, c.g), c.b);
    return c * (clamp(peak - 1.08, 0.0, 1.6) / max(peak, 1.08));
}

//按画面高度保持光晕的相对宽度，两圈采样都来自当前帧的浮点颜色。
vec3 glow(vec2 texel)
{
    vec2 r = texel * (2.5 / (1080.0 * texel.y));
    vec3 inner = highlight(vec2(r.x, 0.0)) + highlight(vec2(-r.x, 0.0))
               + highlight(vec2(0.0, r.y)) + highlight(vec2(0.0, -r.y));
    vec2 s = r * 2.2;
    vec3 outer = highlight(s) + highlight(-s) + highlight(vec2(s.x, -s.y)) + highlight(vec2(-s.x, s.y));
    return inner * .045 + outer * .022;
}

//两个抽卡后处理配置均启用了径向色差。在线性空间合成后再编码回界面颜色。
void main()
{
    vec2 d = screenUV * 2.0 - 1.0;
    vec2 shift = d * dot(d, d) * material._ChromaticAberration * .025;
    vec2 center = screenUV - shift;
    vec2 texel = 1.0 / vec2(textureSize(_MainTex, 0));
    if (material._RevealMix > 0.0)
    {
        //卡片和细线以绿色通道为中心，每侧色差限制在半个纹素以内。
        center = screenUV;
        shift = d * min(dot(d, d), 1.0) * material._ChromaticAberration * 2.5 * texel;
    }
    vec3 c = max(vec3(0.0), vec3(texture(_MainTex, center + shift).r,
        texture(_MainTex, center).g, texture(_MainTex, center - shift).b));
    if (material._RevealMix > 0.0)
    {
        //保留徽记、金框与粉框的光色，白场交接时退出高光压缩。
        c += glow(texel) * material._RevealMix;
        vec3 excess = max(c - .86, vec3(0.0));
        c -= material._RevealMix * excess * excess / (.14 + excess);
    }
    vec3 rgb = mix(c * 12.92, 1.055 * pow(c, vec3(1.0/2.4)) - .055, greaterThan(c, vec3(.0031308)));
    outColor = vec4(rgb, 1.0);
}
