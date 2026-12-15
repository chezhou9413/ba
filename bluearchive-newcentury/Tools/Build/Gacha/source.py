"""读取国服 3.0.2 的抽卡导演、依赖和场景层级。"""
import base64
import json
import struct
import sys
from pathlib import Path
from functools import cache
import UnityPy

root = Path(sys.argv[1]) / "02_热更新"
output = Path(__file__).resolve().parents[3] / "1.7/Data/Gacha"
source = "Assets/_MX/AddressableAsset/UI/UIGachaDirecting.prefab"
item = "Assets/_MX/AddressableAsset/UI/UIGachaItem.prefab"


#从发布清单解析主预制体依赖，保留同一版本引用的资源。
def bundles(asset):
    catalog = json.loads((root / "catalog_Remote.json").read_bytes())
    names = catalog["m_InternalIds"]
    entries = list(struct.iter_unpack("<7i", base64.b64decode(catalog["m_EntryDataString"])[4:]))
    buckets = base64.b64decode(catalog["m_BucketDataString"])
    index = names.index(asset)
    bucket = next(row[2] for row in entries if row[0] == index)
    pos = 4
    for i in range(bucket + 1):
        count = struct.unpack_from("<i", buckets, pos + 4)[0]
        pos += 8
        if i == bucket:
            indices = struct.unpack_from(f"<{count}i", buckets, pos)
            return [str(root / "AssetBundles" / Path(names[entries[j][0]]).name) for j in indices]
        pos += 4 * count


env = UnityPy.load(*dict.fromkeys(bundles(source) + bundles(item)))
scene = env.container[source].assetsfile


#资源引用通过包内索引解析，避免重复解码同一张贴图和同一条动画。
@cache
def read(ref):
    return ref.read()


#只取导演预制体中的组件，依赖包内另有同名人物和镜头。
def objects(kind):
    return [o.read() for o in scene.objects.values() if o.type.name == kind]


transforms = {t.object_reader.path_id: t for t in objects('Transform')}
nodes = {t.m_GameObject.m_PathID: t for t in transforms.values()}


#按照原始兄弟顺序遍历，相同名字的节点仍可用序号寻址。
def children(tr):
    yield tr
    for child in tr.m_Children:
        yield from children(transforms[child.m_PathID])


#获取节点名。
def name(tr):
    return read(tr.m_GameObject).m_Name


#动画曲线使用相对路径的 CRC32。
def path(tr, parent=None):
    if tr is parent:
        return ''
    if not tr.m_Father.m_PathID:
        return name(tr)
    return (path(transforms[tr.m_Father.m_PathID], parent) + '/' + name(tr)).strip('/')


directors = {d.m_GameObject.m_PathID: d for d in objects('PlayableDirector')}
stages = {name(nodes[i]): d for i, d in directors.items() if path(nodes[i]).count('/') == 1}
