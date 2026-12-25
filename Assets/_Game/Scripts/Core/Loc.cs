using System;
using System.Collections.Generic;
using System.Text;

namespace Alhaq.Core
{
    /// <summary>
    /// The game's two languages. It is written in Arabic, and Arabic is the default; English is a choice in the
    /// settings (Profile.english). The Arabic stays in the code where it always was: T() gives a phrase back as it is
    /// in Arabic, and looks it up in the English table (LocTable.cs) when English is on, turning any Arabic digits left
    /// in it into Western ones. Labels, buttons, card titles and toasts all pass through T(), so most screens need no
    /// other change; sentences joined from pieces and numbers translate piece by piece.
    /// </summary>
    public static partial class Loc
    {
        /// <summary>English is on (off: Arabic).</summary>
        public static bool En;

        /// <summary>Called once for each Arabic phrase that has no English yet (the Editor logs it).</summary>
        public static Action<string> Missing;

        static readonly HashSet<string> Reported = new HashSet<string>();

        /// <summary>The phrase in the game's current language.</summary>
        public static string T(string ar)
        {
            if (!En || string.IsNullOrEmpty(ar)) return ar;
            if (English.TryGetValue(ar, out string en)) return en;
            bool letters = false, digits = false;
            foreach (char c in ar)
            {
                if ((c >= '\u0660' && c <= '\u0669') || c == '\u066C') digits = true;
                else if (c >= '\u0621' && c <= '\u064A') letters = true;
            }
            if (letters && Missing != null && Reported.Add(ar)) Missing(ar);
            return digits ? Western(ar) : ar;
        }

        /// <summary>One of two wordings, where English needs its own (a shorter label, say).</summary>
        public static string Pick(string ar, string en) => En ? en : ar;

        /// <summary>Arabic digits (and the Arabic thousands separator) as Western ones.</summary>
        public static string Western(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append(c >= '\u0660' && c <= '\u0669' ? (char)('0' + (c - '\u0660')) : c == '\u066C' ? ',' : c);
            return sb.ToString();
        }
    }
}
