using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using BANWlLib.mainUI.pojo;
using newpro;
using System;
using System.Collections.Generic;
using System.IO;
using RimUnity;
using Verse;

namespace BANWlLib
{
    //商店商品加载器读取商品 JSON、创建商品 UI 条目，并按商店分页显示商品。
    public static class shotlord
    {
        private static List<shot> ordinary = new List<shot>();
        private static List<shot> Fragment1 = new List<shot>();
        private static List<shot> Fragment2 = new List<shot>();

        //初始化商店商品数据和商品预制体。
        public static bool Initializeshotlord()
        {
            ClearStaticShotLists();
            jsonlordshot();
            ceateShotPrefab();
            showpageUI("ordinary");
            return true;
        }

        //清理静态商品列表，防止读档时重复创建商品
        private static void ClearStaticShotLists()
        {
            ordinary.Clear();
            Fragment1.Clear();
            Fragment2.Clear();
            UiMapData.ordinaryOBJ.Clear();
            UiMapData.Fragment1OBJ.Clear();
            UiMapData.Fragment2OBJ.Clear();
        }

        //从商店 JSON 目录读取所有分页商品配置。
        private static void jsonlordshot()
        {
            List<string> ordinaryjson = new List<string>(Directory.GetFiles(Path.Combine(UiMapData.modRootPath, UiMapData.ContentVersion, "UI/shot/ordinary"), "*.json"));
            List<string> Fragment1json = new List<string>(Directory.GetFiles(Path.Combine(UiMapData.modRootPath, UiMapData.ContentVersion, "UI/shot/Fragment1"), "*.json"));
            List<string> Fragment2json = new List<string>(Directory.GetFiles(Path.Combine(UiMapData.modRootPath, UiMapData.ContentVersion, "UI/shot/Fragment2"), "*.json"));
            foreach (string path in ordinaryjson)
            {
                List<shot> loadedShots = jsoncvpojo.LoadShotFromJson(path);
                if (loadedShots != null)
                {
                    ordinary.AddRange(loadedShots);
                }
            }
            foreach (string path in Fragment1json)
            {
                List<shot> loadedShots = jsoncvpojo.LoadShotFromJson(path);
                if (loadedShots != null)
                {
                    Fragment1.AddRange(loadedShots);
                }
            }
            foreach (string path in Fragment2json)
            {
                List<shot> loadedShots = jsoncvpojo.LoadShotFromJson(path);
                if (loadedShots != null)
                {
                    Fragment2.AddRange(loadedShots);
                }
            }
        }

        //根据已加载的商品配置创建商品预制体实例。
        private static void ceateShotPrefab()
        {
            if (UiMapData.shotpet == null)
            {
                Log.Error("[shotlord] 商品列表父节点未找到，请检查 UiMapData.shotpet 是否正确设置。");
                return;
            }
            if (UiMapData.shop == null)
            {
                Log.Error("[shotlord] 商品预制体未加载，无法创建商品列表。");
                return;
            }
            ClearAllChildren(UiMapData.shotpet.transform);

            CreateShotPage(ordinary, "ordinary", UiMapData.ordinaryOBJ);
            CreateShotPage(Fragment1, "Fragment1", UiMapData.Fragment1OBJ);
            CreateShotPage(Fragment2, "Fragment2", UiMapData.Fragment2OBJ);
            ShopEvents.RaiseRefresh();
        }

        //为单个商店分页创建商品条目，单个商品失败时跳过该商品并保留其他商品。
        private static void CreateShotPage(List<shot> shotList, string shopType, List<GameObject> outputObjects)
        {
            foreach (shot s in shotList)
            {
                GameObject childInstance = null;
                try
                {
                    childInstance = GameObject.Instantiate(UiMapData.shop);
                    childInstance.SetActive(false);
                    childInstance.transform.SetParent(UiMapData.shotpet.transform, false);

                    shotData shotData = childInstance.GetComponent<shotData>() ?? childInstance.AddComponent<shotData>();
                    shotData.shot = s;
                    shotData.shoptype = shopType;

                    childInstance.SetActive(true);
                    outputObjects.Add(childInstance);
                }
                catch (Exception ex)
                {
                    string name = s != null ? s.ProductName : "空商品数据";
                    Log.Error($"[shotlord] 创建商品条目失败，分页={shopType}，商品={name}，错误={ex}");
                    if (childInstance != null)
                    {
                        Engine.Object.Destroy(childInstance);
                    }
                }
            }
        }

        //清理商品列表父节点下的旧商品对象。
        public static void ClearAllChildren(Transform parent)
        {
            foreach (Transform child in parent)
            {
                shotData shot = child.GetComponent<shotData>();
                if (shot != null)
                {
                    shot.delect();
                }
            }
        }

        //按分页类型显示对应商品，并调整滚动内容高度。
        public static void showpageUI(string pagetype)
        {
            foreach (GameObject obj in UiMapData.ordinaryOBJ)
            {
                obj.SetActive(false);
            }
            foreach (GameObject obj in UiMapData.Fragment1OBJ)
            {
                obj.SetActive(false);
            }
            foreach (GameObject obj in UiMapData.Fragment2OBJ)
            {
                obj.SetActive(false);
            }
            if (pagetype == "ordinary")
            {
                foreach (GameObject obj in UiMapData.ordinaryOBJ)
                {
                    obj.SetActive(true);
                }
                int hsiz = UiMapData.ordinaryOBJ.Count / 4 + 1;
                RectTransform rt = UiMapData.shotpet.GetComponent<RectTransform>();
                Vector2 size = rt.sizeDelta;
                size.y = 350f * hsiz;
                rt.sizeDelta = size;
            }
            else if (pagetype == "Fragment1")
            {
                foreach (GameObject obj in UiMapData.Fragment1OBJ)
                {
                    obj.SetActive(true);
                }
                int hsiz = UiMapData.Fragment1OBJ.Count / 4 + 1;
                RectTransform rt = UiMapData.shotpet.GetComponent<RectTransform>();
                Vector2 size = rt.sizeDelta;
                size.y = 350f * hsiz;
                rt.sizeDelta = size;
            }
            else if (pagetype == "Fragment2")
            {
                foreach (GameObject obj in UiMapData.Fragment2OBJ)
                {
                    obj.SetActive(true);
                }
                int hsiz = UiMapData.Fragment2OBJ.Count / 4 + 1;
                RectTransform rt = UiMapData.shotpet.GetComponent<RectTransform>();
                Vector2 size = rt.sizeDelta;
                size.y = 350f * hsiz;
                rt.sizeDelta = size;
            }
            if (UiMapData.dsptext != null)
            {
                UiMapData.dsptext.text = "";
            }
        }

        //从强化材料定位到实际出售它的商品和分页，保留商店原有购买流程。
        internal static bool ShowProduct(string defName)
        {
            var tabs = UiMapData.mainUI.transform.Find("shangdian/xuanze");
            foreach (var page in new[] { (UiMapData.Fragment2OBJ, "Fragment2", "shenmingwenzi2"),
                (UiMapData.ordinaryOBJ, "ordinary", "yiban"), (UiMapData.Fragment1OBJ, "Fragment1", "shenmingwenzi1") })
            {
                int index = page.Item1.FindIndex(go => go.GetComponent<shotData>().shot.ProductDefName == defName);
                if (index < 0) continue;
                UICoreStart.ShowShopUI();
                UiMapData.selectShotPage = tabs.Find(page.Item3).gameObject;
                showpageUI(page.Item2);
                var content = (RectTransform)UiMapData.shotpet.transform;
                var scroll = content.GetComponentInParent<RimUnity.UI.ScrollRect>();
                var grid = content.GetComponent<RimUnity.UI.GridLayoutGroup>();
                RimUnity.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                float top = ((RectTransform)page.Item1[index].transform).anchoredPosition.y;
                scroll.StopMovement();
                float offset = Math.Clamp(-top - grid.cellSize.y * .5f, 0, Math.Max(0, content.rect.height - scroll.viewport.rect.height));
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, offset);
                UiMapData.dsptext.text = page.Item1[index].GetComponent<shotData>().shot.ProductDescription;
                page.Item1[index].GetComponent<RimUnity.UI.Button>().Select();
                return true;
            }
            return false;
        }

    }
}
