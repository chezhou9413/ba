"""从原包 UIGachaItem 提取卡背、边框、星标与首获标记的界面网格。"""
import math
from source import env, item, read, name
from resources import texture, save


#按结算卡预制体的相对路径保留父级位移，不带入整个手游界面的缩放。
def widgets(root):
    result = {}
    def visit(node, path, x, y):
        for p in node.m_Children:
            t = read(p)
            pos = t.m_LocalPosition
            key = (path + '/' + name(t)).lstrip('/')
            result[key] = t, x + pos.x, y + pos.y
            visit(t, key, x + pos.x, y + pos.y)
    visit(root, '', 0., 0.)
    return result


#NGUI 图集原点在左上，精灵矩形和局部 UV 原点在左下。
def sprite_rect(widget, sprite):
    atlas = read(widget.mAtlas)
    ref = dict(read(atlas.material).m_SavedProperties.m_TexEnvs)['_MainTex'].m_Texture
    tex = read(ref)
    s = next(entry for entry in atlas.mSprites if entry.name == sprite)
    rect = (s.x, tex.m_Height-s.y-s.height, s.width, s.height)
    return ref, rect, (s.borderLeft, s.borderBottom, s.borderRight, s.borderTop)


#把不同锚点的原包控件换到同一个卡片中心坐标系。
def bounds(entry):
    tr, x, y = entry
    widget = read(read(tr.m_GameObject).m_Component[1].component)
    w, h = widget.mWidth * tr.m_LocalScale.x, widget.mHeight * tr.m_LocalScale.y
    x += (.5 - widget.mPivot % 3 / 2) * w
    y += (widget.mPivot // 3 / 2 - .5) * h
    return widget, (x, y), (w, h)


#保留圆角的九宫格切片、斜边、上下渐变以及翻转方向。
def geometry(entry, center=None, size=None):
    widget, origin, dimensions = bounds(entry)
    x, y = center or origin
    if hasattr(widget, 'mAtlas'):
        ref, (px, py, width, height), border = sprite_rect(widget, widget.mSpriteName)
        tex = read(ref)
        u, v, du, dv = px / tex.m_Width, py / tex.m_Height, width / tex.m_Width, height / tex.m_Height
    else:
        ref, border = widget.mTexture, (0, 0, 0, 0)
        u, v, du, dv = 0., 0., 1., 1.
    tex = read(ref)
    w, h = widget.mWidth, widget.mHeight
    width, height = size or dimensions
    sx, sy = width / w, height / h
    #底板、顶部渐变和星级条的普通 UISprite 也带有同一斜角。
    angle = math.tan(math.radians(widget.inclineAngle))
    tint = widget.mColor
    def color(value):
        return [getattr(tint, c) * (getattr(value, c) if widget.mApplyGradient else 1.) for c in 'rgba']
    top, bottom = color(widget.mGradientTop), color(widget.mGradientBottom)
    def cuts(length, a, b, size, start, span, flip):
        start, span = (start + span, -span) if flip else (start, span)
        axis = [(0, start), (length, start + span)]
        if widget.mType == 1:
            if flip:
                a, b = b, a
            unit = (-1 if flip else 1) / size
            axis[1:1] = [(a, start + a*unit), (length-b, start+span-b*unit)]
        return axis
    left, down, right, up = border
    xs = cuts(w, left, right, tex.m_Width, u, du, widget.mFlip & 1)
    ys = cuts(h, down, up, tex.m_Height, v, dv, widget.mFlip & 2)
    vertices = []
    for j in range(len(ys)-1):
        for i in range(len(xs)-1):
            if xs[i+1][0] <= xs[i][0] or ys[j+1][0] <= ys[j][0]:
                continue
            for a,b in ((0,0),(0,1),(1,1),(0,0),(1,1),(1,0)):
                px, tx = xs[i+a]
                py, ty = ys[j+b]
                rgba = [lo + (hi-lo)*py/h for lo,hi in zip(bottom,top)]
                dy = sy*(py-h/2)
                vertices.extend([x + sx*(px-w/2) + dy*angle, y + dy, tx, ty, *rgba])
    return texture(ref)['text'], [round(n,7) for n in vertices]


#同图集的连续图层共用一次提交，运行时只切换已解析的网格。
def cards():
    objects = env.container[item].assetsfile.objects.values()
    root = next(t.read() for t in objects if t.type.name == 'Transform' and name(t.read()) == 'UIGachaItem')
    parts = widgets(root)
    output = {}
    def add(tag, key, center=None, size=None):
        rid, vertices = geometry(parts[key], center, size)
        layers = output.setdefault(tag, [])
        if not layers or layers[-1]['texture'] != rid:
            layers.append(dict(texture=rid, vertices=[]))
        layers[-1]['vertices'].extend(vertices)

    line, center, (width, height) = bounds(parts['Front/Base/Line'])
    _, face_center, face_size = bounds(parts['Front/Char_Face'])
    icon = 'Front/Info/New/Grid/Set/Icon'
    mask, rect, _ = sprite_rect(line, 'Card_Bg')
    layout = dict(center=center, portrait=face_center, size=face_size, badge=bounds(parts[icon])[1],
                  mask=texture(mask)['text'], rect=rect)
    for number, rank in enumerate(('R', 'SR', 'SSR'), 1):
        back = 'Back/' + rank
        add(back, back+'/Line')
        add(back, back)
        if rank == 'SSR':
            add(back, back+'/SSR_Line_Only')
        add(back, back+'/Icon')
        front = 'Front/' + rank
        info = 'Front/Info/' + rank
        add(front, 'Front/Base/Bg')
        #三种底板共用外框的内沿，不把道具图集的角标铺到学生卡上。
        body = 'Front/Base/R/Bottom' if rank == 'R' else info+'/Bg'
        add(front, body, center, (width-2, height-2))
        if rank == 'R':
            add(front, 'Front/Base/R/Deco')
        else:
            add('Edge/'+rank, info+'/Line', center)
        add(front, 'Front/Base/Line')
        label = 'Label/' + rank
        for key in ('Front/Char_Face/Line','Front/Base/Gradient_Top','Front/Char_Face/Line/Line'):
            add(label, key)
        for i in range(number):
            add(label, f'Front/Info/Star/Grid/0{i+1}', (-24 + 37*(i-(number-1)/2), -108))
    add('New', icon, (0,0))
    save('Card.json.gz',dict(layout=layout, layers=output))
