using System;

namespace Alhaq.Core
{
    /// <summary>Shot praise (Port Plan "Core rules"): Piffle's Good Shot, Great Shot, Bounce Bonus and Hero Piffle.</summary>
    public enum Praise
    {
        None,
        Good,        // «ممتاز!»: 3 or more blocks in one shot
        Bounces,     // «ارتدادات!»: 40 or more block hits in one shot
        Legend,      // «أسطورة!»: 5 or more blocks in one shot
        Hero,        // «بطل الحارة!»: 8 or more blocks in one shot, or the board cleared
    }

    /// <summary>Score, stars, dates and coins: one place for every number the meta game pays out.</summary>
    public static class Scoring
    {
        /// <summary>Dates a broken block drops for the kid to catch (Port Plan "Catching dates"): stronger dates drop more.</summary>
        public static int DatesFor(Block b)
        {
            if (!b.Solid) return 0;
            switch (b.Tier)
            {
                case Tier.Honey: return 1;
                case Tier.Apricot: return 1;
                case Tier.Ruby: return 2;
                case Tier.Cocoa: return 2;
                case Tier.Ajwa: return 3;
                default: return 5;          // golden dates
            }
        }

        public static Praise PraiseFor(int breaks, int blockHits, bool clearedBoard)
        {
            if (clearedBoard || breaks >= 8) return Praise.Hero;
            if (breaks >= 5) return Praise.Legend;
            if (blockHits >= 40) return Praise.Bounces;
            if (breaks >= 3) return Praise.Good;
            return Praise.None;
        }

        public static string PraiseText(Praise p)
        {
            switch (p)
            {
                case Praise.Good: return Loc.T("ممتاز!");
                case Praise.Bounces: return Loc.T("ارتدادات!");
                case Praise.Legend: return Loc.T("أسطورة!");
                // «بطل» is a boy's word: رؤيا gets the feminine one (update 1.7)
                case Praise.Hero: return Loc.T(HeroPlaying.Roya ? "بطلة الحارة!" : "بطل الحارة!");
                default: return "";
            }
        }

        /// <summary>Bonus added when a level is won: a base, plus a little for every turn under par, plus the clear bonus.</summary>
        public static int WinBonus(GameRules r, int turnsUsed, bool clearedBoard)
            => r.WinBonus + r.TurnBonus * Math.Max(0, r.ParTurns - turnsUsed) + (clearedBoard ? r.ClearBonus : 0);

        /// <summary>1 star for winning, 2 and 3 by score (thresholds set by the automatic tester).</summary>
        public static int Stars(int score, int twoStar, int threeStar)
        {
            int s = 1;
            if (twoStar > 0 && score >= twoStar) s = 2;
            if (threeStar > 0 && score >= threeStar) s = 3;
            return s;
        }

        /// <summary>Coins for finishing a level: grows with the level number and never shrinks (Port Plan complaints table).</summary>
        public static int LevelReward(int levelId, int stars) => 20 + 2 * levelId + 10 * stars;

        /// <summary>One coin per caught date.</summary>
        public static int CoinsForDates(int dates) => dates;
    }
}
