using System;
using System.Linq;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using BANWlLib.Warehouse;
using newpro;
using RimUnity;
using static BANWlLib.Warehouse.WarehouseWidgets;

namespace BANWlLib.StudentGrowth;

//持有本次专武成长的学生与报价，商店返回后仍展示同一把专武。
internal sealed class WeaponGrowthWindow : MonoBehaviour
{
    private WeaponGrowthEntry entry;
    private WeaponGrowthView view;
    private StudentData student;
    private BaStudentDef definition;
    private WeaponGrowthPlan plan;
    private StudentStarUpResult result;
    private bool dirty, submitting;

    //先建立隐藏窗口，绑定完成后再接入返回栈。
    internal static WeaponGrowthWindow Create(WeaponGrowthEntry entry)
    {
        var shade = Box(UiMapData.mainUI.transform, "专武成长遮罩", 0, 0, 0, 0);
        Fill(shade);
        shade.gameObject.SetActive(false);
        Paint(shade, new Color(0, 0, 0, .55f), true);
        var window = shade.gameObject.AddComponent<WeaponGrowthWindow>();
        window.entry = entry;
        window.view = new WeaponGrowthView(shade, window);
        return window;
    }

    //切换学生时替换窗口上下文。
    internal void Open(StudentData selected, BaStudentDef def)
    {
        student = selected;
        definition = def;
        OpenLayer(gameObject);
    }

    //打开和补货返回时按最新名册重新报价。
    private void OnEnable()
    {
        WarehouseStock.Current.Changed += InventoryChanged;
        Refresh();
    }

    //离开时解除订阅，防止残留全屏演出。
    private void OnDisable()
    {
        WarehouseStock.Current.Changed -= InventoryChanged;
        if (result?.Playing == true) result.Stop();
    }

    //回收独立挂在主画布的演出实例。
    private void OnDestroy() => result?.Destroy();

    //一帧内的多次入库只刷新一次费用。
    private void InventoryChanged() => dirty = true;

    //演出期间沿用学生升星的实时时钟。
    private void Update()
    {
        if (result?.Playing == true) { result.Tick(); return; }
        if (!dirty) return;
        dirty = false;
        plan = new WeaponGrowthPlan(student, definition);
        view.RefreshCosts(plan);
    }

    //实际升星后重新计算下一星的属性预览。
    private void Refresh()
    {
        dirty = false;
        StudentRosterUtility.SyncStudentRuntimeState(StudentRosterUtility.GetTracker(), student);
        plan = new WeaponGrowthPlan(student, definition);
        view.Bind(plan);
    }

    //点击材料定位到同一商品，购买数量预选本次缺口。
    internal void Shop(int slot)
    {
        if (submitting || result?.Playing == true) return;
        var material = plan.Materials.ElementAt(slot);
        int quantity = Math.Max(1, material.Value - WarehouseStock.Current.Count(material.Key));
        if (!shotlord.ShowProduct(material.Key.defName, quantity))
        {
            view.Notify("商店暂无此材料");
            return;
        }
        gameObject.SetActive(false);
    }

    //交易只提交一次，蓝星、音效和结算横幅在成交后播放。
    internal void Confirm()
    {
        if (submitting || result?.Playing == true) return;
        submitting = true;
        try
        {
            result ??= StudentStarUpResult.ForWeapon();
            if (!plan.Confirm()) { Refresh(); return; }
            Refresh();
            entry.Refresh();
            var skill = WeaponGrowthDef.Current.Skill(definition, plan.Rank);
            result.Play(plan.Rank, view.Weapon.sprite, $"专武 {plan.Rank} 星  ·  已解锁 {skill.AbilityTitle}");
        }
        finally { submitting = false; }
    }
}
