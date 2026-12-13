using BANWlLib.mainUI.pojo;
using newpro;
using System.Collections.Generic;
using System.IO;
using Verse;

namespace BANWlLib
{
    //加载商店配置并处理分页与强化材料跳转。
    public static class shotlord
    {
        private static List<shot> ordinary = new List<shot>();
        private static List<shot> Fragment1 = new List<shot>();
        private static List<shot> Fragment2 = new List<shot>();

        //初始化只读取配置，商品控件随商店打开创建。
        public static bool Initializeshotlord()
        {
            ClearStaticShotLists();
            jsonlordshot();
            if (UiMapData.shotpet == null || UiMapData.shop == null)
            {
                Log.Error("[shotlord] 缺少商店列表父节点或商品预制体。");
                return false;
            }
            UiMapData.shotpet.AddComponent<ShopGrid>().ShowPage(ordinary);
            return true;
        }

        //清理静态商品列表，防止读档时重复创建商品
        private static void ClearStaticShotLists()
        {
            ordinary.Clear();
            Fragment1.Clear();
            Fragment2.Clear();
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

        //切换分页时只替换数据，沿用当前窗口中的商品控件。
        public static void showpageUI(string pagetype)
        {
            var page = pagetype switch
            {
                "ordinary" => ordinary,
                "Fragment1" => Fragment1,
                "Fragment2" => Fragment2,
                _ => throw new System.ArgumentException("未知商店分页：" + pagetype)
            };
            UiMapData.shotpet.GetComponent<ShopGrid>().ShowPage(page);
        }

        //定位对应商品，传入材料缺口时按每份数量换算要购买的份数。
        internal static bool ShowProduct(string defName, int quantity = 0)
        {
            var tabs = UiMapData.mainUI.transform.Find("shangdian/xuanze");
            foreach (var (items, tab) in new[] { (Fragment2, "shenmingwenzi2"),
                (ordinary, "yiban"), (Fragment1, "shenmingwenzi1") })
            {
                var product = items.Find(item => item.ProductDefName == defName);
                if (product == null) continue;
                UICoreStart.ShowShopUI();
                UiMapData.selectShotPage = tabs.Find(tab).gameObject;
                int units = quantity > 0 ? 1 + (quantity - 1) / product.ProductAmount : 0;
                UiMapData.shotpet.GetComponent<ShopGrid>().ShowPage(items, product, units);
                return true;
            }
            return false;
        }
    }
}
