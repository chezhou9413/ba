using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using BANWlLib.BaDef;
using BANWlLib.mainUI.Mission;
using BANWlLib.mainUI.StudentManual;
using BANWlLib.Tool;
using BANWlLib.uicreater.tool;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using RimUnity;
using RimUnity.UI;
using Verse;
using Verse.Noise;

namespace BANWlLib.mainUI.Gaka.MonoComp
{
   //展示抽卡兑换点数与商店条目，并管理兑换界面生命周期。
   public class MonoComp_updataPoit:MonoBehaviour
    {
        public static MonoComp_updataPoit instance;
        public Engine.UI.Text poit_cont;
        public Button openShot;
        public GameObject gakashot;
        private readonly List<(string id, GameObject marker)> ownership = new();
        private Engine.UI.Text shopPoints;
        private int displayedPoints = -1, displayedStudents = -1;
        public ManualDataGameComp tracker;
        //初始化点数显示并绑定商店入口。
        void Start()
        {
            instance = this;
            tracker = Current.Game.GetComponent<ManualDataGameComp>();
            openShot = this.transform.Find("poit_buttom").GetComponent<Button>();
            poit_cont = this.transform.Find("poit_cont").GetComponent<Engine.UI.Text>();
            openShot.onClick.AddListener(() =>
            {
                openGakaShot();
            });
        }

        //打开兑换商店并绑定关闭操作。
        void openGakaShot()
        {
            if (gakashot != null)
            {
                RefreshShopList();
                return;
            }

            UiMapData.isLocKBack = true;
            gakashot = GameObject.Instantiate(GakaMapData.ShotMaskBack, GakaMapData.GakaUIPet.transform, false);
            shopPoints = gakashot.transform.Find("Back/poit_back/Text_cont").GetComponent<Engine.UI.Text>();
            shopPoints.text = poit_cont.text;
            BANWlLib.mainUI.Initialization.BAFullscreenLayout.ConfigureModal(gakashot);
            gakashot.transform.SetAsLastSibling();
            RefreshShopList();
            gakashot.transform.Find("Close").GetComponent<Button>().onClick.AddListener(() => {
                UiMapData.isLocKBack = false;
                ownership.Clear();
                shopPoints = null;
                GameObject.Destroy(gakashot);
                gakashot = null;
            });
        }

        //重建兑换条目并为可见条目绑定学院标志。
        public void RefreshShopList()
        {
            if (gakashot == null)
            {
                return;
            }

            GameObject Content = gakashot.transform.Find("Back/grow_back/Scroll View/Viewport/Content").gameObject;
            for (int i = Content.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(Content.transform.GetChild(i).gameObject);
            }
            ownership.Clear();
            displayedStudents = -1;

            List<BaStudentDef> thingDefs = GetRedeemableStudents();
            foreach(BaStudentDef baStudentDef in thingDefs)
            {
                PawnKindDef kindDef;
                StudentIdentityUtility.TryGetPawnKindDef(baStudentDef.defName, out kindDef);
                BaStudentUI studentUI = baStudentDef.BaStudentUI;
                BaStudentData studentData = baStudentDef.baStudentData;
                string studentId = StudentIdentityUtility.GetStudentId(baStudentDef) ?? StudentIdentityUtility.GetStudentId(kindDef);
                    if (studentUI == null || studentData == null)
                    {
                        continue;
                    }

                    GameObject obj = Instantiate(GakaMapData.GakaShotList, Content.transform, false);
                    obj.transform.Find("StuName").GetComponent<Engine.UI.Text>().text = studentUI.StudentBio.StudentBioName;
                    obj.transform.Find("shouchouback/Text").GetComponent<Engine.UI.Text>().text = "首次奖励可获得["+ studentUI.StudentBio.StudentBioName + "]的神名文字x100]！";
                    imgcvT2d.SetImage(obj.transform.Find("StuXuexiaoIcon").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(studentUI.StudentBio.AcademyLogoPath));
                    obj.transform.Find("selectList/avt").GetComponent<Image>().sprite = RimWorldUISpriteUtil.GetHeadShotSpriteFromKind(kindDef);
                    obj.transform.Find("selectList/box").GetComponent<Image>().sprite = MissionMapData.MissionSprite[studentData.DamageType + "_box"];
                    obj.transform.Find("selectList/pos").GetComponent<Image>().sprite = MissionMapData.MissionSprite[studentData.PosType + "_min"];
                    obj.transform.Find("selectList/Start/StarCont").GetComponent<Engine.UI.Text>().text = studentData.StarCont.ToString();
                    obj.transform.Find("StuXuexiao").GetComponent<Engine.UI.Text>().text =string.IsNullOrEmpty(studentData.stuSchool) ? "未配置学院" : studentData.stuSchool;
                    obj.transform.Find("buttom_zhaomu/Poit").GetComponent <Engine.UI.Text>().text = 200.ToString();
                    obj.transform.Find("buttom_zhaomu").GetComponent<Button>().onClick.AddListener(() =>
                    {
                        LoopBGMManager.playEffAudio("鼠标点击音效");
                        BamessageUI.ShowBaMessageUIQuek("提示", $"是否花费200招募点数兑换 {studentUI.StudentBio.StudentBioName}\n当前持有：{GakaMapData.gamecomp_GakaAction.gacaPoit}", "确认", "取消", () =>
                        {
                            if (GakaMapData.gamecomp_GakaAction.updataGacaPoit(-200))
                            {
                                Gakalord.SelectStu(studentId);
                                BamessageUI.ShowBaMessageUI("兑换成功", $"{studentUI.StudentBio.StudentBioName }加入了你的殖民地", "确认");
                            }
                            else
                            {
                                BamessageUI.ShowBaMessageUI("提示", "招募点数不够！", "确认");
                            }
                        });
                    });
                    obj.name = studentId;
                    ownership.Add((studentId, obj.transform.Find("weihuode").gameObject));
            }
        }

        private List<BaStudentDef> GetRedeemableStudents()
        {
            Gacha selectedGacha = GakaMapData.selectGachaDef;
            if (selectedGacha != null)
            {
                return GetRedeemableStudentsFromGacha(selectedGacha).ToList();
            }

            List<Gacha> gachas = GakaMapData.gamecomp_GakaAction.GetCurrentRandomPool();
            return gachas
                .SelectMany(GetRedeemableStudentsFromGacha)
                .Distinct()
                .ToList();
        }

        private IEnumerable<BaStudentDef> GetRedeemableStudentsFromGacha(Gacha gacha)
        {
            if (gacha == null)
            {
                return Enumerable.Empty<BaStudentDef>();
            }

            GachaPool redeemPool = gacha.isFes ? gacha.FESupthreeStarPool : gacha.upthreeStarPool;
            if (redeemPool?.StudentList.NullOrEmpty() != false)
            {
                return Enumerable.Empty<BaStudentDef>();
            }

            return redeemPool.StudentList;
        }

        //点数改变才排版文字，打开兑换页或获得学生后才检查持有标记。
        private void Update()
        {
            var gameComp = GakaMapData.gamecomp_GakaAction;
            if (gameComp == null) return;
            if (displayedPoints != gameComp.gacaPoit)
            {
                displayedPoints = gameComp.gacaPoit;
                poit_cont.text = displayedPoints.ToString();
                if (shopPoints != null) shopPoints.text = poit_cont.text;
            }
            if (gakashot == null || displayedStudents == tracker.HaveStudent.Count) return;
            displayedStudents = tracker.HaveStudent.Count;
            foreach (var (id, marker) in ownership)
                marker.SetActive(!StudentRosterUtility.IsStudentDef(tracker, id));
        }

        //销毁商店时清理控制器引用。
        void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
