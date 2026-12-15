#version 450
layout(location = 0) in vec3 position; // @vertex Position required
layout(location = 1) in vec2 uv; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;
layout(location = 0) out vec2 screenUV;

//透视演出在独立相机中完成，结果纹理覆盖抽卡画布。
void main()
{
    gl_Position = view.ViewProj * push.modelMatrix * vec4(position, 1.0);
    screenUV = vec2(uv.x, 1.0 - uv.y);
}
