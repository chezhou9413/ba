"""把导演绑定和分段三次曲线采样为各场次的本地轨道。"""
import re
import struct
from functools import cache
from zlib import crc32
from source import children, directors, name, nodes, path, read
from resources import sound

#原片使用 30 帧时间基，位姿和材质在运行时按相邻采样插值。
fps = 30


#Unity StreamedClip 以帧为单位存储曲线索引和四个系数。
@cache
def samples(ref):
    clip = read(ref)
    data = clip.m_MuscleClip.m_Clip.data
    stream = data.m_StreamedClip
    if data.m_DenseClip.m_CurveCount:
        raise ValueError('抽卡片段包含非流式曲线：' + clip.m_Name)
    tracks = [[] for _ in range(stream.curveCount)]
    raw = struct.pack(f'<{len(stream.data)}I', *stream.data)
    pos = 0
    while pos < len(raw):
        time, count = struct.unpack_from('<fi', raw, pos)
        pos += 8
        for _ in range(count):
            index, a, b, c, d = struct.unpack_from('<i4f', raw, pos)
            tracks[index].append((time, a, b, c, d))
            pos += 20
    length = round(clip.m_MuscleClip.m_StopTime * fps) + 1
    result = []
    for keys in tracks:
        series = []
        i = 0
        for frame in range(length):
            now = frame / fps
            while i+1 < len(keys) and keys[i+1][0] <= now + 1e-5:
                i += 1
            time, a, b, c, d = keys[i]
            x = max(0, now - time)
            series.append(((a*x+b)*x+c)*x+d if time > -1e10 else d)
        result.append(series)
    result.extend([[v]*length for v in data.m_ConstantClip.data])
    bindings = []
    start = 0
    for k in clip.m_ClipBindingConstant.genericBindings:
        width = (0,3,4,3,3)[k.attribute] if k.typeID == 4 else 1
        bindings.append((k, result[start:start+width]))
        start += width
    if start != len(result):
        raise ValueError(f'{clip.m_Name} 曲线数量不符 {start} / {len(result)}')
    return bindings


#CRC32 与源动画的属性绑定一致，材质高四位保存分量与数值类型。
def hashed(s):
    return crc32(s.encode())


names = {hashed(s) & 0xfffffff:s for s in (
    '_Color0 _Color _Tint _SubTex_ST _Texture_ST _TEX1_ST _TEX2_ST _Float0 _Multiply _GlowStrength '
    '_FromHaloIndex Maintex_Tilling Maintex_Offset Mask_Offset Mask_Tilling Color_D20A2F66 '
    'Vector2_32EDBDC4 Vector2_238296F2 Vector2_3E57B019 Vector2_19C008D3 Vector1_F39FD680').split()}
camera = {hashed('m_BackGroundColor.'+letter):index for index,letter in enumerate('rgba')}
initial = {hashed('InitialModule.'+key+'.'+suffix):(key, i) for key in ('startLifetime','startSpeed','startSize','startSizeY')
           for i,suffix in enumerate(('minScalar','scalar'))}
initial.update({hashed('InitialModule.startColor.'+key+'.'+letter):(key,i) for key in ('minColor','maxColor')
                for i,letter in enumerate('rgba')})


#指定每个有效绑定的运行时分量；不启用手游音频监听器。
def channel(k):
    attr = k.attribute
    if k.typeID == 4:
        return ('','position','rotation','scale','euler')[attr], 0
    if k.typeID == 1:
        return 'active', 0
    if k.typeID == 20:
        return ('fov', 0) if k.customType == 37 else ('background', camera[attr])
    if k.customType == 36:
        return 'roll', 0
    if k.customType == 22:
        prop = names[attr & 0xfffffff]
        return ('float:' if attr & 0x80000000 else 'vector:') + prop, (attr >> 28) & 3
    if k.customType == 20:
        return 'float:' + {450215437:'_BAHalo2', 2226203566:'_BAHalo5'}[attr], 0
    if k.customType == 27:
        return initial[attr]
    if k.typeID == 114 and attr == hashed('weight'):
        return 'volume', 0
    if k.typeID == 23 and attr == hashed('m_Enabled'):
        return 'visible', 0
    if k.typeID == 25:
        return None, 0
    raise ValueError((k.typeID,attr,k.customType))


#覆盖轨道继承父轨道上的 Animator 绑定。
def animation_clips(track):
    if track.m_Muted:
        return
    if track.m_InfiniteClip.m_PathID:
        yield track.m_InfiniteClip, 0, 0, 1.0
    for c in track.m_Clips:
        yield read(c.m_Asset).m_Clip, c.m_Start, c.m_ClipIn, c.m_TimeScale
    for child in track.m_Children:
        yield from animation_clips(read(child))


#显示色在写入浮点画面前转为线性值，超出白色的发光强度保留原值。
def linear_color(x):
    if x >= 1:
        return x
    return x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4


#丢弃预制体内已被作者移除的目标，不能把同名曲线套到其它骨骼上。
def motion(pd, index):
    timeline = read(pd.m_PlayableAsset)
    stage = name(nodes[pd.m_GameObject.m_PathID])
    #出彩入场和等待签名共用蓝紫渐变、粉色菱框和签名区斜条。
    ssr_sign = stage in ('GachatTimeline_Signature_Intro_SSR', 'GachatTimeline_Signature_Waitkey_SSR')
    decode_colors = ssr_sign or stage.startswith(('GachatTimeline_Signature_ConFirm', 'GachatTimeline_Result'))
    background_nodes = ('Ball2', 'Rect') if ssr_sign else ('Ball2', 'BG_Ball')
    tracks = {t.m_PathID:t for t in timeline.m_Tracks}
    for pair in pd.m_SceneBindings:
        if pair.key.m_PathID not in tracks or not pair.value.m_PathID:
            continue
        track = read(tracks[pair.key.m_PathID])
        if not hasattr(track, 'm_InfiniteClip'):
            continue
        root = nodes[read(pair.value).m_GameObject.m_PathID]
        by_hash = {hashed(path(tr,root)):tr.m_GameObject.m_PathID for tr in children(root)}
        for ref, start, begin, speed in animation_clips(track):
            for binding, curves in samples(ref):
                target = by_hash.get(binding.path)
                if target is None:
                    continue
                kind, component = channel(binding)
                if not kind:
                    continue
                first = round(begin * fps)
                values = [list(v) for v in zip(*curves)][first:]
                if speed != 1:
                    values = [values[round(i*speed)] for i in range(int((len(values)-1)/speed)+1)]
                if decode_colors and component < 3 and (kind == 'background' or
                        (kind == 'vector:_Color0' and name(nodes[target]) in background_nodes) or
                        (ssr_sign and kind == 'vector:Color_D20A2F66' and name(nodes[target]) == 'SignHere')):
                    values = [[linear_color(row[0])] for row in values]
                while len(values)>1 and values[-1] == values[-2]:
                    values.pop()
                yield dict(node=index[target], kind=kind, component=component, start=round(start*fps),
                           values=[x for row in values for x in row])


#普通脸有眼窝和虹膜，表情底脸会封住眼窝。用表情片骨骼的伸出位置选择唯一的脸。
def face_tracks(tracks, index):
    by_name = {name(nodes[gid]):i for gid, i in index.items()}
    curves = {(t['node'], t['kind']):t['values'] for t in tracks}
    face = curves[by_name['Arona_Orignal_Face'], 'active']
    base = curves[by_name['Arona_Original_FaceBase'], 'active']
    expressions = []
    for i in range(1, 4):
        active = curves[by_name[f'Arona_Original_FaceEmo{i:02}'], 'active']
        position = curves[by_name[f'Point{58+i:03}'], 'position']
        depths = position[1::3]
        for frame in range(len(active)):
            if abs(depths[min(frame, len(depths)-1)]) > .001:
                active[frame] = 0.
        #显隐由阶跃轨道负责，避免切换前一帧插值把表情片拉回脸内。
        position[1::3] = [0.] * len(depths)
        expressions.append(active)
    for frame in range(len(face)):
        if any(active[frame] for active in expressions):
            face[frame] = 0.
        else:
            base[frame] = 0.


#按本次场景的导演引用读出控制区间和音效，子导演由对应卡槽决定。
def timeline(pd, index):
    root = nodes[pd.m_GameObject.m_PathID]
    asset = read(pd.m_PlayableAsset)
    controls = []
    audio = []
    exposed = dict(pd.m_ExposedReferences.m_References)
    for tr in map(read, asset.m_Tracks):
        if tr.m_Muted:
            continue
        for clip in tr.m_Clips:
            item = read(clip.m_Asset)
            if hasattr(item, 'sourceGameObject'):
                target = exposed[item.sourceGameObject.exposedName].m_PathID
                if target:
                    controls.append(dict(node=index[target], start=clip.m_Start, end=clip.m_Start+clip.m_Duration))
            if hasattr(item, 'AudioData'):
                settings = item.AudioData
                for ref in settings.AudioClips:
                    if ref.m_PathID:
                        audio.append(dict(name=sound(ref), start=clip.m_Start+settings.Delay, volume=settings.Volume,
                                          pitch=settings.Pitch))
    slot = re.search(r'/Card(\d+)/(R|SR|SSR)/',path(root))
    tracks = list(motion(pd,index))
    if name(root).startswith('GachatTimeline_Arona'):
        face_tracks(tracks, index)
    return dict(slot=int(slot[1]) if slot else 0, rank=len(slot[2]) if slot else 0, node=index[pd.m_GameObject.m_PathID],
                controls=controls, audio=audio, tracks=tracks)


#主导演和嵌套卡片、光环共用场景内节点索引。
def sequences(index):
    return [timeline(directors[i], index) for i in index if i in directors]
