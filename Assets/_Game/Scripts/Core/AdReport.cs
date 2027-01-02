using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Alhaq.Core
{
    /// <summary>
    /// A player's report about an ad that is not for all ages (Apple's review rule 2.5.18 asks every app with ads for a way
    /// to send one). Google gives each ad a code; AdMob's Ad review center finds the ad by it for 30 days. So the phone
    /// keeps the last few codes with their times, and they go into the mail by themselves. The mail itself is the player's
    /// own: Game/Meta/AdMail opens it, and nothing is sent before he presses Send there.
    /// </summary>
    public static class AdReport
    {
        /// <summary>How many ads the phone remembers: the bad one may not be the last one.</summary>
        public const int Keep = 3;

        const char Gap = '|';

        /// <summary>The list with one more ad on top. Each line is «2027-02-01 20:05|code»; the time is UTC.</summary>
        public static string Seen(string list, DateTime utc, string code)
        {
            var lines = Lines(list);
            string clean = (code ?? "").Replace("\n", "").Replace("\r", "").Replace(Gap.ToString(), "").Trim();
            lines.Insert(0, utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + Gap + clean);
            if (lines.Count > Keep) lines.RemoveRange(Keep, lines.Count - Keep);
            return string.Join("\n", lines);
        }

        /// <summary>The list without its newest ad: that one failed to open, so nobody saw it.</summary>
        public static string NotSeen(string list)
        {
            var lines = Lines(list);
            if (lines.Count > 0) lines.RemoveAt(0);
            return string.Join("\n", lines);
        }

        static List<string> Lines(string list)
        {
            var lines = new List<string>();
            foreach (var l in (list ?? "").Split('\n')) if (l.IndexOf(Gap) > 0) lines.Add(l);
            return lines;
        }

        /// <summary>
        /// The mail's text: a question to answer, then what finds the ad. The second part is in English in every game, so
        /// that reports from all of them read the same; each code has a line to itself, to be copied with one long press.
        /// </summary>
        public static string Body(string ask, string leave, string game, string phone, string list)
        {
            var b = new StringBuilder();
            b.Append(ask).Append("\n\n\n\n").Append("--------------------\n").Append(leave).Append("\n\n");
            b.Append("Game: ").Append(game).Append('\n');
            b.Append("Phone: ").Append(phone).Append('\n');
            var lines = Lines(list);
            if (lines.Count == 0) { b.Append("No ad has been shown on this phone yet.\n"); return b.ToString(); }
            b.Append("Last ads, newest first:\n");
            foreach (var l in lines)
            {
                int at = l.IndexOf(Gap);
                string code = l.Substring(at + 1);
                b.Append('\n').Append(l, 0, at).Append(" UTC, ad response ID:\n").Append(code.Length > 0 ? code : "(Google gave none)").Append('\n');
            }
            return b.ToString();
        }

        /// <summary>The address that opens the phone's mail app with the report written.</summary>
        public static string Link(string address, string subject, string body)
            => "mailto:" + address + "?subject=" + Uri.EscapeDataString(subject) + "&body=" + Uri.EscapeDataString(body.Replace("\n", "\r\n"));

        /// <summary>The same report as plain text, for a phone with no mail app: to be pasted into any other one.</summary>
        public static string Text(string address, string subject, string body) => address + "\n" + subject + "\n\n" + body;
    }
}
