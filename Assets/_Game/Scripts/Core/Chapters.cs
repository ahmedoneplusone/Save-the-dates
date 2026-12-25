using System;

namespace Alhaq.Core
{
    /// <summary>
    /// How the game's levels fall into chapters (one region each). The first chapter is short: 15 levels and its boss
    /// (level 16), and it is the free part of the game; chapters 2 to 5 are 24 levels and a boss each. The level files
    /// were made 25 to a world (<see cref="Generator"/>), so a level of the game plays one of those files:
    /// <see cref="Source"/> says which. Files 16 to 24 are not played.
    /// </summary>
    public static class Chapters
    {
        public const int Count = 5;
        public const int FirstLength = 16;                           // chapter 1: 15 levels, then the boss
        public const int Length = 25;                                // chapters 2-5: 24 levels, then the boss
        public const int Levels = FirstLength + (Count - 1) * Length;    // 116

        /// <summary>The chapter (1 to 5) a level is in.</summary>
        public static int Of(int levelId) =>
            levelId <= FirstLength ? 1 : Math.Min(Count, (levelId - FirstLength - 1) / Length + 2);

        public static int First(int chapter) => chapter <= 1 ? 1 : FirstLength + 1 + (chapter - 2) * Length;
        public static int Last(int chapter) => chapter <= 1 ? FirstLength : FirstLength + (chapter - 1) * Length;
        public static int Size(int chapter) => chapter <= 1 ? FirstLength : Length;

        /// <summary>A level's place in its chapter, from 1.</summary>
        public static int Local(int levelId) => levelId - First(Of(levelId)) + 1;

        /// <summary>A chapter ends on its boss.</summary>
        public static bool IsBoss(int levelId) => levelId >= 1 && levelId <= Levels && levelId == Last(Of(levelId));

        /// <summary>The level file (1 to 125) a level plays: chapter 1 keeps files 1-15 and takes world 1's boss (file 25).</summary>
        public static int Source(int levelId) => levelId < FirstLength ? levelId : levelId == FirstLength ? 25 : levelId + 9;

        /// <summary>Where a level of the old layout (25 to a world) is now, or 0 for the nine that are no longer played.</summary>
        public static int FromOld(int oldId) => oldId < FirstLength ? oldId : oldId == 25 ? FirstLength : oldId > 25 ? oldId - 9 : 0;
    }
}
