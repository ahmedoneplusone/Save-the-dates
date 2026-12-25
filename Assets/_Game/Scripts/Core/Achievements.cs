using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>One achievement: what to do, how far the player is (read from the profile) and the coins it pays once.</summary>
    public sealed class Achievement
    {
        public string id;
        public string title;       // a short Saudi-flavoured name
        public string help;        // what to do
        public int target;
        public int coins;
        public Func<Profile, int> count;
    }

    /// <summary>
    /// الإنجازات: long-term goals that pay coins once (no purchases, no gambling). Progress is always worked out from the
    /// profile's counters, so achievements added in an update light up for what the player already did.
    /// </summary>
    public static class Achievements
    {
        public static readonly Achievement[] All =
        {
            new Achievement { id = "first_win", title = "البداية", help = "خلّص المستوى الأول", target = 1, coins = 30,
                              count = p => p.stars[1] > 0 ? 1 : 0 },
            new Achievement { id = "dates_1000", title = "لقّاط التمر", help = "الحق ١٬٠٠٠ تمرة", target = 1000, coins = 150,
                              count = p => p.dates },
            new Achievement { id = "stars_100", title = "مية نجمة", help = "اجمع ١٠٠ نجمة", target = 100, coins = 200,
                              count = Progress.TotalStars },
            new Achievement { id = "clean_25", title = "على الطبيعة", help = "فز في ٢٥ مستوى بدون أدوات", target = 25, coins = 250,
                              count = p => p.cleanWins },
            new Achievement { id = "legend_combo", title = "كومبو أسطوري", help = "وصّل كومبو أسطوري", target = 1, coins = 100,
                              count = p => p.legendCombos },
            new Achievement { id = "golden_goat", title = "العنز الذهبية", help = "خلّ العنز الذهبية تنقذك", target = 1, coins = 100,
                              count = p => p.goldenGoats },
            new Achievement { id = "looks_5", title = "كشخة", help = "اشترِ ٥ قطع من محل الشكل", target = 5, coins = 150,
                              count = p => p.owned.Count },
            new Achievement { id = "daily_7", title = "كل يوم تحدي", help = "فز في ٧ تحديات يومية", target = 7, coins = 250,
                              count = p => p.dailyWins },
            new Achievement { id = "chests_5", title = "سلال الخير", help = "افتح ٥ سلال نجوم", target = 5, coins = 200,
                              count = p => p.chests },
            new Achievement { id = "weekly_3", title = "بطل الأسبوع", help = "فز في تحدي الأسبوع ٣ أسابيع", target = 3, coins = 300,
                              count = p => p.weeklyWins },
            new Achievement { id = "world_3stars", title = "نجوم منطقة كاملة", help = "ثلاث نجوم في كل مستويات منطقة وحدة", target = 25, coins = 500,
                              count = BestWorldThreeStars },
            new Achievement { id = "bosses", title = "يوم الصرام", help = "اهزم أيام الصرام الخمسة", target = 5, coins = 500,
                              count = BossesBeaten },
            new Achievement { id = "stars_300", title = "سماء نجوم", help = "اجمع ٣٠٠ نجمة", target = 300, coins = 500,
                              count = Progress.TotalStars },
            new Achievement { id = "dates_5000", title = "سلة ما تفضى", help = "الحق ٥٬٠٠٠ تمرة", target = 5000, coins = 400,
                              count = p => p.dates },
        };

        public static Achievement Find(string id) => Array.Find(All, a => a.id == id);

        /// <summary>Progress toward the target, capped at the target.</summary>
        public static int Count(Profile p, Achievement a) => Math.Max(0, Math.Min(a.target, a.count(p)));

        public static bool Done(Profile p, Achievement a) => p.achieved.Contains(a.id);

        /// <summary>Pays every achievement that has just been reached (once each) and returns them, for the toasts.</summary>
        public static List<Achievement> Check(Profile p)
        {
            var got = new List<Achievement>();
            foreach (var a in All)
            {
                if (Done(p, a) || a.count(p) < a.target) continue;
                p.achieved.Add(a.id);
                p.coins += a.coins;
                got.Add(a);
            }
            return got;
        }

        public static int DoneCount(Profile p)
        {
            int n = 0;
            foreach (var a in All) if (Done(p, a)) n++;
            return n;
        }

        /// <summary>The most three-star levels in any one world (25 = a whole world).</summary>
        public static int BestWorldThreeStars(Profile p)
        {
            int best = 0;
            for (int w = 1; w <= Generator.Worlds; w++)
            {
                int n = 0;
                for (int id = Chapters.First(w); id <= Chapters.Last(w); id++) if (p.stars[id] >= 3) n++;
                // a whole chapter counts as 25 whatever its length (the first is 16), a part of one never does
                best = Math.Max(best, n >= Chapters.Size(w) ? Generator.LevelsPerWorld : Math.Min(n, Generator.LevelsPerWorld - 1));
            }
            return best;
        }

        public static int BossesBeaten(Profile p)
        {
            int n = 0;
            for (int w = 1; w <= Chapters.Count; w++) if (p.stars[Chapters.Last(w)] > 0) n++;
            return n;
        }
    }
}
