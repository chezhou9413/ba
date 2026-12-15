#version 450
layout(location = 0) in vec3 position; // @vertex Position required
layout(location = 1) in vec2 uv; // @vertex TexCoord0 required
layout(location = 2) in vec4 color; // @vertex Color required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) out vec2 faceUV;
layout(location = 1) out vec4 mouthTint;

//两套脸图底部依次是口腔、舌面、牙齿，牙齿只用贴图本色。
void main()
{
    gl_Position = view.ViewProj * push.modelMatrix * vec4(position, 1.0);
    faceUV = vec2(uv.x, 1.0 - uv.y);
    mouthTint = vec4(color.rgb, uv.y < 32.0 / 256.0 ? .4 : 0.0);
}
