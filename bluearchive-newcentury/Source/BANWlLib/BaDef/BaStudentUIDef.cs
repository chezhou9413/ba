using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace BANWlLib.BaDef
{
    //学生简介配置，保存图鉴简介页显示的文字与学院图标路径。
    public class StudentBio
    {
        public string StudentDesp;
        public string StudentBioName;
        public string AcademyLogoPath;
        public string StudentCard;
    }

    //武器界面配置，保存图鉴中武器图标和武器类型文本。
    public class WapenUI
    {
        public string WapenUIImagePath;
        public string WapenTypeText;
        //各形态可分别指定专武名称、专一固定属性和各星级的强化技能。
        public string weaponName;
        public StudentGrowth.WeaponBaseStats weaponBaseStats;
        public List<StudentGrowth.WeaponSkill> weaponSkills;
    }

    //学生技能展示配置，保存图鉴界面显示的各项技能等级。
    public class Skills
    {
        public int Shooting = 0;
        public int Melee = 0;
        public int Construction = 0;
        public int Mining = 0;
        public int Cooking = 0;
        public int Plants = 0;
        public int Animals = 0;
        public int Crafting = 0;
        public int Artistic = 0;
        public int Medical = 0;
        public int Social = 0;
        public int Intellectual = 0;
    }

    //学生能力展示配置，保存技能图标、标题、说明和界面偏移。
    public class Ability
    {
        public string AbilityImagePath;
        public string AbilityTypeText;
        public string AbilityTitle;
        public string AbilitySubtitle;
        public string AbilityIntroduction;
        public float offSetX = 0f;
        public float offSetY = 0f;
    }

    //学生 UI 数据配置，保存图鉴、抽卡和任务界面需要展示的学生资源。
    public class BaStudentUI
    {
        public string StudentAvatar;
        public string StudentName = "Auto";
        public string BackgroundPath;
        public string CharacterimagePath;
        public float CharacterimageOffsetSize = 1f;
        public float CharacterimageOffsetX = 0f;
        public float CharacterimageOffsetY = 0f;
        //神秘解放立绘按原图框等比缩放，偏移以 1440 高的演出舞台为准，右、上为正。
        public float StarUpPortraitScale = 1f;
        public float StarUpPortraitOffsetX;
        public float StarUpPortraitOffsetY;
        public string CharacterTypePath;
        public int CharacterStarCount = 3;
        public string infotagImagePath1;
        public string infotagImagePath2;
        public string infotagImagePath3;
        public string infotagImagePath4;
        // 头像图像资源缓存，自动获取缓存。
        public Sprite StudentAvatarSprite;
        // 学生身份缓存，保存当前 studentId。
        public string StudentId;
        // 头像图片路径，自动获取缓存。
        public string StudentAvatarPath;
        public Skills Skills = new Skills();
        public Ability Ability1 = new Ability();
        public Ability Ability2 = new Ability();
        public Ability Ability3 = new Ability();
        public Ability Ability4 = new Ability();
        public WapenUI WapenUI = new WapenUI();
        public StudentBio StudentBio = new StudentBio();
    }

    //新学生数据 Def，保存学生身份、PawnKind 和界面数据。
    public class BaStudentDef : Def
    {
        public PawnKindDef kindDef;
        public string studentId;
        public BaStudentUI BaStudentUI;
        public BaStudentData baStudentData;
    }

    //学生玩法数据配置，保存属性类型、定位、抽卡返还和学生资源路径。
    public class BaStudentData
    {
        public damageType DamageType;
        public damageType DefenseType;
        public posType PosType;
        public int StarCont;
        public string DraggableAudio;
        //非UP情况下重复获得学生时发放。
        public Dictionary<Warehouse.WarehouseItemDef, int> GakaStudentThingData = new();
        //当期UP学生重复获得时发放。
        public Dictionary<Warehouse.WarehouseItemDef, int> UpGakaStudentThingData = new();
        //当期UP学生首次加入名册时附赠。
        public Dictionary<Warehouse.WarehouseItemDef, int> OneGakaStudentThingData = new();
        public string avtTexPath;
        public string stuSchool;
    }

    //学生攻击或防御属性类型，表达不同伤害体系的分类。
    public enum damageType
    {
        Explosion,
        Mysterious,
        Vibration,
        Through,
        Composite
    }

    //学生战斗定位类型，表达任务和图鉴中展示的位置分类。
    public enum posType
    {
        Assist,
        Henc,
        Medical,
        Tank,
        Vehicle
    }
}
