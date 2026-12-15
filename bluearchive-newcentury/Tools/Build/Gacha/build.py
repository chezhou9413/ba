"""用 python -B build.py <BA-3.0.2-73 目录> 从原包生成 RimWorld 1.7 的抽卡演出。"""
from collections import Counter
from math import cos, tan
from source import stages, read, name, nodes, children, env, item, objects
from resources import members, mesh, record, records, save, xyz, key, face_meshes
from shaders import material
from particles import particle, renderer, data
from timeline import sequences
from cards import bounds, cards, widgets


#将预制体局部引用写成稳定的变换 ID。
def transform(ref):
    return dict(kind='object', text='t'+str(ref.m_PathID)) if ref.m_PathID else dict(kind='null')


#保留原始相机和网格。没有骨骼的光环单独使用顶点形态输入。
def components(tr):
    result = []
    def add(kind, fields, enabled=True):
        result.append(dict(id=f'{tr.object_reader.path_id}_{kind}', type='RimUnity.'+kind,
                           enabled=bool(enabled), members=members(fields)))
    for part in read(tr.m_GameObject).m_Component:
        ref = part.component
        kind = ref.type.name
        if kind == 'Camera':
            c = read(ref)
            color = c.m_BackGroundColor
            add(kind, {'.fieldOfView':c.field_of_view, '.nearClipPlane':c.near_clip_plane, '.farClipPlane':c.far_clip_plane,
                       '.backgroundColor':(color.r,color.g,color.b,color.a), '.orthographic':c.orthographic,
                       '.orthographicSize':c.orthographic_size, '.allowHDR':True, '.depth':-100., '.cullingMask':1<<30})
        elif kind == 'MeshFilter':
            add(kind, dict(sharedMesh=mesh(read(ref).m_Mesh)))
        elif kind in ('SkinnedMeshRenderer','MeshRenderer'):
            o = read(ref)
            fields = dict(sharedMaterials=[material(m) for m in o.m_Materials])
            if kind == 'SkinnedMeshRenderer':
                if read(o.m_Mesh).m_Name in face_meshes:
                    fields['sharedMaterials'].append(material(o.m_Materials[0], mouth=True))
                if not o.m_Bones:
                    add('MeshFilter', dict(sharedMesh=mesh(o.m_Mesh)))
                    kind = 'MeshRenderer'
                else:
                    #开场平板只有 Point054 一个绑定，末尾还有四个空槽。
                    count = len(read(o.m_Mesh).m_BindPose)
                    bones = o.m_Bones[:count]
                    if len(bones) != count or not all(b.m_PathID for b in bones) or any(b.m_PathID for b in o.m_Bones[count:]):
                        raise ValueError('骨骼数量不符：' + name(tr))
                    bounds = xyz(o.m_AABB.m_Center) + tuple(v*2 for v in xyz(o.m_AABB.m_Extent))
                    fields.update(sharedMesh=mesh(o.m_Mesh), rootBone=transform(o.m_RootBone),
                                  bones=list(map(transform,bones)), localBounds=bounds)
            add(kind, fields, o.m_Enabled)
        elif kind == 'ParticleSystem':
            add(kind, particle(read(ref)))
        elif kind == 'ParticleSystemRenderer':
            add(kind, renderer(read(ref)), read(ref).m_Enabled)
        elif kind == 'TrailRenderer':
            #手写输入保留在纸面局部空间，确认时直接转移到翻面镜头。
            trail = read(ref)
            p = trail.m_Parameters
            width = [data(time=k.time, value=k.value, inTangent=k.inSlope, outTangent=k.outSlope)
                     for k in p.widthCurve.m_Curve]
            add('LineRenderer', dict(sharedMaterials=[material(m) for m in trail.m_Materials],
                useWorldSpace=False, alignment=p.alignment, textureMode=p.textureMode,
                numCapVertices=p.numCapVertices, numCornerVertices=p.numCornerVertices,
                widthCurve=data(**{'.keys':width}), widthMultiplier=p.widthMultiplier))
    return result


#保留相同的层级与组件顺序，根节点由演出或翻牌事件激活。
def node(tr, root, layer):
    go = read(tr.m_GameObject)
    rot = tr.m_LocalRotation
    return dict(id=str(tr.m_GameObject.m_PathID), transformId='t'+str(tr.object_reader.path_id),
        parent=None if tr is root else str(read(tr.m_Father).m_GameObject.m_PathID), name=go.m_Name, layer=layer,
        active=tr is not root and bool(go.m_IsActive), position=xyz(tr.m_LocalPosition),
        rotation=xyz(rot)+(rot.w,), scale=xyz(tr.m_LocalScale), components=components(tr))


#光柱绕自身中心旋转，按卡框的水平截宽反推面片宽度，保留上下渐变的长宽比。
def fit_beam(parts, path, group):
    _, (cx, cy), (width, _) = bounds(parts['Front/Base/Line'])
    parent, px, py = parts[path + '/Particle System']
    beam, _, _ = parts[path + '/Particle System/Particle System (2)']
    emitter = next(read(c.component) for c in read(beam.m_GameObject).m_Component
                   if c.component.type.name == 'ParticleSystem')
    angle = emitter.InitialModule.startRotation.scalar
    scale = parent.m_LocalScale
    local = beam.m_LocalPosition
    x = cx + (py + local.y*scale.y - cy)*tan(angle)
    #两侧各留四个设计像素作柔边，让光柱的实色部分与卡边相接。
    factor = (width + 8)*cos(angle) / (scale.x * emitter.InitialModule.startSize.scalar)
    target = next(t for t in group if t['id'] == str(beam.m_GameObject.m_PathID))
    target['position'] = ((x - px)/scale.x, local.y, local.z)
    target['scale'] = (factor, factor, 1.)


#结算卡框来自独立的学生卡预制体，使用界面图层。
def frames():
    def descendants(t):
        yield t
        for child in t.m_Children:
            yield from descendants(read(child))

    objects = env.container[item].assetsfile.objects.values()
    card = next(o.read() for o in objects if o.type.name == 'Transform' and name(o.read()) == 'UIGachaItem')
    parts = widgets(card)
    for rank in ('SR', 'SSR'):
        tag = 'FX_UI_' + rank + 'CardFrame'
        path = f'Front/Info/{rank}/{tag}'
        root, x, y = parts[path]
        group = [node(t, root, 5) for t in descendants(root)]
        #运行时卡框直接挂在卡片上，把原来的稀有度父节点位移合入根节点。
        group[0]['position'] = (x, y, root.m_LocalPosition.z)
        fit_beam(parts, path, group)
        record('Prefab', tag, tag, dict(nodes=group), packed=True, path='Frame/' + rank)


#演出阶段分开加载，单抽不会实例化十连卡槽。
def export(tag, director):
    root = nodes[director.m_GameObject.m_PathID]
    group = list(children(root))
    index = {t.m_GameObject.m_PathID:i for i,t in enumerate(group)}
    items = []
    target = -1
    weight = 0
    for tr in group:
        go = read(tr.m_GameObject)
        items.append(node(tr, root, 30))
        for part in go.m_Component:
            ref = part.component
            if ref.type.name == 'LookAtConstraint':
                look = read(ref)
                if look.m_Enabled and look.m_IsContraintActive:
                    target = index[read(look.m_Sources[0].sourceTransform).m_GameObject.m_PathID]
            if ref.type.name == 'MonoBehaviour' and read(read(ref).m_Script).m_Name == 'Volume':
                weight = read(ref).weight
    record('Prefab',tag,tag,dict(nodes=items),packed=True,path='Stage/'+tag)
    directors = sequences(index)
    save(f'Motion/{tag}.json.gz', dict(duration=read(director.m_PlayableAsset).m_FixedDuration,
            target=target, volume=weight, sequences=directors))
    print(tag,len(items),'个节点',len(directors),'条时间轴')


#签名脚本的笔触、发光、书写区域与间隔均取自演出预制体。
def signature():
    script = next(t for t in objects('MonoBehaviour') if read(t.m_Script).m_Name == 'GachaSignature')
    root = nodes[read(script.trailTemplate).m_GameObject.m_PathID]
    trail = objects('TrailRenderer')[0]
    collider = next(t for t in objects('BoxCollider') if name(nodes[t.m_GameObject.m_PathID]) == 'SignPaperCollider')
    record('Prefab', 'Stroke', 'GachaSignature', dict(nodes=[node(t, root, 30) for t in children(root)]),
           packed=True, path='Stroke')
    save('Motion/Signature.json', dict(halfWidth=collider.m_Size.x/2, halfHeight=collider.m_Size.z/2,
        center=collider.m_Center.z, spacing=trail.m_MinVertexDistance, timeout=script.TimeoutSec,
        interval=script.MaxInputIntervalSec, limit=script.MaxStrokeIndex, delay=script.AfterSignDelay))


#离屏画面的色差和显示转换由画布完成。
def display():
    desc = dict(key=key('Shader','Display'), sourceName='BANW/GachaDisplay', profile='world',
        vertexFile='Shader/Display.vert.glsl', fragmentFile='Shader/Display.frag.glsl',
        blend=False, depthTest=False, depthWrite=False, cull='None', renderQueue=3005)
    record('Shader','Display','Display',desc,path='Display')


if __name__ == '__main__':
    for tag, pd in sorted(stages.items()):
        export(tag.removeprefix('GachatTimeline_'), pd)
    frames()
    cards()
    signature()
    display()
    save('catalog.json',dict(formatVersion=1,owner='BANW_Gacha',assets=list(records.values())))
    print(Counter(item['type'] for item in records.values()))
