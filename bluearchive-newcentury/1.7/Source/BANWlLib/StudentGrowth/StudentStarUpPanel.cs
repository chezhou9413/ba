using System;
using BANWlLib.BaDef;
using BANWlLib.mainUI.Images;
using BANWlLib.mainUI.pojo;
using BANWlLib.mainUI.StudentManual.MonoComp;
using BANWlLib.StudentEquipment;
using BANWlLib.Tool;
using BANWlLib.Warehouse;
using RimUnity;
using RimUnity.UI;
using static BANWlLib.StudentEquipment.EquipmentView;

namespace BANWlLib.StudentGrowth;

//学生详情的神秘解放页，消耗专属神明文字和信用点提升一星。
internal sealed class StudentStarUpPanel : MonoBehaviour
{
    private readonly Image[] currentStars = new Image[5], nextStars = new Image[5];
    private readonly Text[] before = new Text[3], after = new Text[3];
    private StudentDetailsController details;
    private StudentData student;
    private BaStudentDef definition;
    private StudentStarProgress progress;
    private StudentStarUpResult result;
    private Sprite gold, gray;
    private Image icon;
    private GameObject itemCard, emptySlot;
    private Text owned, fee, effect, rank, hint, caption;
    private Button confirm, buyMaterial;
    private bool dirty, submitting;
    private float nextRead;
    private int displayedProgress;

    //预制体提供所有布局、图片和文字，仅绑定数据和按钮事件。
    internal static StudentStarUpPanel Create(RectTransform parent, int index, StudentData student, StudentDetailsController details)
    {
        var root = EquipmentView.Create("StudentStarUpPanel", parent);
        root.SetSiblingIndex(index);
        var page = root.gameObject.AddComponent<StudentStarUpPanel>();
        page.details = details;
        page.student = student;
        for (int i = 0; i < 5; i++)
        {
            page.currentStars[i] = root.Find("CurrentStar" + i).GetComponent<Image>();
            page.nextStars[i] = root.Find("NextStar" + i).GetComponent<Image>();
        }
        page.gold = page.currentStars[0].sprite;
        page.gray = root.Find("EmptyStar").GetComponent<Image>().sprite;
        for (int i = 0; i < 3; i++)
        {
            page.before[i] = Text(root, "Stat" + i + "/Value");
            page.after[i] = Text(root, "Stat" + i + "/Next");
        }
        page.itemCard = root.Find("Slot0/Item").gameObject;
        page.emptySlot = root.Find("Slot0/Empty").gameObject;
        page.buyMaterial = WarehouseWidgets.Click(root.Find("Slot0/Frame").GetComponent<Image>(), page.OpenShop);
        page.icon = root.Find("Slot0/Item/Icon").GetComponent<Image>();
        page.owned = Text(root,"Slot0/Item/Count");
        page.effect = Text(root,"UnlockValue");
        page.rank = Text(root,"RankValue");
        page.hint = Text(root,"Hint");
        page.caption = Text(root,"Confirm/Caption");
        page.fee = Text(root,"Fee");
        WarehouseWidgets.FitBalance(page.fee, 46);
        page.confirm = Button(root,"Confirm",page.Confirm);
        return page;
    }

    //切换学生时重置旧演出和状态提示。
    internal void Bind(StudentData value)
    {
        if (student != value && result?.Playing == true) result.Stop();
        student = value;
        if (gameObject.activeInHierarchy) Refresh();
    }

    //进入页面时同步地图、仓库和名册。
    private void OnEnable()
    {
        WarehouseStock.Current.Changed += InventoryChanged;
        Refresh();
        if (confirm.interactable) confirm.Select();
    }

    //通知在仓库事务完成后统一刷新。
    private void InventoryChanged() => dirty = true;

    //页面关闭时注销库存事件，并收起结果遮罩。
    private void OnDisable()
    {
        WarehouseStock.Current.Changed -= InventoryChanged;
        if (result?.Playing == true) result.Stop();
    }

    //释放总画布下的演出实例。
    private void OnDestroy() => result?.Destroy();

    //仓库变动时刷新面板，定时检查地图上学生的阶级进度。
    private void Update()
    {
        if (result?.Playing == true) { result.Tick(); return; }
        if (dirty) { Refresh(); return; }
        if (Time.unscaledTime < nextRead) return;
        nextRead = Time.unscaledTime + .5f;
        if (student != null && definition != null && StudentStarProgress.Read(student, definition) != displayedProgress) Refresh();
    }

    //使用同一套成长计算预览当前阶与下一阶。
    private void Refresh()
    {
        dirty = false;
        if (!StudentIdentityUtility.TryGetStudentDef(student?.DefName ?? details.BaStudentUI?.StudentId, out definition))
        {
            confirm.interactable = false;
            buyMaterial.enabled = false;
            hint.text = "未找到学生资料";
            return;
        }
        if (student != null) StudentRosterUtility.SyncStudentRuntimeState(StudentRosterUtility.GetTracker(), student);
        progress = new StudentStarProgress(student, definition);
        displayedProgress = StudentStarProgress.Read(student, definition);
        int current = progress.Rank;
        int next = Math.Max(current, Math.Min(current + 1, progress.Maximum));
        for (int i = 0; i < 5; i++)
        {
            currentStars[i].sprite = i < current ? gold : gray;
            nextStars[i].sprite = i < next ? gold : gray;
        }
        string[] now = student == null ? null : new GrowthStats(student, definition, current).At(student.StudentLv);
        string[] target = student == null ? null : new GrowthStats(student, definition, next).At(student.StudentLv);
        for (int i = 0; i < before.Length; i++)
        {
            int stat = i == 2 ? 3 : i;
            before[i].text = now?[stat] ?? "—";
            after[i].text = target?[stat] ?? "—";
        }
        bool max = current >= progress.Maximum;
        var ratios = definition.kindDef.race.GetCompProperties<DamageReductionCompProperties>()?.damageReductionRatios;
        effect.text = ratios != null && next > 0 && next <= ratios.Count ? "部位减伤  " + ratios[next-1].ToString("0.#%") : "—";
        rank.text = max ? current + " 星" : current + "  →  " + next;
        var material = progress.Material;
        bool show = material != null && !max;
        buyMaterial.enabled = show && student != null;
        itemCard.SetActive(show);
        emptySlot.SetActive(!show);
        int quantity = material == null ? 0 : WarehouseStock.Current.Count(material);
        if (show)
        {
            BAUIImageCache.SetImage(icon, material.iconPath);
            owned.text = quantity + "/" + progress.Needed;
            owned.color = quantity >= progress.Needed ? Color.yellow : new Color32(255,142,134,255);
        }
        int balance = WarehouseStock.Current.CreditBalance;
        bool affordable = balance >= progress.Credits;
        fee.text = max ? "—" : $"消耗 {progress.Credits:N0}";
        fee.color = affordable ? Color.white : new Color32(255,142,134,255);
        caption.text = max ? "已达最高星级" : "神秘解放";
        hint.text = student == null ? "招募后可进行神秘解放" : max ? "" : material == null ? "未配置该学生的神明文字" :
            quantity < progress.Needed ? "神明文字不足，点击材料前往商店购买" :
            !affordable ? $"信用点不足，还差 {progress.Credits - balance:N0}" : "";
        confirm.interactable = student != null && show && affordable && progress.Needed > 0 && quantity >= progress.Needed &&
            WarehouseUse.Capacity(material, student, definition) >= progress.Needed;
    }

    //按当前学生的专属文字定位商品，预选缺口数量，最终由玩家确认购买。
    private void OpenShop()
    {
        if (submitting || result?.Playing == true) return;
        var material = progress.Material;
        int missing = progress.Needed - WarehouseStock.Current.Count(material);
        if (!shotlord.ShowProduct(material.defName, Math.Max(1, missing)))
            hint.text = "商店暂无该学生的神明文字";
    }

    //重新核实阈值和仓库，已跨阶的学生不重复扣款或播放旧结果。
    private void Confirm()
    {
        if (submitting || result?.Playing == true) return;
        submitting = true;
        try
        {
            result ??= new StudentStarUpResult();
            if (!WarehouseUse.TryStarUp(student, progress, out string message)) { Refresh(); hint.text = message; return; }
            Refresh();
            details.RefreshStars();
            result.Play(progress.Rank, details.Portrait, "已提升至 " + progress.Rank + " 星");
        }
        finally { submitting = false; }
    }
}
