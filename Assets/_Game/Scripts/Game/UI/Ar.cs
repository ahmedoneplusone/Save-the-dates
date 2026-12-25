using System.Text;
using Alhaq.Core;

namespace Alhaq.Game.UI
{
    /// <summary>Text helpers: Eastern Arabic digits (٠–٩) with the Arabic thousands separator, as in the concepts; in English
    /// (Loc.En) the same calls give Western digits and English words.</summary>
    public static class Ar
    {
        const char Zero = '٠';
        const char Thousands = '٬';

        /// <summary>1234 → ١٬٢٣٤</summary>
        public static string Num(int n)
        {
            if (Loc.En) return n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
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
            if (Loc.En) return s;
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c >= '0' && c <= '9' ? (char)(Zero + (c - '0')) : c);
            return sb.ToString();
        }

        /// <summary>Replace any Western digits inside a string.</summary>
        public static string Localize(string s)
        {
            if (Loc.En) return s;
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c >= '0' && c <= '9' ? (char)(Zero + (c - '0')) : c);
            return sb.ToString();
        }

        public static string Level(int id) => Loc.T("المستوى ") + Digits(id);

        static readonly string[] Ordinal = { "الأولى", "الثانية", "الثالثة", "الرابعة", "الخامسة" };

        /// <summary>«المنطقة الثانية: القصيم» — an ordinal word, so no separator dot sits beside a digit and reads as ٠.</summary>
        public static string World(int world) => Loc.T("المنطقة ") + Loc.T(Ordinal[world - 1]) + ": " + Loc.T(Generator.WorldNames[world - 1]);

        /// <summary>«من ٢٦ إلى ٥٠»: a region's levels, worded so the numbers read right to left.</summary>
        public static string RegionLevels(int world) => Loc.T("من ") + Digits(Regions.FirstLevel(world)) + Loc.T(" إلى ") + Digits(Regions.LastLevel(world));

        /// <summary>The goal line on the level card and the HUD.</summary>
        public static string Goal(LevelData L)
        {
            switch (L.goal)
            {
                case GoalType.BreakCount: return Loc.T("اكسر ") + Digits(L.goalCount) + " " + Loc.T(L.goalCount <= 10 ? "تمرات" : "تمرة");
                case GoalType.CollectGold: return Loc.T("اجمع ") + Digits(L.goalCount) + " " + Loc.T(L.goalCount <= 10 ? "تمرات ذهبية" : "تمرة ذهبية");
                case GoalType.SurviveTurns: return Loc.T("خلّ العنز جوعانة ") + Digits(L.goalCount) + " " + Loc.T(L.goalCount <= 10 ? "أدوار" : "دور");
                default: return Loc.T("نظّف السعف من التمر كله");
            }
        }

        public static string GoalShort(LevelData L, int done, int needed)
        {
            string p = Digits(done) + "/" + Digits(needed);
            switch (L.goal)
            {
                case GoalType.BreakCount: return Loc.T("تمر ") + p;
                case GoalType.CollectGold: return Loc.T("ذهبي ") + p;
                case GoalType.SurviveTurns: return Loc.T("أدوار ") + p;
                default: return Loc.T("باقي ") + Digits(System.Math.Max(0, needed - done));
            }
        }

        public static string Times(int n) => Digits(n) + "×";
    }
}
