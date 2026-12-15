"""从 Android 包中的非实例化 GLES 程序生成 Waylith 顶点和片元程序。"""
import re
from functools import cache
from UnityPy.export.ShaderConverter import ShaderProgram, EndianBinaryReader, CompressionHelper
from source import env, read, objects, nodes
from resources import key, record, resource, save, texture

#源包的实际变体顺序，角色取 ForwardLit 与 Outline，跳过阴影和深度预通道。
def variant(name, outline):
    if outline:
        return 7
    if name.startswith(('Shader Graphs','FX/Stencil/')) or any(k in name for k in ['3Tex', 'GachaSubt', 'RampTextured', 'Unlit Fx']):
        return 1
    return 6 if 'Eyebrow' in name else 2


#取 GLES3 编译块，Vulkan 的移动端二进制描述符布局不能直接沿用。
@cache
def program(ref, outline):
    shader = read(ref)
    i = shader.platforms.index(9)
    off = shader.offsets[i][0]
    raw = CompressionHelper.decompress_lz4(bytes(shader.compressedBlob[off:off + shader.compressedLengths[i][0]]),
                                           shader.decompressedLengths[i][0])
    blocks = ShaderProgram(EndianBinaryReader(raw, endian='<'), shader.object_reader.version).m_SubPrograms
    part = blocks[variant(shader.m_ParsedForm.m_Name, outline)]
    return re.sub(r'\b(highp|mediump|lowp)\s+', '', part.m_ProgramCode.decode().rstrip('\x00'))


matrices = {
    'unity_MatrixVP': 'view.ViewProj', 'unity_ObjectToWorld': 'push.modelMatrix',
    'unity_WorldToObject': 'inverse(push.modelMatrix)', 'unity_MatrixV': 'material._RimUnity_View',
    'unity_MatrixInvV': 'inverse(material._RimUnity_View)',
    'glstate_matrix_projection': 'material._RimUnity_Projection',
    'unity_CameraProjection': 'material._RimUnity_Projection'
}
semantics = {'POSITION0': 'Position', 'NORMAL0': 'Normal', 'COLOR0': 'Color', 'TANGENT0': 'Tangent',
             'TEXCOORD0': 'TexCoord0', 'TEXCOORD1': 'TexCoord1', 'TEXCOORD2': 'TexCoord2'}


#两阶段采用相同的 std140 布局，纹理色彩空间由 RimUnity 绑定。
def layout(code, body):
    uniforms = {}
    textures = []
    for ty, name in re.findall(r'(?:UNITY_UNIFORM|uniform)\s+(\w+)\s+(\w+);', code):
        if not re.search(r'\b' + name + r'\b', body) or name in ('_GlobalMipBias', '_MainLightColor'):
            continue
        if ty == 'sampler2D':
            if name not in textures:
                textures.append(name)
        else:
            uniforms[name] = 'vec4' if ty in ('vec2', 'vec3') else ty
    for src, expr in matrices.items():
        if 'hlslcc_mtx4x4' + src + '[' in body and '_RimUnity_' in expr:
            uniforms[re.search(r'_RimUnity_\w+', expr)[0]] = 'mat4'
    for name in textures:
        uniforms['_RimUnitySrgb' + name] = 'float'
    #按对齐从大到小排列，std140 成员之间不需要额外填充。
    sizes = {'mat4':64, 'vec4':16, 'float':4}
    if set(uniforms.values()) - sizes.keys():
        raise ValueError(uniforms)
    #Waylith 普通材质块上限为 512 字节。扩展块紧随纹理，蒙皮再追加骨骼和权重。
    if sum(sizes[ty] for ty in uniforms.values()) > 512:
        block = f'layout(std140, set = 2, binding = {len(textures)+1}) readonly buffer _RimUnityMaterial'
    else:
        block = 'layout(set = 2, binding = 0, std140) uniform MaterialUniforms'
    lines = [block, '{']
    for ty in sizes:
        lines.extend(f'    {ty} {k};' for k, v in uniforms.items() if v == ty)
    if not uniforms:
        lines.append('    float _Unused;')
    lines.append('} material;')
    for i, name in enumerate(textures):
        lines.append(f'layout(set = 2, binding = {i+1}) uniform sampler2D {name};')
    lines += ['vec4 baSample(vec4 sampleValue, float srgb)', '{',
              '    vec3 c = sampleValue.rgb;',
              '    vec3 rgb = mix(c / 12.92, pow((c + .055) / 1.055, vec3(2.4)), greaterThan(c, vec3(.04045)));',
              '    return vec4(mix(c, rgb, srgb), sampleValue.a);', '}']
    return '\n'.join(lines), uniforms


#转换坐标、采样与材质访问，保留原片元公式及顶点变形计算。
def convert(body, uniforms):
    for name in uniforms:
        expr = 'material.' + name + ('.zwxy' if name.endswith('_ST') else '')
        body = re.sub(r'\b' + name + r'\b', expr, body)
    for name, expr in matrices.items():
        body = body.replace('hlslcc_mtx4x4' + name, expr)
    body = body.replace('_GlobalMipBias.x', '0.0').replace('_MainLightColor', 'vec4(1.0)')
    body = re.sub(r'(texture(?:Lod)?)\((\w+), ([\w.]+)([^)]*)\)',
                  r'baSample(\1(\2, vec2((\3).x, 1.0-(\3).y)\4), material._RimUnitySrgb\2)', body)
    #描边宽度从 GLES 正向深度还原到 Vulkan 反向深度。
    body = body.replace('u_xlat1.z + material._ProjectionParams.y', 'u_xlat1.w - material._ProjectionParams.y')
    body = body.replace('/ material._RimUnity_Projection[1].y;', '/ abs(material._RimUnity_Projection[1].y);')
    body = body.replace('(-material._OutlineZCorrection) * 2.0', 'material._OutlineZCorrection')
    return body.strip() + '\n'


#阿罗娜的普通脸和表情底脸共用皮肤程序，沿用原遮罩、亮面颜色和阴影颜色。
def face_light(body):
    body = body.replace('bool u_xlatb5;\n', '')
    start = body.index('    u_xlatb5 = u_xlat16_16>=vs_TEXCOORD4.w;')
    end = body.index('    u_xlat16_7.xyz = u_xlat16_7.xyz * _MxCharLightData.xxx + vs_TEXCOORD3.xyz;', start)
    return body[:start] + """    //从镜头略上方补光，侧脸和下巴随法线转向逐渐保留原阴影。
    vec3 fillDir = normalize(vs_TEXCOORD2.xyz + .20 * _MxCharLightDir.xyz);
    float facing = dot(normalize(vs_TEXCOORD1.xyz), fillDir);
    float fill = .92 * smoothstep(0.0, .72, facing);
    float keyLight = smoothstep(-.25, .25, u_xlat16_16 - vs_TEXCOORD4.w);
    u_xlat16_7.xyz = mix(vs_TEXCOORD4.xyz, _MxCharLightTone.xyz, mix(keyLight, 1.0, fill));
""" + body[end:]


#使用源程序的 varyings 统一分配接口位置。
@cache
def stages(ref, outline):
    code = program(ref, outline)
    parts = code.split('#ifdef FRAGMENT')
    bodies = [s[re.search(r'^(?:in |layout\(location)', s, re.M).start():s.rfind('#endif')] for s in parts]
    block, uniforms = layout(code, '\n'.join(bodies))
    #描边在顶点阶段采样主贴图，需要同时向两个阶段暴露采样器。
    for sampler in set(re.findall(r'\btexture(?:Lod)?\((\w+),', bodies[0])):
        declaration = f'uniform sampler2D {sampler};'
        block = block.replace(declaration, declaration + ' // @vertex')
    varyings = re.findall(r'^out \w+ (\w+);', bodies[0], re.M)
    #发丝高光在片元阶段使用物体朝向，宿主的推送常量只对顶点可见。
    if 'hlslcc_mtx4x4unity_ObjectToWorld' in bodies[1]:
        for j in range(3):
            axis = f'baAxis{j}'
            varyings.append(axis)
            bodies[0] = f'out vec4 {axis};\n' + bodies[0].replace('void main()\n{',
                'void main()\n{\n    ' + axis + f' = push.modelMatrix[{j}];')
            bodies[1] = f'in vec4 {axis};\n' + bodies[1].replace(f'hlslcc_mtx4x4unity_ObjectToWorld[{j}]', axis)
    tag = read(ref).m_ParsedForm.m_Name.split('/')[-1].replace(' ', '_') + ('_Outline' if outline else '')
    if tag == 'Skin':
        bodies[1] = face_light(bodies[1])
    if tag in ('FX_SHADER_AlphaBlend_2_Roz', 'FX_SHADER_Additive_0'):
        block = block.replace('} material;', '    float _BASquareFade; // @default = 0.0\n} material;')
        #透明混合只衰减透明度，加色混合直接衰减光量。
        channel = 'a' if tag == 'FX_SHADER_AlphaBlend_2_Roz' else 'rgb'
        square = ('if (material._BASquareFade > 0.0)\n    {\n'
                  '        vec2 edge = min(vs_TEXCOORD3.xy, 1.0 - vs_TEXCOORD3.xy);\n'
                  f'        SV_Target0.{channel} *= smoothstep(0.0, material._BASquareFade, min(edge.x, edge.y));\n    }}')
        bodies[1] = bodies[1].replace('return;', square + '\n    return;')
    if tag in ('FX_SHADER_Additive_0', 'FX_SHADER_AlphaBlend_Add'):
        block = block.replace('} material;', '    float _BAEdgeFade; // @default = 0.0\n} material;')
        #拖尾沿 U 轴展开，光柱和放射线沿 V 轴展开，只在横向两侧衰减。
        trail = tag == 'FX_SHADER_AlphaBlend_Add'
        axis = 'y' if trail else 'x'
        #预乘混合时 RGB 也要跟随粒子的生命周期透明度，否则拖尾消失后仍会发光。
        fade = 'SV_Target0.rgb *= vs_COLOR0.a * _Color.a;\n    ' if trail else ''
        fade += ('if (material._BAEdgeFade > 0.0)\n    {\n'
                 f'        float edge = min(vs_TEXCOORD3.{axis}, 1.0 - vs_TEXCOORD3.{axis});\n'
                 '        SV_Target0 *= smoothstep(0.0, material._BAEdgeFade, edge);\n    }')
        bodies[1] = bodies[1].replace('return;', fade + '\n    return;')
    if tag == 'RampTextured':
        block = block.replace('} material;', '    float _BAHalo2;\n    float _BAHalo5;\n} material;')
        bodies[0] = bodies[0].replace('in_POSITION0.', 'haloPosition.').replace('void main()\n{',
            'layout(location = 2) in vec4 halo2; // @vertex TexCoord4 required\n'
            'layout(location = 3) in vec4 halo5; // @vertex TexCoord5 required\n'
            'void main()\n{\n    vec4 haloPosition = in_POSITION0 + .01*(halo2*material._BAHalo2 + halo5*material._BAHalo5);')
    files = []
    for i, body in enumerate(bodies):
        header = ['#version 450']
        if i == 0:
            header += ['layout(push_constant) uniform Push { mat4 modelMatrix; } push;',
                       'layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } view;']
        for loc, (ty, name) in enumerate(re.findall(r'^in (\w+) in_(\w+);', body, re.M)):
            semantic = semantics[name]
            required = 'required' if semantic == 'Position' else 'optional'
            var = 'in_' + name
            header.append(f'layout(location = {loc}) in {ty} {var}; // @vertex {semantic} {required}')
            body = body.replace(f'in {ty} {var};', '')
        for loc, name in enumerate(varyings):
            body = re.sub(r'^((?:in|out) \w+ ' + name + r';)', rf'layout(location = {loc}) \1', body, flags=re.M)
        source = '\n'.join(header + [block, convert(body, uniforms)])
        files.append(save('Shader/' + tag + ('.vert.glsl', '.frag.glsl')[i], source.encode()))
    return files


#读取原材质驱动的剔除、深度和分离透明混合状态。
def shader(mat, outline=False, mouth=False):
    ref = mat.m_Shader
    parsed = read(ref).m_ParsedForm
    group = parsed.m_SubShaders[0]
    state = group.m_Passes[int(outline)].m_State
    floats = dict(mat.m_SavedProperties.m_Floats)
    def prop(p):
        return int(p.val if p.name == '<noninit>' else floats[p.name])
    modes = {0: 'Zero', 1: 'One', 2: 'DstColor', 3: 'SrcColor', 5: 'SrcAlpha', 10: 'OneMinusSrcAlpha'}
    rt = state.rtBlend0
    src, dst, sa, da = (modes[prop(x)] for x in (rt.srcBlend, rt.destBlend, rt.srcBlendAlpha, rt.destBlendAlpha))
    depth = prop(state.zTest)
    queue = mat.m_CustomRenderQueue
    if queue < 0:
        queue = {'Transparent': 3000, 'AlphaTest': 2450, 'Geometry': 2000}[dict(group.m_Tags.tags).get('QUEUE', 'Geometry')]
    #离屏相机同队列不按远近排序。底光、放射线、稀有度光框依次打底，最后用档案遮住背光。
    if mat.m_Name in ('FX_MAT_UIHDR 4_Gatch_R', 'FX_MAT_UIHDR 4_Gatch_SR', 'FX_MAT_UIHDR 4_Gatch_SSR'):
        queue = 3010
    #签名白幕盖过笔迹和星光。结算页以 3004 绘制卡面，先写模板和光柱，再画碎片和亮边。
    queue = {'FX_MAT_UIHDR 14':1000, 'FX_MAT_UIHDR 34':2950, 'FX_MAT_Fade':3201,
             'FX_MAT_SCN_Bulletline9_ui 2':3002, 'FX_MAT_UI_CardBeam':3003,
             'FX_MAT_UI_CardShard_Stencil_1':3005, 'FX_MAT_UI_CardShard':3006}.get(mat.m_Name, queue)
    vert, frag = stages(ref, outline)
    tag = vert.split('/')[1].split('.')[0] + '_' + str(queue) + '_' + ''.join(
        str(prop(x)) for x in [state.culling, state.zWrite, state.zTest, rt.srcBlend, rt.destBlend, rt.srcBlendAlpha, rt.destBlendAlpha])
    if mouth:
        tag += '_Mouth'
    rid = key('Shader', tag)
    if rid in shaders:
        return shaders[rid]
    desc = dict(key=rid, sourceName=parsed.m_Name, profile='world', vertexFile=vert, fragmentFile=frag,
        colorSpace='Linear', blend=(src, dst) != ('One', 'Zero'), srcColor=src, dstColor=dst, srcAlpha=sa, dstAlpha=da,
        renderQueue=queue, depthTest=depth not in (0, 8), depthWrite=bool(prop(state.zWrite)),
        depthCompare={0:'Disabled', 2:'Less', 3:'Equal', 4:'LessOrEqual', 8:'Always'}[depth],
        cull=['None','Front','Back'][prop(state.culling)])
    if parsed.m_Name.startswith('FX/Stencil/'):
        op = state.stencilOp
        desc.update(stencil=True, stencilRef=prop(state.stencilRef),
            stencilReadMask=prop(state.stencilReadMask), stencilWriteMask=prop(state.stencilWriteMask),
            stencilCompare={3:'Equal',7:'GreaterOrEqual'}[prop(op.comp)],
            stencilPass={0:'Keep',2:'Replace'}[prop(op.pass_)], colorWrite=prop(op.pass_) != 2)
    #口内保留原蒙皮和深度，单独采样脸图上的色块，避开面部高光与反向描边。
    if mouth:
        desc.update(cull='None', vertexFile='Shader/Mouth.vert.glsl', fragmentFile='Shader/Mouth.frag.glsl')
    elif not outline and any(p.m_State.m_Name == 'Outline' for p in group.m_Passes):
        desc['additionalPasses'] = [shader(mat, True)['text']]
    shaders[rid] = record('Shader', tag, parsed.m_Name, desc)
    return shaders[rid]


shaders = {}


#四个角色镜头的灯均跟随演出根节点上启用的主方向光。
@cache
def lighting():
    light = next(o for o in objects('Light') if o.m_Enabled)
    q = nodes[light.m_GameObject.m_PathID].m_LocalRotation
    x, y, z, w = q.x, q.y, q.z, q.w
    color = light.m_Color
    return dict(_MxCharLightDir=(-2*(x*z+w*y), -2*(y*z-w*x), 2*(x*x+y*y)-1, 0),
                _MxCharLightData=(light.m_Intensity, 1, 0, 0),
                _MxCharLightTone=(color.r, color.g, color.b, color.a))


#取落卡背景已有的柔光透明度贴图，保持粒子的原始颜色、发射轨迹和尺寸曲线。
@cache
def glow():
    src = next(o for o in env.objects if o.type.name == 'Material' and o.peek_name() == 'FX_MAT_UIHDR 50')
    return texture(dict(src.read().m_SavedProperties.m_TexEnvs)['_Texture'].m_Texture)


#压低高亮叠加层的能量，印刷卡面和普通角色材质保持原值。
def card_effect(name, fields, result_lines):
    def dim(amount):
        r, g, b, a = fields['_Color']
        fields['_Color'] = (r*amount, g*amount, b*amount, a)
    if result_lines:
        #直线沿 V 轴拉长，只取柔光图的水平中线，让亮度从中间向两侧递减。
        fields['_Texture'] = glow()
        fields['_Texture_ST'] = (1., 0., 0., .5)
        fields['_Multiply'] *= .8
    elif name in ('FX_MAT_UIHDR 45', 'FX_MAT_UIHDR 47', 'FX_MAT_UIHDR 56'):
        #签名时的放射线和翻面扫光用原包渐变图消隐两端，保留时间轴的颜色与缩放。
        fields['_Texture'] = glow()
        fields['_Float0'] *= .65
    elif name.startswith('FX_MAT_UIGchaPtcl_'):
        #保留原始方粒，只柔化边缘。普通档案的碎光弱于金色和粉色档案。
        fields['_BASquareFade'] = .24
        if name == 'FX_MAT_UIGchaPtcl_SSRare':
            dim(.16)
        else:
            r, g, b, a = fields['_Color0']
            fields['_Color0'] = (r, g, b, a*(.62 if name.endswith('_SRare') else .38))
            fields['_Float0'] *= .64
    elif name == 'FX_MAT_Trail':
        fields['_BAEdgeFade'] = .38
        fields['_Multiply'] *= .36
        dim(.17)
    elif name == 'FX_MAT_UIHDR 17':
        fields['_Multiply'] *= .45
        dim(.25)
    elif name == 'FX_MAT_UIHDR 34':
        fields['_BAEdgeFade'] = .48
        dim(.24)
    elif name == 'FX_MAT_UI_CardBeam':
        fields['_BAEdgeFade'] = 4./216.


#把源材质值与渲染状态写到独立模板，动画运行时只改副本。
@cache
def material(ref, mouth=False, result_lines=False):
    if not ref.m_PathID:
        return dict(kind='null')
    m = read(ref)
    props = m.m_SavedProperties
    fields = dict(shader=shader(m, mouth=mouth))
    if mouth:
        fields['_MainTex'] = texture(dict(props.m_TexEnvs)['_MainTex'].m_Texture)
        return resource('Material', str(ref.m_PathID) + '_Mouth', m.m_Name + '_Mouth', fields)
    #手游运行时的阴影色调与环境球谐不在预制体中，保留中性环境。
    if read(m.m_Shader).m_ParsedForm.m_Name.startswith('MX/'):
        fields.update(lighting(), _MxCharShadowTone=(1, 1, 1, 1))
        for channel in 'rgb':
            fields['unity_SHA' + channel] = (0, 0, 0, .1)
    fields.update(props.m_Floats)
    for name, v in props.m_Colors:
        fields[name] = (v.r, v.g, v.b, v.a)
    for name, t in props.m_TexEnvs:
        if t.m_Texture.m_PathID:
            fields[name] = texture(t.m_Texture)
        elif name == '_MainTex':
            fields[name] = dict(kind='null')
        fields[name + '_ST'] = (t.m_Scale.x, t.m_Scale.y, t.m_Offset.x, t.m_Offset.y)
    card_effect(m.m_Name, fields, result_lines)
    suffix = '_Result' if result_lines else ''
    return resource('Material', str(ref.m_PathID) + suffix, m.m_Name + suffix, fields)
