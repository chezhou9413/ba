using System;
using BANWlLib.mainUI.pojo;
using BANWlLib.Tool;
using Verse;

namespace BANWlLib.StudentGrowth;

//把等级状态换算成面板显示的 EXP，所有门槛均来自项目的等级定义。
internal static class StudentExperience
{
    internal static HediffDef Levels => HediffDef.Named("BANW_LevelTrait");
    internal static decimal Limit => (decimal)Levels.maxSeverity;

    //沿用游戏判定当前等级的阶段查找。
    internal static int Level(decimal severity) => Levels.StageAtSeverity((float)severity) + 1;

    //报告书的一个状态单位对应界面的一千点 EXP。
    internal static int Points(decimal severity) => (int)Math.Round(severity * 1000m, MidpointRounding.AwayFromZero);

    //读取实际经验，待命学生沿用召回记录。
    internal static decimal Read(StudentData student)
    {
        if (student?.StudentPawn is Pawn pawn) return (decimal)Math.Max(0f, pawnUtils.getStudentLvSeverity(pawn));
        var save = student == null ? null : StudentRosterUtility.GetStudentSave(StudentRosterUtility.GetTracker(), student.DefName);
        return (decimal)Math.Max(0f, save?.StudentLv ?? 0f);
    }

    //首级从零起算，满级使用已满经验条。
    internal static float Bar(decimal value, out string label)
    {
        int level = Level(value);
        if (level == Levels.stages.Count) { label = "MAX"; return 1f; }
        decimal start = level == 1 ? 0m : (decimal)Levels.stages[level - 1].minSeverity;
        decimal span = (decimal)Levels.stages[level].minSeverity - start;
        decimal earned = Math.Clamp(value - start, 0m, span);
        label = $"{Points(earned)}/{Points(span)}";
        return (float)(earned / span);
    }
}
