using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using BANWlLib.BaDef;
using BANWlLib.mainUI.MonoComp;
using BANWlLib.mainUI.pojo;
using BANWlLib.mainUI.StudentManual.MonoComp;
using BANWlLib.Tool;
using MyCoolMusicMod;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimUnity;
using RimUnity.UI;
using Verse;
using BANWlLib.StudentEquipment;

namespace BANWlLib.mainUI.StudentManual
{
    public static class ManualLord
    {
        public static ManualDataGameComp tracker;
        public static void lord()
        {
            tracker = Current.Game.GetComponent<ManualDataGameComp>();
            StudentRosterUtility.SyncAllStudentRuntimeState(tracker);
            BindReturnAndStart();
            StudentDetailsLord.LordStudentDetail();
        }

        public static void BindReturnAndStart()
        {
            ManualMapData.StudentManual = UiMapData.mainUI.transform.Find("cangku").gameObject;
            UiMapData.mainUI.transform.Find("Buttom").transform.Find("cangku").GetComponent<Button>().onClick.AddListener(() =>
            {
                foreach (StudentData studentData in tracker.HaveStudent)
                {
                    if (studentData.StudentPawn != null)
                    {
                        studentData.StudentLv = pawnUtils.getStudentLv(studentData.StudentPawn);
                    }
                }
                ExecuteManualUI();
            });
            lordStudentDef();
            lordPrefab();
            lordStudentlist();
            ManualMapData.StudentManual.transform.Find("cangkulizt").transform.Find("typeButtm").gameObject.AddComponent<StudentTypeButtomController>();
            lordPawnRef();
            addSelectDetails();
        }

        //为当前引擎建立学生列表，虚拟网格仅创建视口附近的卡片。
        public static void lordStudentlist()
        {
            ManualMapData.ManualScrollView.AddComponent<StudentVirtualGrid>();
        }

        public static void lordPrefab()
        {
            ManualMapData.StudentListOBJ = UiMapData.bundle.LoadAsset<GameObject>("Assets/Scenes/Resources/UI/StudentList.prefab");
            ManualMapData.StarOBJ = UiMapData.bundle.LoadAsset<GameObject>("Assets/Scenes/Resources/UI/star.prefab");
            ManualMapData.ManualScrollView = UiMapData.mainUI.transform.Find("cangku").transform.Find("cangkulizt").transform.Find("Scroll View").transform.Find("Viewport").transform.Find("Content").gameObject;
        }
        //每次进入手册时先收起上次从仓库直达的详情。
        public static void ExecuteManualUI()
        {
            if (ManualMapData.StudentDetailOBJ.activeSelf) StudentDetailsLord.CloseStudentDetail();
            ManualMapData.isOpenManual = true;
            StudentRosterUtility.SyncAllStudentRuntimeState(tracker);
            ManualMapData.StudentManual.SetActive(true);
            StudentManualEvents.RaiseRefresh();
            StudentManualEvents.resetUIlistRefresh();
            MonoComp_BackButton.instance.setNewObj(ManualMapData.StudentManual, "bgm4");
            LoopBGMManager.switchUiBgm("bgm4");
        }

        public static void lordStudentDef()
        {
            ManualMapData.StudentList = DefDatabase<BaStudentDef>.AllDefsListForReading;

            if (ManualMapData.StudentList.NullOrEmpty())
            {
                return;
            }

            foreach (BaStudentDef baStudentDef in ManualMapData.StudentList)
            {
                if (baStudentDef == null)
                {
                    continue;
                }

                // 检查BaStudentUI是否为null
                if (baStudentDef.BaStudentUI == null)
                {
                    continue;
                }

                // 如果StudentName为"Auto"，则使用label作为学生名称
                if (baStudentDef.BaStudentUI.StudentName == "Auto")
                {
                    baStudentDef.BaStudentUI.StudentName = baStudentDef.label;
                }
                baStudentDef.BaStudentUI.StudentId = StudentIdentityUtility.GetStudentId(baStudentDef);
                ManualMapData.studentUIList.Add(baStudentDef.BaStudentUI);
            }


            // 记录学生头像路径，头像在列表实际显示时再解码。
            foreach (BaStudentUI baStudentUI in ManualMapData.studentUIList)
            {
                baStudentUI.StudentAvatarPath = baStudentUI.StudentAvatar;
                baStudentUI.StudentAvatarSprite = null;
            }
        }
        //此函数用于赋值缺失引用的pawn读档时调用
        public static void lordPawnRef()
        {
            StudentRosterUtility.SyncAllStudentRuntimeState(tracker);
        }

        //在学生详情页挂载并绑定页签预制体。
        public static void addSelectDetails()
        {
            var main = UiMapData.mainUI.transform.Find("cangku/Details/Background/mainInfo");
            var original = main.Find("SelectButtom");
            var tabs = EquipmentView.Create("StudentDetailTabs", main, original.Find("StudentBioText").GetComponent<RimUnity.UI.Text>().font);
            original.gameObject.SetActive(false);
            var controller = tabs.gameObject.AddComponent<StudentInfoType>();
            controller.Initialize(main.Find("StudentInfo").gameObject, main.Find("StudentBio").gameObject);
            tabs.gameObject.SetActive(true);
        }
    }
}
