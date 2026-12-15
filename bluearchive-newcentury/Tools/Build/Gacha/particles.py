"""导出演出实际使用的粒子模块与曲线。"""
import math
from resources import members, mesh, xyz
from shaders import material
from source import nodes, path, read


#嵌套模块使用目标字段声明的类型。
def data(**values):
    return dict(kind='data', fields=members(values))


#保留阶跃关键帧的无穷切线。
def slope(v):
    return v if math.isfinite(v) else dict(kind='specialNumber', text='Infinity' if v > 0 else '-Infinity')


#还原粒子的常量、随机范围和样条。
def curve(c):
    def keys(k):
        return data(**{'.keys': [data(time=v['time'], value=v['value'], inTangent=slope(v['inSlope']),
            outTangent=slope(v['outSlope']), inWeight=v['inWeight'], outWeight=v['outWeight'],
            weightedMode=v['weightedMode']) for v in c[k]['m_Curve']]})
    mode = c['minMaxState']
    fields = dict(mode=mode, constantMin=c['minScalar'], constantMax=c['scalar'], curveMultiplier=c['scalar'])
    if mode in (1, 2):
        fields['curveMax'] = keys('maxCurve')
    if mode == 2:
        fields['curveMin'] = keys('minCurve')
    return data(**fields)


#渐变颜色和透明度使用独立的 16 位时间点。
def color(c):
    def gradient(g):
        colors = [data(color=tuple(g[f'key{i}'].values()), time=g[f'ctime{i}']/65535) for i in range(g['m_NumColorKeys'])]
        alphas = [data(alpha=g[f'key{i}']['a'], time=g[f'atime{i}']/65535) for i in range(g['m_NumAlphaKeys'])]
        return data(**{'.mode': g['m_Mode'], '.colorKeys': colors, '.alphaKeys': alphas})
    mode = c['minMaxState']
    values = dict(mode=mode, colorMin=tuple(c['minColor'].values()), colorMax=tuple(c['maxColor'].values()))
    if mode in (1, 3, 4):
        values['gradientMax'] = gradient(c['maxGradient'])
    if mode == 3:
        values['gradientMin'] = gradient(c['minGradient'])
    return data(**values)


#保持发射区域、轴向和原始网格形状。
def shape(s, original):
    if not s['enabled']:
        return data(enabled=False)
    f = {k:s[k] for k in ['angle','length','radiusThickness','randomDirectionAmount','sphericalDirectionAmount',
                          'randomPositionAmount','alignToDirection']}
    for k in ['position','rotation','scale']:
        f[k] = tuple(s['m_' + k.capitalize()].values())
    for k in ('arc','radius'):
        axis = s[k]
        f[k] = axis['value']
        f[k+'Mode'] = axis['mode']
        f[k+'Spread'] = axis['spread']
        f[k+'Speed'] = curve(axis['speed'])
    if s['type'] == 6:
        f.update(mesh=mesh(original.m_Mesh), meshShapeType=s['placementMode'], useMeshColors=s['m_UseMeshColors'])
    return data(shapeType=s['type'], **f)


#所有模块沿用同一个非游戏时钟，暂停地图时继续播放。
def particle(o):
    t = o.object_reader.read_typetree()
    initial = t['InitialModule']
    emit = t['EmissionModule']
    main = dict(duration=t['lengthInSec'], loop=t['looping'], prewarm=t['prewarm'], playOnAwake=t['playOnAwake'],
        simulationSpeed=t['simulationSpeed'], useUnscaledTime=True, startDelay=curve(t['startDelay']),
        startColor=color(initial['startColor']), maxParticles=initial['maxNumParticles'],
        startSize3D=initial['size3D'], startRotation3D=initial['rotation3D'], scalingMode=t['scalingMode'],
        flipRotation=initial['randomizeRotationDirection'], simulationSpace=0 if t['moveWithTransform'] else 1)
    for k in ('startLifetime','startSpeed','startSize','startSizeY','startSizeZ','startRotation',
              'startRotationX','startRotationY','gravityModifier'):
        main[k] = curve(initial[k])
    main.update(startSizeX=main['startSize'], startRotationZ=main['startRotation'])
    bursts = [data(time=b['time'], count=curve(b['countCurve']), repeatInterval=b['repeatInterval'],
        **{'.cycleCount':b['cycleCount'], '.probability':b['probability']}) for b in emit['m_Bursts']]
    emission = data(enabled=emit['enabled'], rateOverTime=curve(emit['rateOverTime']),
                    rateOverDistance=curve(emit['rateOverDistance']), bursts=bursts)
    modules = dict(main=data(**main), emission=emission, shape=shape(t['ShapeModule'], o.ShapeModule))
    s = t['SizeModule']
    if s['enabled']:
        modules['sizeOverLifetime'] = data(enabled=True, separateAxes=s['separateAxes'], size=curve(s['curve']),
                                            x=curve(s['curve']), y=curve(s['y']), z=curve(s['z']))
    c = t['ColorModule']
    if c['enabled']:
        modules['colorOverLifetime'] = data(enabled=True, color=color(c['gradient']))
    r = t['RotationModule']
    if r['enabled']:
        modules['rotationOverLifetime'] = data(enabled=True, separateAxes=r['separateAxes'],
                                                x=curve(r['x']), y=curve(r['y']), z=curve(r['curve']))
    #卡框碎片的速度旋转使用随机常量角速度，直接等价为生命周期旋转。
    speed = t['RotationBySpeedModule']
    if speed['enabled']:
        if r['enabled'] or speed['separateAxes'] or speed['curve']['minMaxState'] != 3:
            raise ValueError('卡框的速度旋转不再是常量区间')
        modules['rotationOverLifetime'] = data(enabled=True, separateAxes=False, z=curve(speed['curve']))
    v = t['VelocityModule']
    if v['enabled']:
        modules['velocityOverLifetime'] = data(enabled=True, space=int(v['inWorldSpace']),
                                               **{k:curve(x) for k,x in v.items() if type(x) == dict})
    limit = t['ClampVelocityModule']
    if limit['enabled']:
        modules['limitVelocityOverLifetime'] = data(enabled=True, space=int(limit['inWorldSpace']),
            separateAxes=limit['separateAxis'], limit=curve(limit['magnitude']), drag=curve(limit['drag']),
            limitX=curve(limit['x']), limitY=curve(limit['y']), limitZ=curve(limit['z']), dampen=limit['dampen'],
            multiplyDragByParticleSize=limit['multiplyDragByParticleSize'],
            multiplyDragByParticleVelocity=limit['multiplyDragByParticleVelocity'])
    uv = t['UVModule']
    if uv['enabled']:
        modules['textureSheetAnimation'] = data(enabled=True, numTilesX=uv['tilesX'], numTilesY=uv['tilesY'],
            cycleCount=uv['cycles'], animation=uv['animationType'], rowMode=uv['rowMode'], rowIndex=uv['rowIndex'],
            frameOverTime=curve(uv['frameOverTime']), startFrame=curve(uv['startFrame']))
    tr = t['TrailModule']
    if tr['enabled']:
        modules['trails'] = data(enabled=True, lifetime=curve(tr['lifetime']), widthOverTrail=curve(tr['widthOverTrail']),
            colorOverLifetime=color(tr['colorOverLifetime']), colorOverTrail=color(tr['colorOverTrail']),
            **{k:tr[k] for k in ['mode','ratio','minVertexDistance','textureMode','ribbonCount','worldSpace',
                'dieWithParticles','sizeAffectsWidth','sizeAffectsLifetime','inheritParticleColor','splitSubEmitterRibbons']})
    return modules


#主粒子与拖尾拥有独立的材质和混合状态。
def renderer(o):
    ref = o.m_Materials[0]
    name = read(ref).m_Name if ref.m_PathID else None
    #阿罗娜和落卡镜头共用直线材质，仅给落卡镜头绑定独立的柔边版本。
    result_lines = name == 'FX_MAT_UIHDR 10' and '/GachatTimeline_Result' in path(nodes[o.m_GameObject.m_PathID])
    fields = dict(sharedMaterial=material(ref, result_lines=result_lines), renderMode=o.m_RenderMode, alignment=o.m_RenderAlignment,
                  sortMode=o.m_SortMode, lengthScale=o.m_LengthScale, velocityScale=o.m_VelocityScale,
                  pivot=xyz(o.m_Pivot), flip=xyz(o.m_Flip), allowRoll=o.m_AllowRoll)
    if len(o.m_Materials) > 1:
        fields['trailMaterial'] = material(o.m_Materials[1])
    #相机画布按面片最长投影等比限幅，半屏上限会连同卡框光柱的宽度一起缩小。
    if name == 'FX_MAT_UI_CardBeam':
        fields['maxParticleSize'] = 1.
    return fields
