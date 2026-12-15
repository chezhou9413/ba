#version 450
layout(set = 2, binding = 0, std140) uniform MaterialUniforms
{
    mat4 _RimUnity_View;
    vec4 _MainTex_ST;
    vec4 _Time;
    vec4 _Tint;
    vec4 _FxTex_ST;
    vec4 _FxTint;
    float _FxSpeed;
    float _Fx0Strength;
    float _Fx1Strength;
    float _RimUnitySrgb_MainTex;
    float _RimUnitySrgb_FxTex;
} material;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _FxTex;
vec4 baSample(vec4 sampleValue, float srgb)
{
    vec3 c = sampleValue.rgb;
    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));
    return vec4(mix(c, rgb, srgb), sampleValue.a);
}
layout(location = 0) in vec2 vs_TEXCOORD0;
layout(location = 1) in vec4 vs_TEXCOORD1;
layout(location = 0) out vec4 SV_TARGET0;
vec4 u_xlat0;
vec4 u_xlat16_0;
float u_xlat1;
vec3 u_xlat16_2;
void main()
{
    u_xlat0 = vs_TEXCOORD1.zwzw + material._FxTex_ST.zwxy.zwzw;
    u_xlat0 = (-u_xlat0) * vec4(1.64999998, 1.64999998, 1.25, 1.25) + vs_TEXCOORD1.xyxy;
    u_xlat0 = u_xlat0 * material._FxTex_ST.zwxy.xyxy;
    u_xlat16_0.zw = baSample(texture(_FxTex, vec2((u_xlat0.zw).x, 1.0-(u_xlat0.zw).y), 0.0), material._RimUnitySrgb_FxTex).zw;
    u_xlat16_0.xy = baSample(texture(_FxTex, vec2((u_xlat0.xy).x, 1.0-(u_xlat0.xy).y), 0.0), material._RimUnitySrgb_FxTex).xy;
    u_xlat1 = material._Time.y * material._FxSpeed;
    u_xlat1 = fract(u_xlat1);
    u_xlat16_2.xy = u_xlat16_0.wy + (-vec2(u_xlat1));
    u_xlat16_2.xy = abs(u_xlat16_2.xy) + vec2(-0.5, -0.5);
    u_xlat16_2.xy = u_xlat16_2.xy * u_xlat16_2.xy;
    u_xlat16_2.xy = min(u_xlat16_2.xy, vec2(1.0, 1.0));
    u_xlat16_2.xy = u_xlat16_0.zx * u_xlat16_2.xy;
    u_xlat16_2.x = u_xlat16_2.x * material._Fx1Strength;
    u_xlat16_2.x = u_xlat16_2.y * material._Fx0Strength + u_xlat16_2.x;
    u_xlat16_0 = baSample(texture(_MainTex, vec2((vs_TEXCOORD0.xy).x, 1.0-(vs_TEXCOORD0.xy).y), 0.0), material._RimUnitySrgb_MainTex);
    u_xlat16_2.x = u_xlat16_0.w * u_xlat16_2.x;
    u_xlat16_2.xyz = u_xlat16_2.xxx * material._FxTint.xyz;
    SV_TARGET0.xyz = material._Tint.xyz * u_xlat16_0.xyz + u_xlat16_2.xyz;
    SV_TARGET0.w = 1.0;
    return;
}
