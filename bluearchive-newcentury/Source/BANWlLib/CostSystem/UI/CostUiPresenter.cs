using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using System;
using RimUnity;
using Verse;

namespace BANWlLib.CostSystem
{
    //COST界面Presenter把当前地图共享池平滑同步到双环、债务颜色和中央数字。
    [DisallowMultipleComponent]
    public sealed class CostUiPresenter : MonoBehaviour
    {
        private const float SmoothTime = 0.15f;

        private CanvasGroup canvasGroup;
        private CostRingView outerRing;
        private CostRingView innerRing;
        private CostDigitView digitView;
        private Map currentMap;
        private MapComponent_BACostPool pool;
        private bool innerVisible;
        private float displayedCost;
        private float displayVelocity;
        private int previousTargetTenths;
        private bool initialized;

        //使用已加载的主UI资源包解析预制体节点和数字图集。
        public void Initialize(AssetBundle bundle)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                throw new InvalidOperationException("CostUI根节点缺少CanvasGroup。" );
            }

            Transform outer = transform.Find("CostRoot/OuterRing");
            Transform inner = outer?.Find("InnerRing");
            Transform value = inner?.Find("CostValue");
            if (outer == null || inner == null || value == null)
            {
                throw new InvalidOperationException("CostUI预制体层级不完整。" );
            }

            outerRing = new CostRingView(outer, "OuterSegment_");
            innerRing = new CostRingView(inner, "InnerSegment_");
            digitView = new CostDigitView(value, bundle);
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            initialized = true;
        }

        //换地图时重新取得费用池，静止时跳过环形材质写入与数字排版。
        private void Update()
        {
            if (!initialized)
            {
                return;
            }

            if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
            {
                canvasGroup.alpha = 0f;
                return;
            }

            canvasGroup.alpha = 1f;
            Map map = Find.CurrentMap;
            bool mapChanged = currentMap != map;
            float previousDisplay = displayedCost;
            if (mapChanged)
            {
                currentMap = map;
                pool = BACostPoolService.GetPool(map);
                displayedCost = pool.CurrentCost;
                displayVelocity = 0f;
                previousTargetTenths = pool.CurrentCostTenths;
            }
            if (mapChanged || previousTargetTenths != pool.CurrentCostTenths)
            {
                if (!mapChanged) DetectCompletedCost(pool.CurrentCostTenths);
                digitView.SetValue(pool.CurrentCostTenths);
            }
            if (displayedCost != pool.CurrentCost)
            {
                displayedCost = Mathf.SmoothDamp(
                    displayedCost,
                    pool.CurrentCost,
                    ref displayVelocity,
                    SmoothTime,
                    Mathf.Infinity,
                    Time.unscaledDeltaTime);
                if (Mathf.Abs(displayedCost - pool.CurrentCost) < 0.001f)
                {
                    displayedCost = pool.CurrentCost;
                    displayVelocity = 0f;
                }
            }

            bool showInner = displayedCost >= 0f && pool.MaximumCost > 10;
            bool visibilityChanged = mapChanged || innerVisible != showInner;
            if (visibilityChanged)
            {
                innerVisible = showInner;
                innerRing.SetActive(showInner);
            }
            if (visibilityChanged || displayedCost != previousDisplay) ApplyVisuals();
            digitView.UpdateBounce(Time.unscaledDeltaTime);
        }

        //释放由环形分段创建的全部运行时材质。
        private void OnDestroy()
        {
            outerRing?.Dispose();
            innerRing?.Dispose();
        }

        //在目标COST向上跨过整数边界时触发一次中央数字弹跳。
        private void DetectCompletedCost(int targetTenths)
        {
            if (targetTenths > previousTargetTenths)
            {
                int previousWhole = Mathf.FloorToInt(previousTargetTenths / 10f);
                int currentWhole = Mathf.FloorToInt(targetTenths / 10f);
                if (currentWhole > previousWhole)
                {
                    digitView.PlayBounce();
                    FlashCompletedCosts(previousWhole, currentWhole);
                }
            }

            previousTargetTenths = targetTenths;
        }

        //让一次回复跨越的所有正向整数格同时开始白色完成光效。
        private void FlashCompletedCosts(int previousWhole, int currentWhole)
        {
            int firstCompletedCost = Mathf.Max(1, previousWhole + 1);
            int lastCompletedCost = Mathf.Min(20, currentWhole);
            if (firstCompletedCost > lastCompletedCost)
            {
                return;
            }

            if (firstCompletedCost <= 10)
            {
                outerRing.FlashCompletedRange(firstCompletedCost - 1, Mathf.Min(10, lastCompletedCost) - 1);
            }

            if (lastCompletedCost > 10)
            {
                innerRing.FlashCompletedRange(Mathf.Max(11, firstCompletedCost) - 11, lastCompletedCost - 11);
            }
        }

        //把平滑值分配给普通外圈、20点内圈或最多5格反向债务。
        private void ApplyVisuals()
        {
            bool debtMode = displayedCost < 0f;
            if (debtMode)
            {
                outerRing.SetValue(Mathf.Min(5f, -displayedCost), true, true);
            }
            else
            {
                outerRing.SetValue(Mathf.Min(10f, displayedCost), false, false);
                if (innerVisible)
                {
                    innerRing.SetValue(Mathf.Max(0f, displayedCost - 10f), false, false);
                }
            }
        }
    }
}
