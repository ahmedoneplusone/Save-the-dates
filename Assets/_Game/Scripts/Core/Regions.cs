using System;

namespace Alhaq.Core
{
    /// <summary>
    /// The map's regions: one real place in Saudi Arabia per chapter (see Chapters), so a region always ends on its boss.
    /// الأحساء → القصيم → العلا → نجد → back to الأحساء (the oasis). Gameplay (which pieces a world brings, how hard it
    /// is) stays tied to the world number; the region only decides the name and which of the five art sets it is drawn
    /// with: the palm farm and the oasis are Al-Ahsa, the date market is Buraidah, the old حارة is Najd.
    /// </summary>
    public static class Regions
    {
        // the five art sets, numbered as they were drawn (1.1 world order)
        public const int Hara = 1, Farm = 2, Market = 3, Oasis = 4, Ula = 5;

        static readonly int[] LookByWorld = { Farm, Market, Ula, Hara, Oasis };

        public static readonly string[] Names = { "الأحساء", "القصيم", "العلا", "نجد", "واحة الأحساء" };

        /// <summary>The art set a world is drawn with.</summary>
        public static int Look(int world) => LookByWorld[Math.Max(1, Math.Min(5, world)) - 1];

        /// <summary>Palm-green looks (the farm and the oasis) get summer instead of winter, and denser palms.</summary>
        public static bool IsGreen(int world) { int l = Look(world); return l == Farm || l == Oasis; }

        /// <summary>The first level of regions 2-5: crossing into a new region.</summary>
        public static bool IsRegionStart(int levelId) => levelId > 1 && levelId <= Chapters.Levels && levelId == Chapters.First(Chapters.Of(levelId));

        /// <summary>
        /// A level's time of day as a slot: 0 day, 1 عصر, 2 night, 3 winter or summer (summer in the green regions).
        /// It changes every 3 levels so night comes early (level 7) and each region shows every time twice; the boss is day.
        /// </summary>
        public static int TimeSlot(int levelId)
        {
            int local = Chapters.Local(levelId);
            if (Chapters.IsBoss(levelId)) return 0;
            return (local - 1) / 3 % 4;
        }

        public static int FirstLevel(int world) => Chapters.First(world);
        public static int LastLevel(int world) => Chapters.Last(world);
    }
}
