using System.Collections.Generic;
using RimUnity;
using RimUnity.UI;

namespace BANWlLib.mainUI.Initialization;

//使结算卡面、原包卡框、标签和转场白幕按同一套界面队列排序。
internal sealed class BAGachaRenderOrder : MonoBehaviour
{
    private readonly Dictionary<(Material source, int queue), Material> materials = new();

    //显示控件在卡片特效之后，白幕覆盖整个页面。
    internal void Initialize()
    {
        GetComponent<Canvas>().sortingOrder = 100;
        BindGraphics(transform.Find("Clip25"), 3010);
        BindGraphics(transform.Find("Clip55/BackButtom"), 3007);
        BindGraphics(transform.Find("Clip55/TryAgainButtom"), 3007);
        BindGraphics(transform.Find("Clip55/poit"), 3007);
    }

    //光柱位于卡面之后，模板碎片和亮边位于卡面与标签之间。
    internal void ConfigureResult(GameObject card)
    {
        BindGraphics(card.transform, 3004);
        //星级与 New 标签保留清晰轮廓，不被卡面亮边覆盖。
        BindGraphics(card.transform.Find("back/CharacteShow/StarShow"), 3007);
        BindGraphics(card.transform.Find("back/new"), 3007);
    }

    //同组图形沿用层级顺序，包含文字、遮罩和暂未显示的奖励内容。
    private void BindGraphics(Transform root, int queue)
    {
        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
            graphic.material = OrderedMaterial(graphic.material, queue);
    }

    //不同卡片复用同一队列的材质。
    private Material OrderedMaterial(Material source, int queue)
    {
        var key = (source, queue);
        if (materials.TryGetValue(key, out Material cached)) return cached;
        Material material;
        if (source != null)
        {
            material = new Material(source);
        }
        else
        {
            material = new Material(Shader.Find("RimUnity_UI"));
            material.SetVector("_MainTex_ST", new Vector4(1, 1, 0, 0));
        }
        material.renderQueue = queue;
        materials.Add(key, material);
        return material;
    }

    //关闭过场时释放专用材质，不影响资源模板和下一次抽卡。
    private void OnDestroy()
    {
        foreach (Material material in materials.Values) Destroy(material);
        materials.Clear();
    }
}
