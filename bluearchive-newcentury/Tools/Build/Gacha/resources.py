"""把演出使用的网格、贴图和声音写进独立的 RimUnity 清单。"""
import gzip
import json
import re
from functools import cache
from UnityPy.helpers.MeshHelper import MeshHandler
from source import output, read

records = {}
face_meshes = {'OL_Arona_Orignal_Face', 'OL_Arona_Original_FaceBase'}


#按相对路径保存资源，压缩重复度高的层级和网格数据。
def save(file, data):
    target = output / file
    target.parent.mkdir(parents=True, exist_ok=True)
    if not isinstance(data, bytes):
        data = json.dumps(data, allow_nan=False, ensure_ascii=False, separators=(',', ':')).encode()
    if file.endswith('.gz'):
        data = gzip.compress(data, compresslevel=5, mtime=0)
    target.write_bytes(data)
    return file


#资源 ID 同时用于着色器注册，避免与其它模组的同名材质冲突。
def key(kind, tag):
    return 'BANW_Gacha_' + kind + '_' + str(tag).replace('-', 'n')


#生成资源引用及可查询的逻辑路径。
def record(kind, tag, name, data, *, path=None, packed=False):
    rid = key(kind, tag)
    file = f'{kind}/{tag}.json' + ('.gz' if packed else '')
    records[rid] = dict(id=rid, name=name, type=kind, path=path or rid, file=save(file, data))
    return dict(kind='asset', text=rid)


#按 RimUnity 的成员编码保留整数及数组类型。
def value(v):
    if isinstance(v, dict):
        return v
    if isinstance(v, str):
        return dict(kind='string', text=v)
    if isinstance(v, bool):
        return dict(kind='bool', number=int(v))
    if isinstance(v, int):
        return dict(kind='integer', text=str(v))
    if isinstance(v, float):
        return dict(kind='number', number=v)
    if isinstance(v, tuple):
        return dict(kind='vector', vector=v)
    if isinstance(v, list):
        return dict(kind='array', items=[value(x) for x in v])
    raise ValueError(v)


#以点开头的键使用属性赋值。
def members(fields):
    return [dict(name=k.lstrip('.'), property=k.startswith('.'), value=value(v)) for k, v in fields.items()]


#写入普通资源描述。
def resource(kind, tag, name, fields, **options):
    return record(kind, tag, name, dict(name=name, type=kind, members=members(fields)), **options)


#保留 Unity 局部坐标，转换时不做右手系翻转。
def xyz(v):
    return (v.x, v.y, v.z)


#两套脸的口腔和牙齿都独占脸图左下的三块色样。分出内侧面，保留原 UV、权重和眼睛槽位。
def split_mouth(submeshes, uv):
    skin, mouth = [], []
    indices = submeshes[0]
    for i in range(0, len(indices), 3):
        triangle = indices[i:i+3]
        interior = all(uv[j][0] < 12/256 and uv[j][1] < 48/256 for j in triangle)
        (mouth if interior else skin).extend(triangle)
    if not mouth:
        raise ValueError('阿罗娜脸图中没有找到口腔色样对应的三角面')
    submeshes[0] = skin
    submeshes.append(mouth)


#从原包恢复顶点、子网格、各套 UV 和 GPU 骨骼权重。
@cache
def mesh(ref):
    if not ref.m_PathID:
        return dict(kind='null')
    if ref.m_PathID == 10210:
        #Unity 内置 Quad，原包只保存了内置网格编号。
        return resource('Mesh', 'Quad', 'Quad', {
            '.vertices': [(-.5, -.5, 0), (.5, -.5, 0), (-.5, .5, 0), (.5, .5, 0)],
            '.normals': [(0, 0, -1)] * 4, '.uv': [(0, 0), (1, 0), (0, 1), (1, 1)],
            'submeshes': [[0, 2, 1, 2, 3, 1]]})
    src = read(ref)
    m = MeshHandler(src)
    m.process()
    fields = {'.vertices': m.m_Vertices, 'submeshes': [[v for tri in sub for v in tri] for sub in m.get_triangles()]}
    if src.m_Name in face_meshes:
        split_mouth(fields['submeshes'], m.m_UV0)
    for k, channel in [('.normals', m.m_Normals), ('.tangents', m.m_Tangents), ('.colors32', m.m_Colors)]:
        if channel:
            fields[k] = channel
    uvs = []
    for i in range(6):
        channel = getattr(m, 'm_UV' + str(i), None)
        if channel:
            while len(uvs) < i:
                uvs.append([])
            uvs.append([(tuple(uv) + (0, 0, 0, 0))[:4] for uv in channel])
    #光环演出只有第 2 和第 5 个形态参与插值，保留源顶点增量供着色器使用。
    if src.m_Name == 'Arona_Original_Halo':
        while len(uvs) < 4:
            uvs.append([])
        for n in ('2','5'):
            channel = next(c for c in src.m_Shapes.channels if c.name == n)
            frame = src.m_Shapes.shapes[channel.frameIndex]
            delta = [(0,0,0,0)] * m.m_VertexCount
            for v in src.m_Shapes.vertices[frame.firstVertex:frame.firstVertex + frame.vertexCount]:
                delta[v.index] = xyz(v.vertex) + (0,)
            uvs.append(delta)
    fields['uvChannels'] = uvs
    if src.m_BindPose:
        fields['.bindposes'] = [tuple(getattr(p, f'e{r}{c}') for c in range(4) for r in range(4)) for p in src.m_BindPose]
        counts, indices, weights = [], [], []
        #刚性单骨骼网格只存索引，唯一权重为一。
        values = m.m_BoneWeights
        if values is None and len(src.m_BindPose) == 1:
            values = [(1.0,)] * len(m.m_Vertices)
        for joints, influences in zip(m.m_BoneIndices, values, strict=True):
            pairs = [(i, w) for i, w in zip(joints, influences) if w > 0]
            counts.append(len(pairs))
            for i, w in pairs:
                indices.append(i)
                weights.append(w)
        fields.update(skinCounts=counts, skinIndices=indices, skinWeights=weights)
    return resource('Mesh', ref.m_PathID, src.m_Name, fields, packed=True)


#原包使用移动端压缩格式，解码为无损 PNG，沿用采样和寻址设置。
@cache
def texture(ref):
    src = read(ref)
    code = ref.m_PathID
    file = f'Texture2D/{code}.png'
    (output / 'Texture2D').mkdir(parents=True, exist_ok=True)
    src.image.save(output / file)
    settings = src.m_TextureSettings
    return resource('Texture2D', code, src.m_Name, dict(file=file, linear=src.m_ColorSpace == 0,
        wrapMode=settings.m_WrapU, filterMode=settings.m_FilterMode, mipmapCount=src.m_MipCount,
        anisoLevel=settings.m_Aniso))


#导出导演轨道实际引用的音效，避免混入同名卡池宣传片。
@cache
def sound(ref):
    clip = read(ref)
    [(filename, payload)] = list(clip.samples.items())
    tag = re.sub(r'\W', '_', clip.m_Name)
    file = save('AudioClip/' + tag + '.' + filename.rsplit('.', 1)[1], payload)
    resource('AudioClip', tag, clip.m_Name, dict(file=file), path='Audio/' + tag)
    return tag
