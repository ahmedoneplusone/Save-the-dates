using System.Text;
using Alhaq.Core;

namespace Alhaq.Game.UI
{
    /// <summary>Text helpers: Eastern Arabic digits (٠–٩) with the Arabic thousands separator, as in the concepts.</summary>
    public static class Ar
    {
        const char Zero = '٠';
        const char Thousands = '٬';

        /// <summary>1234 → ١٬٢٣٤</summary>
        public static string Num(int n)
        {
            bool neg = n < 0;
            string s = (neg ? -(long)n : n).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb = new StringBuilder(s.Length + s.Length / 3 + 1);
            if (neg) sb.Append('-');
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(Thousands);
                sb.Append((char)(Zero + (s[i] - '0')));
            }
            return sb.ToString();
        }

        /// <summary>Digits only, no separator (level numbers, counts on blocks).</summary>
        public static string Digits(int n)
        {
            string s = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c >= '0' && c <= '9' ? (char)(Zero + (c - '0')) : c);
            return sb.ToString();
        }

        /// <summary>Replace any Western digits inside a string.</summary>
        public static string Localize(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c >= '0' && c <= '9' ? (char)(Zero + (c - '0')) : c);
            return sb.ToString();
        }

        public static string Level(int id) => "المستوى " + Digits(id);

        static readonly string[] Ordinal = { "الأولى", "الثانية", "الثالثة", "الرابعة", "الخامسة" };

        /// <summary>«المنطقة الثانية: القصيم» — an ordinal word, so no separator dot sits beside a digit and reads as ٠.</summary>
        public static string World(int world) => "المنطقة " + Ordinal[world - 1] + ": " + Generator.WorldNames[world - 1];

        /// <summary>«من ٢٦ إلى ٥٠»: a region's levels, worded so the numbers read right to left.</summary>
        public static string RegionLevels(int world) => "من " + Digits(Regions.FirstLevel(world)) + " إلى " + Digits(Regions.LastLevel(world));

        /// <summary>The goal line on the level card and the HUD.</summary>
        public static string Goal(LevelData L)
        {
            switch (L.goal)
            {
                case GoalType.BreakCount: return "اكسر " + Digits(L.goalCount) + " " + (L.goalCount <= 10 ? "تمرات" : "تمرة");
                case GoalType.CollectGold: return "اجمع " + Digits(L.goalCount) + " " + (L.goalCount <= 10 ? "تمرات ذهبية" : "تمرة ذهبية");
                case GoalType.SurviveTurns: return "خلّ العنز جوعانة " + Digits(L.goalCount) + " " + (L.goalCount <= 10 ? "أدوار" : "دور");
                default: return "نظّف السعف من التمر كله";
            }
        }

        public static string GoalShort(LevelData L, int done, int needed)
        {
            string p = Digits(done) + "/" + Digits(needed);
            switch (L.goal)
            {
                case GoalType.BreakCount: return "تمر " + p;
                case GoalType.CollectGold: return "ذهبي " + p;
                case GoalType.SurviveTurns: return "أدوار " + p;
                default: return "باقي " + Digits(System.Math.Max(0, needed - done));
            }
        }

        /// <summary>What is left of the goal, counting down, in proper Arabic: «باقي ٢١ تمرة», «باقي تمرتين», «باقي دور».</summary>
        public static string GoalLeft(LevelData L, int done, int needed)
        {
            int n = System.Math.Max(0, needed - done);
            if (n == 0) return "كفو!";
            switch (L.goal)
            {
                case GoalType.CollectGold: return "باقي " + Count(n, "ذهبية", "ذهبيتين", "ذهبيات", "ذهبية");
                case GoalType.SurviveTurns: return "باقي " + Turns(n);
                default: return "باقي " + Count(n, "تمرة", "تمرتين", "تمرات", "تمرة");
            }
        }

        public static string Turns(int n) => Count(n, "دور", "دورين", "أدوار", "دور");

        /// <summary>A counted noun: one, two (its own form), 3 to 10 (plural), 11 and up.</summary>
        static string Count(int n, string one, string two, string few, string many) =>
            n == 1 ? one : n == 2 ? two : Digits(n) + " " + (n <= 10 ? few : many);

        public static string Times(int n) => Digits(n) + "×";
    }
}
