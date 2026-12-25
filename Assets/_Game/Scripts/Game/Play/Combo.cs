using System.Collections.Generic;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// Counts what one kick does while the balls are still flying: every hit, every different block touched and every
    /// block broken. Crossing a tier fires once per kick, so the kid can react live as a big combo builds up.
    /// </summary>
    public sealed class Combo
    {
        public int Hits { get; private set; }
        public int Breaks { get; private set; }
        public int Distinct => _blocks.Count;
        public int Tier { get; private set; }
        readonly HashSet<int> _blocks = new HashSet<int>();

        // tier thresholds: (different blocks, breaks, hits) — any one is enough
        static readonly (int distinct, int breaks, int hits)[] Tiers = { (6, 3, 15), (10, 5, 30), (15, 8, 55) };

        public void Reset()
        {
            Hits = Breaks = 0;
            Tier = 0;
            _blocks.Clear();
        }

        public void Hit(int blockId)
        {
            Hits++;
            if (blockId >= 0) _blocks.Add(blockId);
        }

        public void Break() => Breaks++;

        /// <summary>Returns the new tier if one was just crossed, else 0.</summary>
        public int Check()
        {
            int reached = 0;
            for (int t = 0; t < Tiers.Length; t++)
            {
                var (d, b, h) = Tiers[t];
                if (Distinct >= d || Breaks >= b || Hits >= h) reached = t + 1;
            }
            if (reached <= Tier) return 0;
            Tier = reached;
            return reached;
        }
    }

    /// <summary>
    /// The kid's lines in Najdi (Riyadh) Saudi Arabic, the words boys his age actually shout, with the clip that says
    /// each one. How each is pronounced, and why the 1.1 lines changed: Tools/VoiceLines.md.
    /// </summary>
    public static class KidLines
    {
        public struct Line
        {
            public string text, clip, royaText;    // royaText: what she says instead (null = the same words), with her own clip
            public Line(string t, string c, string rt = null) { text = t; clip = c; royaText = rt; }
        }

        public static readonly Line[][] ByTier =
        {
            new[] { new Line("يا سلام!", "voice_t1_1"), new Line("حلو!", "voice_t1_3"), new Line("روعة!", "voice_t1_5") },
            new[] { new Line("واااو!", "voice_t2_1"), new Line("قوية!", "voice_t2_2"), new Line("شفت وش سويت؟!", "voice_t2_3"), new Line("يا رجّال!", "voice_t2_4"),
                    new Line("هههه!", "voice_t2_5"), new Line("ووووو!", "voice_nv_wooo") },
            new[] { new Line("مستحيل!", "voice_t3_1"), new Line("أسطورة!", "voice_t3_2"), new Line("خطيير!", "voice_t3_3"), new Line("وش هذا؟!", "voice_t3_4"),
                    new Line("يا الله!", "voice_t3_5"), new Line("وش سوّيت؟!", "voice_t3_6"), new Line("أنا بطل الحارة!", "voice_t3_7"),
                    new Line("حمودي بطل الحارة!", "voice_name_2", "أنا رؤيا بطلة الحارة!") },      // his name, حمودي (after build 6)
        };

        public static readonly Line[] Win = { new Line("فزت!", "voice_win_1"), new Line("هيييه!", "voice_win_2"), new Line("ياسسس!", "voice_win_3"),
                                              new Line("أنا حمودي بطل الحارة!", "voice_name_1", "أنا رؤيا بطلة الحارة!") };   // 1.5: stitched from his approved «أنا حمودي!» and «حمودي بطل الحارة!»
        public static readonly Line[] Lose = { new Line("لااا!", "voice_lose_1"), new Line("العنز!", "voice_lose_2"), new Line("ياخي!", "voice_lose_3"),
                                               new Line("التمر!", "voice_lose_4"), new Line("أوووه!", "voice_nv_ohhh") };
        public static readonly Line[] Kick = { new Line("هب!", "voice_kick_1"), new Line("يلا!", "voice_kick_2"), new Line("خذ!", "voice_kick_3") };
        public static readonly Line Golden = new Line("يا سلام! عنز ذهبية!", "voice_golden");

        static readonly System.Random Rng = new System.Random();
        static int _last = -1;

        /// <summary>
        /// رؤيا is playing (update 1.7): she says the same words, but none of his lines with his name or «بطل» (a boy's
        /// word), and the clips are played higher (Sound.VoicePitch) until she has a voice of her own.
        /// </summary>
        public static bool Roya { get => Alhaq.Core.HeroPlaying.Roya; set => Alhaq.Core.HeroPlaying.Roya = value; }

        // what she will not say: his name and boy-only words, UNLESS the line has her own words (royaText) and clip
        static bool SkipForRoya(Line l) => l.royaText == null && (l.text.Contains("حمودي") || l.text.Contains("بطل الحارة") || l.text.Contains("يا رجّال"));

        /// <summary>The words shown and that match the clip: hers when she has her own, otherwise the line's own.</summary>
        public static string TextOf(Line l) => Roya && l.royaText != null ? l.royaText : l.text;

        /// <summary>A random line, never the same one twice in a row.</summary>
        public static Line Pick(Line[] set)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                int i = Rng.Next(set.Length);
                if (set.Length > 1 && i == _last) i = (i + 1) % set.Length;
                if (Roya && SkipForRoya(set[i])) continue;
                _last = i;
                return set[i];
            }
            foreach (var l in set) if (!SkipForRoya(l)) return l;
            return set[0];
        }
    }
}
