#version 450
layout(set = 2, binding = 7) uniform sampler2D _UiMaskAtlas;
layout(binding = 5, set = 2)
uniform sampler2D _Tex_Mask; // @default = white
layout(binding = 3, set = 2)
uniform sampler2D _Tex_Main; // @default = white
layout(binding = 1, set = 2)
uniform sampler2D _Tex_Distort; // @default = white
layout(std430, set = 2, binding = 9) readonly buffer _UiRectMasks { vec4 rows[]; } rectangles;
layout(std430, set = 2, binding = 8) readonly buffer _UiMaskRegions { vec4 rows[]; } regions;
layout(std430, set = 2, binding = 6) readonly buffer _UiMasks { vec4 rows[]; } masks;
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    float _Custom_Data_Distort_Power_Use; // @default = 0
    float _Custom_Data_MainMask_Offset_Use; // @default = 0
    float _Dis_Speed_X; // @default = 0
    float _Dis_Speed_Y; // @default = 0
    float _Distortion_Power_X; // @default = 0
    float _Distortion_Power_Y; // @default = 0
    float _Main_Distortion_Use; // @default = 0
    float _Main_Speed_X; // @default = 0
    float _Main_Speed_Y; // @default = 0
    float _Mask_Distortion_Use; // @default = 0
    float _Mask_Speed_X; // @default = 0
    float _Mask_Speed_Y; // @default = 0
    float _Multiply; // @default = 1
    float _RGBRGBA; // @default = 0
    vec4 _Tex_Distort_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Main_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Tex_Mask_ST; // @default = vec4(0, 0, 1, 1)
    vec4 _Time;

float _UiMaskCount; // @default = 0.0
float _UiRectMaskCount; // @default = 0.0
}RU_Material_0;


#line 15 0
struct RU_CameraData_0
{
    mat4 ViewProj_0;
};


#line 16
layout(binding = 0, std140) uniform block_RU_CameraData_0
{
    mat4 ViewProj_0;
}RU_Camera_0;

#line 17
struct RU_ObjectData_0
{
    mat4 model_0;
};


#line 18
layout(push_constant, std430) uniform block_RU_ObjectData_0
{
    mat4 model_0;
}RU_Object_0;
vec4 UnityObjectToClipPos_0(vec4 p_0)
{

#line 23
    return ((((((p_0) * (transpose(RU_Object_0.model_0))))) * (transpose(RU_Camera_0.ViewProj_0))));
}


#line 23
layout(location = 2)
out vec4 entryPointParam_vert_color_0;


#line 23
layout(location = 1)
out vec4 entryPointParam_vert_uv0_0;


#line 23
layout(location = 5)
out vec4 entryPointParam_vert_uv1_0;


#line 23
layout(location = 6)
out vec4 entryPointParam_vert_uv2_0;


#line 23
layout(location = 0) in vec4 v_vertex_0; // @vertex Position required


#line 23
layout(location = 2) in vec4 v_color_0; // @vertex Color optional


#line 23
layout(location = 1) in vec4 v_uv0_0; // @vertex TexCoord0 optional


#line 23
layout(location = 5) in vec4 v_uv1_0; // @vertex TexCoord1 optional


#line 23
layout(location = 6) in vec4 v_uv2_0; // @vertex TexCoord2 optional


#line 133
struct Varying_0
{
    vec4 vertex_0;
    vec4 color_0;
    vec4 uv0_0;
    vec4 uv1_0;
    vec4 uv2_0;
};


#line 133
void main()
{

#line 133
    Varying_0 o_0;

#line 133
    o_0.vertex_0 = UnityObjectToClipPos_0(v_vertex_0);

#line 133
    o_0.color_0 = v_color_0;

#line 133
    o_0.uv0_0 = v_uv0_0;

#line 133
    o_0.uv1_0 = v_uv1_0;

#line 133
    o_0.uv2_0 = v_uv2_0;

#line 133
    Varying_0 _S1 = o_0;

#line 133
    gl_Position = o_0.vertex_0;

#line 133
    entryPointParam_vert_color_0 = _S1.color_0;

#line 133
    entryPointParam_vert_uv0_0 = _S1.uv0_0;

#line 133
    entryPointParam_vert_uv1_0 = _S1.uv1_0;

#line 133
    entryPointParam_vert_uv2_0 = _S1.uv2_0;

#line 133
    return;
}


// @rimunity-host-matrices 1
