using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// «دوري الحواري» (update 1.7): the alleys' league. Every level won during the week scores points for your alley,
    /// up to a daily cap so it isn't a grind, and five neighbouring alleys play too. Their week is drawn from the week's
    /// own key, so the table is the same for everyone and does not need a server. The table pays out when the week turns.
    /// </summary>
    public static class League
    {
        public const int Rivals = 5;
        public const int DayCap = 15;                 // the most points one day can add
        public const int WinPoints = 3;               // a win
        public const int TwoStarBonus = 1;
        public const int ThreeStarBonus = 2;
        public static int OpenAfter => Chapters.Last(1);     // after the first region's boss, with the weekly challenge

        /// <summary>The neighbouring alleys, in a fixed order; «حارتنا» is the player's own.</summary>
        public static readonly string[] RivalNames = { "حارة الروضة", "حارة الشفا", "حارة النخيل", "حارة السوق", "حارة الملز" };
        public const string OurName = "حارتنا";

        public struct Row
        {
            public string name;
            public int points;
            public bool ours;
        }

        public static bool Open(Profile p) => Progress.HighestBeaten(p) >= OpenAfter;

        /// <summary>A new week clears the points and lets last week's prize be taken.</summary>
        public static void Roll(Profile p, DateTime local)
        {
            string key = Progress.WeekKey(local);
            if (p.leagueWeek == key) return;
            p.leaguePrizeWeek = p.leagueWeek;             // last week's table is the one that pays
            p.leaguePrizePoints = p.leaguePoints;
            p.leagueWeek = key;
            p.leaguePoints = 0;
            p.leagueDay = "";
            p.leagueToday = 0;
        }

        /// <summary>The points a finished level is worth; a practice run or a loss is worth nothing.</summary>
        public static int PointsFor(MissionPlay play)
        {
            if (!play.won || play.practice) return 0;
            return WinPoints + (play.stars >= 3 ? ThreeStarBonus : play.stars >= 2 ? TwoStarBonus : 0);
        }

        /// <summary>Scores a win for our alley, keeping to the daily cap. Returns the points actually added.</summary>
        public static int Score(Profile p, DateTime local, int points)
        {
            if (!Open(p) || points <= 0) return 0;
            Roll(p, local);
            string day = Progress.DayKey(local);
            if (p.leagueDay != day) { p.leagueDay = day; p.leagueToday = 0; }
            int room = Math.Max(0, DayCap - p.leagueToday);
            int add = Math.Min(room, points);
            p.leagueToday += add;
            p.leaguePoints += add;
            return add;
        }

        /// <summary>
        /// A rival alley's points for a week: fixed by the week's key and the alley, so everyone sees the same table and
        /// it grows day by day through the week, like ours.
        /// </summary>
        public static int RivalPoints(string weekKey, int rival, int dayOfWeek)
        {
            if (string.IsNullOrEmpty(weekKey)) return 0;
            var rng = new SeededRandom(Hash(weekKey) * 31 + rival * 7919);
            int total = 0;
            for (int d = 0; d <= Math.Min(6, dayOfWeek); d++) total += 4 + rng.Next(DayCap - 3);
            return total;
        }

        static int Hash(string s)
        {
            int h = 17;
            foreach (char c in s) h = unchecked(h * 31 + c);
            return h & 0x3FFFFFF;
        }

        /// <summary>The table as it stands, best first; ours is marked.</summary>
        public static List<Row> Table(Profile p, DateTime local)
        {
            int day = (int)local.DayOfWeek;
            var rows = new List<Row> { new Row { name = OurName, points = p.leaguePoints, ours = true } };
            for (int i = 0; i < Rivals; i++)
                rows.Add(new Row { name = RivalNames[i], points = RivalPoints(p.leagueWeek, i, day) });
            rows.Sort((a, b) => b.points != a.points ? b.points.CompareTo(a.points) : string.CompareOrdinal(a.name, b.name));
            return rows;
        }

        /// <summary>Our place in the table, 1 to 6.</summary>
        public static int OurPlace(Profile p, DateTime local)
        {
            var t = Table(p, local);
            for (int i = 0; i < t.Count; i++) if (t[i].ours) return i + 1;
            return t.Count;
        }

        /// <summary>Last week's place, worked out from the points kept when the week turned.</summary>
        public static int PrizePlace(Profile p)
        {
            if (string.IsNullOrEmpty(p.leaguePrizeWeek)) return 0;
            int better = 0;
            for (int i = 0; i < Rivals; i++) if (RivalPoints(p.leaguePrizeWeek, i, 6) > p.leaguePrizePoints) better++;
            return better + 1;
        }

        public static int PrizeCoins(int place) => place == 1 ? 600 : place <= 3 ? 300 : 100;

        public static bool PrizeReady(Profile p) =>
            !string.IsNullOrEmpty(p.leaguePrizeWeek) && p.leaguePrizeTaken != p.leaguePrizeWeek && p.leaguePrizePoints > 0;

        /// <summary>Takes last week's prize once.</summary>
        public static bool TakePrize(Profile p, out int place, out int coins)
        {
            place = PrizePlace(p);
            coins = PrizeCoins(place);
            if (!PrizeReady(p)) return false;
            p.leaguePrizeTaken = p.leaguePrizeWeek;
            p.coins += coins;
            return true;
        }
    }
}
