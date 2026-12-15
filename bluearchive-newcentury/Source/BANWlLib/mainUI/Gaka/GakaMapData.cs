using BANWlLib.BaDef;
using BANWlLib.BANWGamecomp;
using System.Collections.Generic;
using RimUnity;
using Verse;

namespace BANWlLib.mainUI.Gaka
{
    //抽卡结果数据，保存学生身份、PawnKind 和界面展示数据。
    public class gacaData
    {
        public BaStudentDef BaStudentDef;
        public PawnKindDef PawnKindDef;
        public string StudentId;
        public BaStudentUI StudentUI;
        public BaStudentData BaStudentData;
        public int starNum;
        public string AvatarPath;
        public bool isNew = false;
        public bool isUp = false;

        //发放与展示共用本次奖励，首次获得非UP学生时没有附赠道具。
        public Dictionary<Warehouse.WarehouseItemDef, int> RewardItems
        {
            get
            {
                if (BaStudentData == null) return null;
                if (isNew) return isUp ? BaStudentData.OneGakaStudentThingData : null;
                return isUp ? BaStudentData.UpGakaStudentThingData : BaStudentData.GakaStudentThingData;
            }
        }
    }
    //抽卡界面运行时缓存，保存界面预制体、当前卡池和抽卡结果。
    public static class GakaMapData
    {
        public static GameObject Content;
        public static GameObject GakaUIPet;
        internal static RimUnity.Video.VideoPlayer preview;
        public static Gacha selectGachaDef;
        public static GameObject GachaPofab;
        public static GameObject GakaAnimationPofab;
        public static bool presentationAssetsLoaded;
        public static MonoComp.MonoComp_GakaAnimationPofab activeAnimation;
        public static Gamecomp_gakaAction gamecomp_GakaAction;

        internal static readonly List<Gacha> displayedHeads = new();

        public static List<gacaData> gacaDatas = new List<gacaData>();

        public static GameObject ResultList;
        internal static GameObject srFrame;
        internal static GameObject ssrFrame;

        public static GameObject ShotMaskBack;
        public static GameObject GakaShotList;

        //释放演出和卡面引用，预制体与图集由资源系统持有。
        internal static void ReleasePresentationAssets()
        {
            GachaAssets.Clear();
            GachaCardGraphic.Clear();
            presentationAssetsLoaded = false;
            ResultList = null;
            srFrame = null;
            ssrFrame = null;
            GakaAnimationPofab = null;
        }

        //清空抽卡界面的静态对象和结果引用。
        public static void Reset()
        {
            Gakalord.CloseAnimation(activeAnimation);
            ReleasePresentationAssets();
            gacaDatas = new List<gacaData>();
            displayedHeads.Clear();
            preview = null;
            gamecomp_GakaAction = null;
            Content = null;
            GakaUIPet = null;
            selectGachaDef = null;
            GachaPofab = null;
            ShotMaskBack = null;
            GakaShotList = null;
        }
    }
}
