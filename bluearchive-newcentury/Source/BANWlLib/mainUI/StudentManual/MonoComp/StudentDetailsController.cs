using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using BANWlLib.BaDef;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using BANWlLib.StudentEquipment;
using BANWlLib.StudentGrowth;
using BANWlLib.uicreater.tool;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimWorld;
using System;
using System.Diagnostics;
using System.Linq;
using RimUnity;
using RimUnity.UI;
using Verse;

namespace BANWlLib.mainUI.StudentManual.MonoComp
{
    //绑定学生详情、能力和出击数据，图片引用由对应控件管理。
    public class StudentDetailsController : MonoBehaviour
    {
        public static bool isWring = false;
        private bool deployInProgress = false;
        public BaStudentUI BaStudentUI;
        public StudentData studentData;
        private GameObject infoObj;
        private Image BackgroundImage;
        private Image Characterimage;
        private Engine.UI.Text CharacterName;
        private Engine.UI.Text CharacterLv;
        private Button DeployButton;
        private Button WithdrawButton;
        private static ManualDataGameComp tracker;
        private Image CharacterType;
        private GameObject CharacterStar;
        private GameObject SkillsBar;
        private GameObject mainInfo;
        private GameObject StudentBioContent;
        internal StudentInfoType DetailTabs { get; private set; }
        //原生偏移和缩放二维向量
        private Vector2 originalSize = Vector2.zero;
        private Vector2 originalOffset = Vector2.zero;
        //缓存学生详情控件并绑定出击交互。
        void Awake()
        {
            StudentBioContent = transform.Find("Background").transform.Find("mainInfo").transform.Find("StudentBio").transform.Find("Background").transform.Find("Scroll View").transform.Find("Viewport").transform.Find("Content").gameObject;
            mainInfo = transform.Find("Background").transform.Find("mainInfo").gameObject;
            DetailTabs = mainInfo.GetComponentInChildren<StudentInfoType>(true);
            SkillsBar = transform.Find("Background").transform.Find("mainInfo").transform.Find("StudentInfo").transform.Find("Skills").transform.Find("SkillsBar").gameObject;
            BackgroundImage = transform.Find("Background").GetComponent<Image>();
            Characterimage = transform.Find("Background").transform.Find("Characterimage").GetComponent<Image>();
            CharacterName = transform.Find("Background").transform.Find("CharacterInfo").transform.Find("CharacterName").GetComponent<Engine.UI.Text>();
            CharacterLv = transform.Find("Background").transform.Find("CharacterInfo").transform.Find("CharacterLv").GetComponent<Engine.UI.Text>();
            CharacterType = transform.Find("Background").transform.Find("CharacterInfo").transform.Find("CharacterType").GetComponent<Image>();
            CharacterStar = transform.Find("Background").transform.Find("CharacterInfo").transform.Find("CharacterStar").gameObject;
            DeployButton = transform.Find("Background").transform.Find("Info").transform.Find("DeployButton").GetComponent<Button>();
            WithdrawButton = transform.Find("Background").transform.Find("Info").transform.Find("WithdrawButton").GetComponent<Button>();
            infoObj = transform.Find("Background").transform.Find("Info").gameObject;
            SetDeployButtomLogin();
        }
        //保留手册控制器的显式启用入口。
        void Enable()
        {

        }

        //取得手册存档组件并同步学生运行状态。
        private static ManualDataGameComp GetTracker()
        {
            tracker = Current.Game?.GetComponent<ManualDataGameComp>();
            StudentRosterUtility.SyncAllStudentRuntimeState(tracker);
            return tracker;
        }

        //将当前学生资料与图片路径绑定到详情控件。
        public void setData()
        {
            try
            {
                tracker = GetTracker();
                imgcvT2d.SetImage(BackgroundImage, imgcvT2d.getRimWorldImgPath(BaStudentUI.BackgroundPath));
                imgcvT2d.SetImage(Characterimage, imgcvT2d.getRimWorldImgPath(BaStudentUI.CharacterimagePath));
                imgcvT2d.SetImage(CharacterType, imgcvT2d.getRimWorldImgPath(BaStudentUI.CharacterTypePath));
                CharacterName.text = BaStudentUI.StudentName;
                studentData = StudentRosterUtility.GetStudentData(tracker, BaStudentUI.StudentId);
                DetailTabs.BindStudent(studentData);
                RefreshLevel();
                SetCharacterimageSizeAndOffset();
                SetDeployButton();
                RefreshStars();
                SetInfoObj();
                SetSkills();
                SetActiveAbilitySet();
                SetWapenUI();
                SetStudentBio();
            }
            catch (Exception e)
            {
                Log.Error("[StudentDetailsController] 设置数据时发生错误: " + e.Message);
            }
        }

        //经验入账后同步左侧立绘等级，保留当前页签和选中的学生。
        internal void RefreshLevel() => CharacterLv.text = "Lv." + (studentData?.StudentLv ?? 1);

        //升星结果沿用当前角色已经加载的立绘。
        internal Sprite Portrait => Characterimage.sprite;

        //判断当前学生是否已有存活 Pawn，控制出击和召回按钮状态。
        private bool HasActiveStudentPawn()
        {
            return studentData != null &&
                   studentData.StudentPawn != null &&
                   !studentData.StudentPawn.DestroyedOrNull() &&
                   !studentData.StudentPawn.Dead;
        }

        //判断当前学生是否已出击或正在空投，防止重复生成同一学生。
        private bool IsStudentDeployedOrPending()
        {
            if (HasActiveStudentPawn())
            {
                return true;
            }

            return BaStudentUI != null &&
                   PawnDropHelper.HasPendingPawnForDefName(BaStudentUI.StudentId);
        }

        //根据学生状态刷新出击与撤回按钮。
        void SetDeployButton()
        {
            tracker = GetTracker();
            if (BaStudentUI != null)
            {
                studentData = StudentRosterUtility.GetStudentData(tracker, BaStudentUI.StudentId);
            }

            DeployButton.gameObject.SetActive(true);
            WithdrawButton.gameObject.SetActive(false);
            DeployButton.interactable = false;
            WithdrawButton.interactable = true;

            if (studentData == null)
            {
                DeployButton.transform.Find("mask").gameObject.SetActive(true);
                DeployButton.transform.Find("lock").gameObject.SetActive(true);
                DeployButton.interactable = false;
            }
            else if (IsStudentDeployedOrPending())
            {
                DeployButton.transform.Find("mask").gameObject.SetActive(false);
                DeployButton.transform.Find("lock").gameObject.SetActive(false);
                DeployButton.gameObject.SetActive(false);
                WithdrawButton.gameObject.SetActive(true);
            }
            else if (!studentData.isGoing)
            {
                DeployButton.transform.Find("mask").gameObject.SetActive(false);
                DeployButton.transform.Find("lock").gameObject.SetActive(false);
                DeployButton.interactable = true;
            }
            else
            {
                DeployButton.gameObject.SetActive(false);
                WithdrawButton.gameObject.SetActive(true);
            }
        }

        //立即显示学生撤回后的按钮状态。
        void ShowWithdrawStateImmediately()
        {
            DeployButton.interactable = false;
            DeployButton.gameObject.SetActive(false);
            WithdrawButton.gameObject.SetActive(true);
        }

        //保留学生详情控制器的启动入口。
        void Start()
        {

        }
        //绑定学生出击与撤回按钮事件。
        void SetDeployButtomLogin()
        {
            DeployButton.onClick.AddListener(() =>
            {
                try
                {
                    if (deployInProgress)
                    {
                        return;
                    }

                    tracker = GetTracker();
                    studentData = StudentRosterUtility.GetStudentData(tracker, BaStudentUI.StudentId);
                    if (studentData == null)
                    {
                        Log.Warning("[StudentDetailsController] 找不到当前学生存档数据，无法执行出击。");
                        SetDeployButton();
                        return;
                    }
                    if (studentData.isGoing || HasActiveStudentPawn())
                    {
                        SetDeployButton();
                        return;
                    }
                    if (PawnDropHelper.HasPendingPawnForDefName(BaStudentUI.StudentId))
                    {
                        SetDeployButton();
                        return;
                    }

                    deployInProgress = true;
                    DeployButton.interactable = false;
                    Pawn pawn = PawnDropHelper.DropPawnsByDefName(BaStudentUI.StudentId);
                    if (pawn != null)
                    {
                        StudentRosterUtility.BindStudentPawn(studentData, pawn);
                        ShowWithdrawStateImmediately();
                        SetDeployButton();
                        LoopBGMManager.playEffAudio("出击音效");
                        lordStudentPawninfo(pawn,studentData);
                        Find.LetterStack.ReceiveLetter("学生抵达：" + BaStudentUI.StudentName + "", "学生" + BaStudentUI.StudentName + "已经抵达了老师的主殖民地！", LetterDefOf.PositiveEvent, pawn);
                        StudentManualEvents.RaiseRefresh();
                        StudentManualEvents.resetUIlistRefresh();
                    }
                }
                catch (Exception e)
                {
                    Log.Error("[StudentDetailsController] 出击按钮点击时发生错误: " + e.Message);
                }
                finally
                {
                    deployInProgress = false;
                    SetDeployButton();
                }
            });
            WithdrawButton.onClick.AddListener(() =>
            {
                tracker = GetTracker();
                studentData = StudentRosterUtility.GetStudentData(tracker, BaStudentUI.StudentId);
                if (studentData == null)
                {
                    SetDeployButton();
                    return;
                }
                if (!isWring)
                {
                    BamessageUI.ShowBaMessageUI("提醒", "学生满血、没有生病并且位于地图上时可以召回。\n召回会保留学生装备栏和身上对应的系列装备。其他自行穿戴的实物请先取下。\n学生死亡后保留星级和等级，装备栏中的物品返还仓库。", "了解");
                    isWring = true;
                    return;
                }
                if (studentData.StudentPawn == null || studentData.StudentPawn.DestroyedOrNull() || studentData.StudentPawn.Dead)
                {
                    SetDeployButton();
                }
                else if (!pawnUtils.IsAtFullHealth_IgnoreBenign(studentData.StudentPawn))
                {
                    BamessageUI.ShowBaMessageUI("召回失败", BaStudentUI.StudentName + " 仍有以下状态，恢复后才能召回：\n" +
                        pawnUtils.RecallHealthBlockers(studentData.StudentPawn), "返回");
                }
                else if (!studentData.StudentPawn.Spawned)
                {
                    BamessageUI.ShowBaMessageUI("召回失败", BaStudentUI.StudentName + "在远征队时无法召回!", "返回");
                }
                else
                {
                    LoopBGMManager.playEffAudio("出击音效");
                    StudentLoadout.ImportWorn(studentData);
                    pawnUtils.setStudentSave(studentData.StudentPawn, tracker);
                    studentData.StudentPawn.Destroy();
                    StudentRosterUtility.ClearStudentPawn(studentData);
                    SetDeployButton();
                    StudentManualEvents.RaiseRefresh();
                    StudentManualEvents.resetUIlistRefresh();
                }
            });
        }

        //绑定定位、武器伤害类型和防御类型等标签图片。
        void SetInfoObj()
        {
            if (BaStudentUI.infotagImagePath1 == null || BaStudentUI.infotagImagePath1 == "")
            {
                infoObj.transform.Find("InfoTag1").gameObject.SetActive(false);
            }
            else
            {
                infoObj.transform.Find("InfoTag1").gameObject.SetActive(true);
                imgcvT2d.SetImage(infoObj.transform.Find("InfoTag1").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(BaStudentUI.infotagImagePath1));
            }
            if (BaStudentUI.infotagImagePath2 == null || BaStudentUI.infotagImagePath2 == "")
            {
                infoObj.transform.Find("InfoTag2").gameObject.SetActive(false);
            }
            else
            {
                infoObj.transform.Find("InfoTag2").gameObject.SetActive(true);
                imgcvT2d.SetImage(infoObj.transform.Find("InfoTag2").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(BaStudentUI.infotagImagePath2));
            }
            if (BaStudentUI.infotagImagePath3 == null || BaStudentUI.infotagImagePath3 == "")
            {
                infoObj.transform.Find("InfoTag3").gameObject.SetActive(false);
            }
            else
            {
                infoObj.transform.Find("InfoTag3").gameObject.SetActive(true);
                imgcvT2d.SetImage(infoObj.transform.Find("InfoTag3").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(BaStudentUI.infotagImagePath3));
            }
            if (BaStudentUI.infotagImagePath4 == null || BaStudentUI.infotagImagePath4 == "")
            {
                infoObj.transform.Find("InfoTag4").gameObject.SetActive(false);
            }
            else
            {
                infoObj.transform.Find("InfoTag4").gameObject.SetActive(true);
                imgcvT2d.SetImage(infoObj.transform.Find("InfoTag4").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(BaStudentUI.infotagImagePath4));
            }
        }
        //应用学生立绘的尺寸和位置配置。
        void SetCharacterimageSizeAndOffset()
        {
            if (originalSize == Vector2.zero)
            {
                originalSize = Characterimage.rectTransform.sizeDelta;
            }
            if (originalOffset == Vector2.zero)
            {
                originalOffset = Characterimage.rectTransform.anchoredPosition;
            }

            Characterimage.rectTransform.sizeDelta = originalSize * BaStudentUI.CharacterimageOffsetSize;
            Characterimage.rectTransform.anchoredPosition = originalOffset + new Vector2(BaStudentUI.CharacterimageOffsetX, BaStudentUI.CharacterimageOffsetY);


        }

        //按学生星级居中创建星标。
        internal void RefreshStars()
        {
            int childCount = CharacterStar.transform.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                CharacterStar.transform.GetChild(i).gameObject.SetActive(false);
                Destroy(CharacterStar.transform.GetChild(i).gameObject);
            }

            //居中排列。
            int totalStars = studentData != null && StudentIdentityUtility.TryGetStudentDef(studentData.DefName, out var def)
                ? StudentStarProgress.Display(studentData, def) : BaStudentUI.CharacterStarCount;
            float starSpacing = 50f; // 调整这个值来改变星星之间的间距

            // 计算初始偏移量
            float startX = 0f;
            if (totalStars % 2 == 0) // 星星总数为偶数
            {
                startX = (totalStars / 2 - 0.5f) * -starSpacing;
            }
            else // 星星总数为奇数
            {
                startX = (totalStars / 2) * -starSpacing;
            }
            // 循环实例化并放置每一颗星星
            for (int i = 0; i < totalStars; i++)
            {
                GameObject starObj = GameObject.Instantiate(ManualMapData.StarOBJ);
                starObj.transform.SetParent(CharacterStar.transform, false);
                RectTransform rt = starObj.GetComponent<RectTransform>();
                float xPos = startX + (i * starSpacing);
                rt.anchoredPosition = new Vector2(xPos, 0);
            }
        }

        //根据学生资料生成技能展示内容。
        void SetSkills()
        {
            // 射击 (Shooting)
            SkillsBar.transform.Find("Shooting").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Shooting.ToString();
            SkillsBar.transform.Find("Shooting").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Shooting / 20f;

            // 格斗 (Melee)
            SkillsBar.transform.Find("Melee").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Melee.ToString();
            SkillsBar.transform.Find("Melee").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Melee / 20f;

            // 建造 (Construction)
            SkillsBar.transform.Find("Construction").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Construction.ToString();
            SkillsBar.transform.Find("Construction").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Construction / 20f;

            // 采矿 (Mining)
            SkillsBar.transform.Find("Mining").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Mining.ToString();
            SkillsBar.transform.Find("Mining").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Mining / 20f;

            // 烹饪 (Cooking)
            SkillsBar.transform.Find("Cooking").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Cooking.ToString();
            SkillsBar.transform.Find("Cooking").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Cooking / 20f;

            // 种植 (Plants)
            SkillsBar.transform.Find("Plants").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Plants.ToString();
            SkillsBar.transform.Find("Plants").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Plants / 20f;

            // 动物 (Animals)
            SkillsBar.transform.Find("Animals").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Animals.ToString();
            SkillsBar.transform.Find("Animals").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Animals / 20f;

            // 手工 (Crafting)
            SkillsBar.transform.Find("Crafting").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Crafting.ToString();
            SkillsBar.transform.Find("Crafting").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Crafting / 20f;

            // 艺术 (Artistic)
            SkillsBar.transform.Find("Artistic").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Artistic.ToString();
            SkillsBar.transform.Find("Artistic").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Artistic / 20f;

            // 医疗 (Medical)
            SkillsBar.transform.Find("Medical").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Medical.ToString();
            SkillsBar.transform.Find("Medical").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Medical / 20f;

            // 社交 (Social)
            SkillsBar.transform.Find("Social").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Social.ToString();
            SkillsBar.transform.Find("Social").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Social / 20f;

            // 智识 (Intellectual)
            SkillsBar.transform.Find("Intellectual").transform.Find("Value").GetComponent<Engine.UI.Text>().text = BaStudentUI.Skills.Intellectual.ToString();
            SkillsBar.transform.Find("Intellectual").transform.Find("bar").GetComponent<Image>().fillAmount = BaStudentUI.Skills.Intellectual / 20f;
        }

        //把角色运行信息同步到手册学生数据。
        public static void lordStudentPawninfo(Pawn pawn,StudentData studentDataref)
        {
            tracker = GetTracker();
            HumanIntPropertyComp humanIntProperty = pawn.GetComp<HumanIntPropertyComp>();
            StudentSave studentSave = StudentRosterUtility.GetStudentSave(tracker, studentDataref.DefName);
            if (studentSave != null)
            {
                float lv = studentSave.StudentLv;
                pawnUtils.SetStudentLv(pawn, lv);
                humanIntProperty.SetValue(studentSave.StudentExtra);
                foreach (SkillRecord record in pawn.skills.skills)
                {
                    //首次出击前使用过仓库道具的学生还没有地图技能快照。
                    if (studentSave.SkillXPs.TryGetValue(record.def.defName, out int level))
                        record.levelInt = level;
                }
            }
        }

        //显示当前学生的主动及被动技能信息与图标。
        void SetActiveAbilitySet()
        {
            GameObject Abilityinfo = mainInfo.transform.Find("StudentInfo").transform.Find("Abilityinfo").gameObject;
            GameObject Ability1 = mainInfo.transform.Find("StudentInfo").transform.Find("ActiveAbilitySet").transform.Find("Ability1").gameObject;
            Vector2 petPos = new Vector2(50, -50);
            if (BaStudentUI.Ability1 == null)
            {
                Ability1.SetActive(false);
            }
            else
            {
                ActiveInfoShow activeInfo = Ability1.transform.Find("Button").GetComponent<ActiveInfoShow>();
                if (activeInfo == null)
                {
                    activeInfo = Ability1.transform.Find("Button").gameObject.AddComponent<ActiveInfoShow>();
                }
                activeInfo.Abilityinfo = Abilityinfo;
                activeInfo.BaStudentUI = BaStudentUI;
                activeInfo.penter = Ability1;
                activeInfo.ID = "A1";
                Image back = Ability1.transform.Find("back").GetComponent<Image>();
                imgcvT2d.SetImage(back, imgcvT2d.getRimWorldImgPath(BaStudentUI.Ability1.AbilityImagePath));
                back.rectTransform.anchoredPosition = petPos + new Vector2(BaStudentUI.Ability1.offSetX, BaStudentUI.Ability1.offSetY);
                Ability1.transform.Find("AbilityType").GetComponent<Engine.UI.Text>().text = BaStudentUI.Ability1.AbilityTypeText;

            }

            GameObject Ability2 = mainInfo.transform.Find("StudentInfo").transform.Find("ActiveAbilitySet").transform.Find("Ability2").gameObject;
            if (BaStudentUI.Ability2 == null)
            {
                Ability2.SetActive(false);
            }
            else
            {
                ActiveInfoShow activeInfo2 = Ability2.transform.Find("Button").GetComponent<ActiveInfoShow>();
                if (activeInfo2 == null)
                {
                    activeInfo2 = Ability2.transform.Find("Button").gameObject.AddComponent<ActiveInfoShow>();
                }
                activeInfo2.Abilityinfo = Abilityinfo;
                activeInfo2.BaStudentUI = BaStudentUI;
                activeInfo2.penter = Ability2;
                activeInfo2.ID = "A2";
                Image back = Ability2.transform.Find("back").GetComponent<Image>();
                imgcvT2d.SetImage(back, imgcvT2d.getRimWorldImgPath(BaStudentUI.Ability2.AbilityImagePath));
                back.rectTransform.anchoredPosition = petPos + new Vector2(BaStudentUI.Ability2.offSetX, BaStudentUI.Ability2.offSetY);
                Ability2.transform.Find("AbilityType").GetComponent<Engine.UI.Text>().text = BaStudentUI.Ability2.AbilityTypeText;
            }


            // 处理三号技能 (Ability3)
            GameObject Ability3 = mainInfo.transform.Find("StudentInfo").transform.Find("ActiveAbilitySet").transform.Find("Ability3").gameObject;
            if (BaStudentUI.Ability3 == null)
            {
                Ability3.SetActive(false);
            }
            else
            {
                ActiveInfoShow activeInfo3 = Ability3.transform.Find("Button").GetComponent<ActiveInfoShow>();
                if (activeInfo3 == null)
                {
                    activeInfo3 = Ability3.transform.Find("Button").gameObject.AddComponent<ActiveInfoShow>();
                }
                activeInfo3.Abilityinfo = Abilityinfo;
                activeInfo3.BaStudentUI = BaStudentUI;
                activeInfo3.penter = Ability3;
                activeInfo3.ID = "A3";
                Image back = Ability3.transform.Find("back").GetComponent<Image>();
                imgcvT2d.SetImage(back, imgcvT2d.getRimWorldImgPath(BaStudentUI.Ability3.AbilityImagePath));
                back.rectTransform.anchoredPosition = petPos + new Vector2(BaStudentUI.Ability3.offSetX, BaStudentUI.Ability3.offSetY);
                Ability3.transform.Find("AbilityType").GetComponent<Engine.UI.Text>().text = BaStudentUI.Ability3.AbilityTypeText;
            }

            // 处理四号技能 (Ability4)
            GameObject Ability4 = mainInfo.transform.Find("StudentInfo").transform.Find("ActiveAbilitySet").transform.Find("Ability4").gameObject;
            if (BaStudentUI.Ability4 == null)
            {
                Ability4.SetActive(false);
            }
            else
            {
                ActiveInfoShow activeInfo4 = Ability4.transform.Find("Button").GetComponent<ActiveInfoShow>();
                if (activeInfo4 == null)
                {
                    activeInfo4 = Ability4.transform.Find("Button").gameObject.AddComponent<ActiveInfoShow>();
                }
                activeInfo4.Abilityinfo = Abilityinfo;
                activeInfo4.BaStudentUI = BaStudentUI;
                activeInfo4.penter = Ability4;
                activeInfo4.ID = "A4";
                Image back = Ability4.transform.Find("back").GetComponent<Image>();
                imgcvT2d.SetImage(back, imgcvT2d.getRimWorldImgPath(BaStudentUI.Ability4.AbilityImagePath));
                back.rectTransform.anchoredPosition = petPos + new Vector2(BaStudentUI.Ability4.offSetX, BaStudentUI.Ability4.offSetY);
                Ability4.transform.Find("AbilityType").GetComponent<Engine.UI.Text>().text = BaStudentUI.Ability4.AbilityTypeText;
            }
        }

        //绑定学生武器图片与文字信息。
        void SetWapenUI()
        {
            if (BaStudentUI.WapenUI.WapenTypeText != null)
            {
                mainInfo.transform.Find("StudentInfo").transform.Find("wapen").gameObject.SetActive(true);
                imgcvT2d.SetImage(mainInfo.transform.Find("StudentInfo").transform.Find("wapen").transform.Find("wapenImage").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(BaStudentUI.WapenUI.WapenUIImagePath));
                mainInfo.transform.Find("StudentInfo").transform.Find("wapen").transform.Find("TypeBack").transform.Find("Text").GetComponent<Engine.UI.Text>().text = BaStudentUI.WapenUI.WapenTypeText;
            }
            else
            {
                mainInfo.transform.Find("StudentInfo").transform.Find("wapen").gameObject.SetActive(false);
            }
        }

        //绑定头像、学院标志与个人资料。
        void SetStudentBio()
        {
            if (BaStudentUI.StudentBio.StudentBioName != null)
            {
                GameObject gameObject = StudentBioContent.transform.Find("StudentAvatar").gameObject;
                imgcvT2d.SetImage(gameObject.GetComponent<Image>(), BaStudentUI.StudentAvatar);
                gameObject.transform.Find("StudentDesp").GetComponent<Engine.UI.Text>().text = BaStudentUI.StudentBio.StudentDesp;
                gameObject.transform.Find("StudentName").GetComponent<Engine.UI.Text>().text = BaStudentUI.StudentBio.StudentBioName;
                imgcvT2d.SetImage(gameObject.transform.Find("AcademyLogo").GetComponent<Image>(), imgcvT2d.getRimWorldImgPath(BaStudentUI.StudentBio.AcademyLogoPath));
                StudentBioContent.transform.Find("StudentCard").GetComponent<Engine.UI.Text>().text = BaStudentUI.StudentBio.StudentCard;
                LayoutRebuilder.ForceRebuildLayoutImmediate(StudentBioContent.transform.Find("StudentCard").GetComponent<Engine.UI.Text>().rectTransform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(StudentBioContent.transform.Find("StudentAvatar").GetComponent<RectTransform>());
            }
        }
    }
}
