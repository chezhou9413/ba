using BANWlLib.BaDef;
using BANWlLib.mainUI.ManualUI;
using BANWlLib.Tool;
using BANWlLib.mainUI.MonoComp;
using BANWlLib.mainUI.StudentManual.MonoComp;
using BANWlLib.Warehouse;
using Verse;

namespace BANWlLib.mainUI.StudentManual
{
    //管理学生详情页显示与数据绑定，切换学生时释放上一页图片引用。
    public static class StudentDetailsLord
    {
        public static StudentDetailsController studentDetails;
        private static ManualDataGameComp tracker;

        //查找详情页节点并挂接数据显示控制器。
        public static void LordStudentDetail()
        {
            ManualMapData.StudentDetailOBJ = ManualMapData.StudentManual.transform.Find("Details").gameObject;
            studentDetails = ManualMapData.StudentDetailOBJ.AddComponent<StudentDetailsController>();
        }

        //释放上一页引用后激活并更新数据，图片在布局完成后按当前学生路径加载。
        public static void ShowStudentDetail(BaStudentUI baStudent) => ShowStudentDetail(baStudent, true);

        //从仓库直达使用页，返回时直接回到仓库里的原物品。
        internal static void OpenWarehouseItem(BaStudentDef def, WarehouseItemDef item, WarehouseItemDef upgrade)
        {
            ManualLord.ExecuteManualUI();
            ShowStudentDetail(def.BaStudentUI, false);
            studentDetails.DetailTabs.OpenForItem(item, upgrade);
        }

        //从手册列表点开时单独压入详情，仓库入口则共用手册这一层导航。
        private static void ShowStudentDetail(BaStudentUI baStudent, bool fromList)
        {
            ManualMapData.isOpenDetail = true;
            ManualMapData.StudentDetailOBJ.SetActive(false);
            BAManualUIImageLoader.ClearDetailImages();
            if (tracker == null)
            {
                tracker = Current.Game.GetComponent<ManualDataGameComp>();
            }
            if (studentDetails == null)
            {
                Log.Error("[学生手册] 详情页控制器尚未初始化。");
                return;
            }
            ManualMapData.StudentDetailOBJ.SetActive(true);
            if (fromList) MonoComp_BackButton.instance.setNewObj(ManualMapData.StudentDetailOBJ, null);
            studentDetails.BaStudentUI = baStudent;
            StudentRosterUtility.SyncAllStudentRuntimeState(tracker);
            studentDetails.studentData = StudentRosterUtility.GetStudentData(tracker, baStudent.StudentId);
            studentDetails.setData();
        }

        //关闭详情页后回收已经归还引用的图片。
        public static void CloseStudentDetail()
        {
            ManualMapData.StudentDetailOBJ.SetActive(false);
            BAManualUIImageLoader.ClearDetailImages();
            ManualMapData.isOpenDetail = false;
        }
    }
}
