using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using RimUnity;
using RimUnity.Assets;
using RimUnity.UI;

namespace BANWlLib.mainUI.Gaka;

//按原包的图集区域、九宫格和渐变顶点绘制结算卡，头像与道具仍由奖励页管理。
internal sealed class GachaCardGraphic : MeshGraphic
{
    //同一图集的连续三角形共享一个绘制批次。
    private sealed record Layer(Texture2D Texture, GuiVertex[] Vertices);
    private static readonly Dictionary<string, Layer[]> cards = new();
    private static Sprite portraitMask;
    private static Vector2 center, portrait, size, badge;
    private Layer[] layers;

    //所有卡位共用一套只读网格，翻面时无需解压或解析图集。
    internal static void Load()
    {
        string directory = GachaDirector.Directory;
        using var file = File.OpenRead(Path.Combine(directory, "Card.json.gz"));
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var data = JsonDocument.Parse(gzip);
        var layout = data.RootElement.GetProperty("layout");
        Vector2 Pair(string key)
        {
            var pair = layout.GetProperty(key);
            return new Vector2(pair[0].GetSingle(), pair[1].GetSingle());
        }
        center = Pair("center");
        portrait = Pair("portrait");
        size = Pair("size");
        badge = Pair("badge");
        var rect = layout.GetProperty("rect");
        var atlas = AssetLoader.LoadDirectory<Texture2D>(directory, layout.GetProperty("mask").GetString());
        portraitMask = Sprite.Create(atlas, new Rect(rect[0].GetSingle(), rect[1].GetSingle(),
            rect[2].GetSingle(), rect[3].GetSingle()), new Vector2(.5f, .5f));
        foreach (var group in data.RootElement.GetProperty("layers").EnumerateObject())
        {
            Layer[] parts = new Layer[group.Value.GetArrayLength()];
            int index = 0;
            foreach (var part in group.Value.EnumerateArray())
            {
                string id = part.GetProperty("texture").GetString();
                var tex = AssetLoader.LoadDirectory<Texture2D>(directory, id);
                float[] values = part.GetProperty("vertices").Deserialize<float[]>();
                var vertices = new GuiVertex[values.Length / 8];
                for (int i = 0; i < vertices.Length; i++)
                {
                    int j = i * 8;
                    vertices[i] = new GuiVertex
                    {
                        position = new Vector2(values[j], values[j+1]),
                        uv = new Vector2(values[j+2], values[j+3]),
                        color = new Color(values[j+4], values[j+5], values[j+6], values[j+7])
                    };
                }
                parts[index++] = new Layer(tex, vertices);
            }
            cards.Add(group.Name, parts);
        }
    }

    //清空界面引用，图集纹理由资源目录持有。
    internal static void Clear()
    {
        cards.Clear();
        if (portraitMask != null) Destroy(portraitMask);
        portraitMask = null;
    }

    //所有图层共用卡片的局部原点，头像按原有宽高比显示在原包斜边遮罩内。
    internal static Image Layout(RectTransform back)
    {
        back.anchoredPosition = -center;
        var mask = back.Find("CharacteShow/Mask").GetComponent<Image>();
        mask.sprite = portraitMask;
        mask.rectTransform.anchorMin = mask.rectTransform.anchorMax = new Vector2(.5f, .5f);
        mask.rectTransform.anchoredPosition = portrait;
        mask.rectTransform.sizeDelta = size;
        var avatar = mask.transform.Find("Avatar").GetComponent<Image>();
        avatar.rectTransform.sizeDelta = size;
        avatar.preserveAspect = true;
        ((RectTransform)back.Find("CharacteShow/StarShow")).anchoredPosition = Vector2.zero;
        ((RectTransform)back.Find("new")).anchoredPosition = badge;
        return avatar;
    }

    //一个卡背、卡面或标签对应一组有序的绘制层。
    internal static GachaCardGraphic Attach(Transform target, string key)
    {
        var graphic = target.gameObject.AddComponent<GachaCardGraphic>();
        graphic.raycastTarget = false;
        graphic.Show(key);
        return graphic;
    }

    //在翻转到侧面时切换网格。
    internal void Show(string key)
    {
        layers = cards[key];
        SetVerticesDirty();
    }

    //每层复用画布分配的队列、透明度和裁切范围。
    protected override void PopulateMesh(UiMeshWriter output)
    {
        foreach (var layer in layers) output.Submit(layer.Vertices, layer.Texture, material);
    }
}
