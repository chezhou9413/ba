using System;
using BANWlLib.BANWGamecomp;
using BANWlLib.Warehouse;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimUnity;
using RimUnity.UI;
using Verse;
using Text = RimUnity.UI.Text;

namespace BANWlLib.mainUI.Gaka.MonoComp;

//衔接实时招募演出、已结算的卡片和再次招募入口。
public class MonoComp_GakaAnimationPofab : MonoBehaviour
{
    private GachaDirector director;
    private RawImage screen;
    private Button confirm;
    private Image flash;
    private GameObject results;
    private Transform cards;
    private Button tryAgainButton;
    private Text tryAgainText;
    private Text points;
    private int drawCost;
    private float fade;

    //再次抽卡只能从结果页触发。
    public bool IsShowingResults => results.activeInHierarchy;

    //同步解析控件，让预制体不匹配在扣费前暴露。
    internal void Initialize(bool tenGacha)
    {
        screen = transform.Find("Stage").GetComponent<RawImage>();
        confirm = transform.Find("Confirm").GetComponent<Button>();
        confirm.interactable = true;
        flash = transform.Find("Clip25").GetComponent<Image>();
        results = transform.Find("Clip55").gameObject;
        cards = results.transform.Find(tenGacha ? "ten/Content" : "dan");
        points = results.transform.Find("poit/poit_cont").GetComponent<Text>();
        drawCost = tenGacha ? 1200 : 120;
        tryAgainButton = results.transform.Find("TryAgainButtom").GetComponent<Button>();
        tryAgainText = tryAgainButton.GetComponentInChildren<Text>(true)
            ?? throw new InvalidOperationException("抽卡预制体缺少 Clip55/TryAgainButtom 的文字控件。");
        tryAgainButton.onClick.AddListener(() =>
        {
            LoopBGMManager.playEffAudio("鼠标点击音效");
            Gakalord.TryStartDraw(tenGacha);
        });
        results.transform.Find("BackButtom").GetComponent<Button>().onClick.AddListener(() =>
        {
            LoopBGMManager.playEffAudio("鼠标点击音效");
            Gakalord.CloseAnimation(this);
        });
    }

    //以实际出货顺序准备镜头和每一张卡的稀有度分支。
    internal void Prepare(int[] ranks)
    {
        director = new GachaDirector(screen, confirm);
        director.Prepare(ranks);
    }

    //在隐藏的结果页绑定本次奖励，读取扣费后的余额和招募点数。
    private void Start()
    {
        try
        {
            foreach (gacaData data in GakaMapData.gacaDatas)
                Instantiate(GakaMapData.ResultList, cards, false).AddComponent<MonoComp_ResultListShow>().gacaData = data;
            points.text = Current.Game.GetComponent<Gamecomp_gakaAction>().gacaPoit.ToString();
            int current = WarehouseStock.Current.StoneBalance;
            tryAgainButton.interactable = (Prefs.DevMode && DebugSettings.godMode) || current >= drawCost;
            if (!tryAgainButton.interactable)
            {
                tryAgainText.text = $"青辉石不足 ({current:N0}/{drawCost:N0})";
                tryAgainText.color = Color.gray;
            }
            GakaMapData.preview.Pause();
            director.Play();
        }
        catch (Exception error)
        {
            Gakalord.AbortPresentation(this, error);
        }
    }

    //落卡完成后从白幕过渡到可交互的奖励页。
    private void Update()
    {
        try
        {
            if (director != null)
            {
                if (!director.Advance()) return;
                screen.gameObject.SetActive(false);
                ReleaseScene();
                flash.gameObject.SetActive(true);
                results.SetActive(true);
                fade = 1;
            }
            if (fade <= 0) return;
            fade = Mathf.Max(0, fade - Time.unscaledDeltaTime * 4);
            flash.color = new Color(1, 1, 1, fade);
            if (fade == 0) flash.gameObject.SetActive(false);
        }
        catch (Exception error)
        {
            Gakalord.AbortPresentation(this, error);
        }
    }

    //准备失败时组件可能从未激活，调用方也需要能直接回收场景。
    internal void ReleaseScene()
    {
        director?.Dispose();
        director = null;
    }

    //关闭招募界面时一并移除画布之外的相机。
    private void OnDisable() => ReleaseScene();

    //连续抽卡时旧实例也会销毁，只在返回仍打开的招募页时恢复预览。
    private void OnDestroy()
    {
        if (GakaMapData.activeAnimation == this)
        {
            GakaMapData.activeAnimation = null;
            UiMapData.isLocKBack = false;
        }
        var preview = GakaMapData.preview;
        if (GakaMapData.activeAnimation == null && preview != null && preview.isActiveAndEnabled && preview.isPaused)
            preview.Play();
    }
}
