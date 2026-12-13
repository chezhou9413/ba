using Engine = RimUnity;
using BANWlLib.mainUI.Images;
using BANWlLib.mainUI.pojo;
using newpro;
using RimUnity;
using RimUnity.EventSystems;
using RimUnity.UI;
using Verse;
using System.Text.RegularExpressions;
using BANWlLib.mainUI.MonoComp;

//商品条目组件把商店配置绑定到单个商品预制体，并处理显示、购买按钮和刷新状态。
public class shotData : MonoBehaviour
{
    //青辉石礼包按商品数量展示各自的图案。
    internal string ProductIcon => shot.ProductDefName == "QinghuiStone"
        ? "Common/Textures/" + shot.ProductImage
        : BANWlLib.Warehouse.WarehouseItemDef.Find(shot.ProductDefName)?.iconPath ?? "Common/Textures/" + shot.ProductImage;
    internal string CurrencyIcon => BANWlLib.Warehouse.WarehouseItemDef.Find(shot.CurrencyDefName)?.iconPath
        ?? "Common/Textures/" + shot.CurrencyImage;
    public shot shot;
    public GameObject goumaiback;
    public Button gounauvbutton;

    [Header("Title Auto Fit")]
    public int baseFontSize = 35;          // 标题常规字号
    public int minFontSize = 16;           // 标题缩放下限
    public int chineseThreshold = 6;       // 中文标题开始缩放的字符阈值
    public int latinThreshold = 10;        // 拉丁标题开始缩放的字符阈值
    public float extraPadding = 4f;        // 文本容器保留的像素边距
    private Engine.UI.Text titleText; // 标题文本缓存
    private string lastTitle;              // 上次计算过的标题内容

    private Engine.UI.Text amountText, priceText;
    private Image productImage, currencyImage;
    private GameObject quality;

    //商品控件只查找一次子节点，按钮始终使用当前绑定的数据。
    private void Initialize()
    {
        goumaiback = transform.Find("lock").gameObject;
        gounauvbutton = transform.Find("goumai").GetComponent<Button>();
        titleText = transform.Find("title").GetComponent<Engine.UI.Text>();
        amountText = transform.Find("cont").GetComponent<Engine.UI.Text>();
        priceText = transform.Find("goumai/jiageback/JIAGESHOW").GetComponent<Engine.UI.Text>();
        productImage = transform.Find("bodytitle").GetComponent<Image>();
        currencyImage = transform.Find("goumai/jiageback/shotimag").GetComponent<Image>();
        GetComponent<Button>().onClick.AddListener(() => UiMapData.dsptext.text = shot.ProductDescription);
        gounauvbutton.onClick.AddListener(() => OpenPurchase(1));
    }

    //商品按钮和升星材料跳转使用同一购买确认框。
    internal void OpenPurchase(int units)
    {
        GameObject mask = GameObject.Instantiate(UiMapData.goumaiMack, UiMapData.mainUI.transform, false);
        BANWlLib.mainUI.Initialization.BAFullscreenLayout.ConfigureModal(mask);
        mask.AddComponent<pilianggoumai>().Initialize(this, units);
    }

    //换行时只更新被复用的卡片，余额改动只需要同步购买权限。
    internal void Bind(shot item, bool canBuy)
    {
        if (shot == null) Initialize();
        if (shot != item)
        {
            //控件移到另一行后，键盘焦点不能跟着跳到新商品。
            var events = EventSystem.current;
            if (events != null && (events.currentSelectedGameObject == gameObject ||
                events.currentSelectedGameObject == gounauvbutton.gameObject))
                events.SetSelectedGameObject(null);
            if (shot?.ProductQuality != item.ProductQuality)
            {
                if (quality != null) quality.SetActive(false);
                quality = transform.Find("pingzhi/" + item.ProductQuality).gameObject;
                quality.SetActive(true);
            }
            shot = item;
            titleText.text = item.ProductName;
            ApplyTitleAutoFit();
            amountText.text = "x" + item.ProductAmount;
            priceText.text = item.CurrencyAmount.ToString();
            BAUIImageCache.SetPooledImage(productImage, ProductIcon);
            BAUIImageCache.SetPooledImage(currencyImage, CurrencyIcon);
        }
        gounauvbutton.interactable = canBuy;
        goumaiback.SetActive(!canBuy);
    }

    //Unity 尺寸变化回调，在布局尺寸改变后重新计算标题字号。
    void OnRectTransformDimensionsChange()
    {
        if (titleText != null && gameObject.activeInHierarchy)
        {
            ApplyTitleAutoFit();
        }
    }

    //刷新标题文本，并立即应用字号适配。
    public void RefreshTitle(string newTitle)
    {
        if (titleText == null)
            titleText = this.transform.Find("title").GetComponent<Engine.UI.Text>();

        titleText.text = newTitle;
        ApplyTitleAutoFit(true);
    }

    //自适应标题字号（阈值 + 容器宽度双重约束）
    private void ApplyTitleAutoFit(bool force = false)
    {
        if (titleText == null) return;

        string content = titleText.text ?? "";
        if (!force && content == lastTitle) return;
        lastTitle = content;

        bool mostlyLatin = Regex.IsMatch(content, @"^[\u0000-\u00FF]+$"); // 基础 ASCII 按拉丁文本处理
        int threshold = mostlyLatin ? latinThreshold : chineseThreshold;

        int targetFontSize = baseFontSize;
        if (content.Length > threshold)
        {
            float scale = (float)threshold / Mathf.Max(1, content.Length);
            targetFontSize = Mathf.RoundToInt(baseFontSize * Mathf.Clamp01(scale));
            targetFontSize = Mathf.Max(targetFontSize, minFontSize);
        }

        var rt = titleText.transform as RectTransform;
        float containerWidth = rt != null ? rt.rect.width : 0f;
        if (containerWidth > 0f)
        {
            int previousSize = titleText.fontSize;
            titleText.fontSize = targetFontSize;
            float preferredWidth = titleText.preferredWidth;
            titleText.fontSize = previousSize;

            float maxWidth = Mathf.Max(0f, containerWidth - extraPadding);
            if (preferredWidth > maxWidth && preferredWidth > 0.01f)
            {
                float widthScale = maxWidth / preferredWidth;
                int widthFitSize = Mathf.FloorToInt(targetFontSize * widthScale);
                targetFontSize = Mathf.Max(Mathf.Min(targetFontSize, widthFitSize), minFontSize);
            }
        }

        titleText.resizeTextForBestFit = false; //字号由标题布局计算。
        titleText.horizontalOverflow = HorizontalWrapMode.Overflow; // 防止 Unity 因换行影响宽度计算
        titleText.verticalOverflow = VerticalWrapMode.Truncate;
        titleText.fontSize = targetFontSize;
    }

    //在购买按钮位置播放购买粒子效果。
    public void SpawnParticleAtButton(RectTransform btnRect)
    {

        if (UiMapData.buyParticle == null)
        {
            return;
        }

        var canvas = btnRect.GetComponentInParent<Canvas>();
        if (!canvas)
        {
            return;
        }

        var cam = canvas.worldCamera;
        if (cam == null)
        {
            cam = Camera.main;
        }
        if (cam == null)
        {
            return;
        }

        Vector3[] corners = new Vector3[4];
        btnRect.GetWorldCorners(corners);
        Vector3 buttonCenter = (corners[0] + corners[2]) / 2f;

        Vector3 screenPos = cam.WorldToScreenPoint(buttonCenter);

        Vector3 worldPos;
        RectTransform canvasRect = canvas.transform as RectTransform;

        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
            canvasRect, screenPos, cam, out worldPos))
        {
            worldPos = buttonCenter;
        }

        GameObject instGo = null;
        ParticleSystem particleSystem = null;

        try
        {
            var goPrefab = UiMapData.buyParticle as GameObject;
            if (goPrefab != null)
            {
                instGo = Object.Instantiate(goPrefab, worldPos, Quaternion.identity, canvas.transform);
                BANWlLib.mainUI.Initialization.BAUiParticles.Configure(instGo);
                particleSystem = instGo.GetComponent<ParticleSystem>();
                if (particleSystem == null)
                {
                    particleSystem = instGo.GetComponentInChildren<ParticleSystem>();
                }

                if (particleSystem != null)
                {
                }
                else
                {
                    Object.Destroy(instGo);
                    return;
                }
            }
            else
            {
                return;
            }

            if (particleSystem != null && instGo != null)
            {
                instGo.SetActive(true);
                particleSystem.gameObject.SetActive(true);
                particleSystem.Clear(true);
                particleSystem.Play(true);

                ApplySortingToParticles(instGo, canvas, 100);

                var main = particleSystem.main;
                float duration = main.duration;
                float startLifetime = main.startLifetime.constantMax;
                float destroyTime = duration + startLifetime + 0.5f;


                if (particleSystem.isPlaying)
                {
                }
                else
                {
                }

                int particleCount = particleSystem.particleCount;

                Object.Destroy(instGo, destroyTime);
            }
        }
        catch (System.Exception ex)
        {
            Log.Error($"SpawnParticleAtButton 发生错误: {ex.Message}\n{ex.StackTrace}");
            if (instGo != null)
            {
                Object.Destroy(instGo);
            }
        }
    }

    //把粒子渲染排序同步到当前 Canvas，确保粒子显示在购买界面上方。
    private void ApplySortingToParticles(GameObject root, Canvas canvas, int orderOffset)
    {
        //相机 UI 的粒子与控件共同按层级提交，最后一个同级节点位于购买按钮上方。
        root.transform.SetAsLastSibling();
    }
}
