using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>The kinds of daily mission.</summary>
    public enum MissionKind { Break, Gold, Win, ThreeStars, Plus, Clean, Combo, Daily, Special }

    /// <summary>One of today's missions: what to do, how many times, and the dates it pays.</summary>
    public sealed class Mission
    {
        public MissionKind kind;
        public int target, coins, progress;
        public bool claimed;
        public bool Done => progress >= target;

        /// <summary>The line on the card, in Arabic with {0} for the count (Loc gives the English).</summary>
        public string Text => Missions.Text(kind, target);
    }

    /// <summary>What a finished level adds to the missions.</summary>
    public struct MissionPlay
    {
        public bool won, practice, daily, special;   // special: won with a special shot (twin, ember, rocket)
        public int stars, broken, gold, pickups, itemsUsed;
    }

    /// <summary>
    /// Three small missions a day (the brainstorm for 1.7, "daily missions"; the developer's go-ahead, 15 November 2026):
    /// a reason to come back every day that is not a store. They open once the first levels (and their tips) are behind
    /// the player, are the same all day, and are drawn from what he has already met: no mission about a special shot
    /// before he has one, none about تحدي اليوم before it opens. Each pays dates when it is taken; taking all three pays a
    /// bonus. Progress counts in every level played, practice included, except wins, which a practice replay is not.
    /// </summary>
    public static class Missions
    {
        public const int Count = 3;
        public const int OpenAfter = Tips.HowToLastLevel;   // open once this level is beaten
        public const int BonusCoins = 100;
        public const int BonusBit = 1 << Count;             // Profile.missionClaimed: one bit per mission, then the bonus

        public static bool Open(Profile p) => Progress.HighestBeaten(p) >= OpenAfter;

        public static string Text(MissionKind k, int n)
        {
            switch (k)
            {
                case MissionKind.Break: return "طيّح {0} تمرة";
                // Arabic counts: one, two (the dual: مرحلتين, not "٢ مراحل"), then the plural
                case MissionKind.Gold: return n == 1 ? "طيّح تمرة ذهبية" : n == 2 ? "طيّح تمرتين ذهبيتين" : "طيّح {0} تمرات ذهبية";
                case MissionKind.Win: return n == 1 ? "اربح مرحلة" : n == 2 ? "اربح مرحلتين" : "اربح {0} مراحل";
                case MissionKind.ThreeStars: return n == 1 ? "جيب ٣ نجوم بمرحلة" : n == 2 ? "جيب ٣ نجوم بمرحلتين" : "جيب ٣ نجوم بـ {0} مراحل";
                case MissionKind.Plus: return "اضرب {0} شوتات زيادة";
                case MissionKind.Clean: return n == 1 ? "اربح مرحلة بدون أدوات" : n == 2 ? "اربح مرحلتين بدون أدوات" : "اربح {0} مراحل بدون أدوات";
                case MissionKind.Combo: return n == 1 ? "سوّ كومبو كبير" : "سوّ {0} كومبو كبار";
                case MissionKind.Daily: return "اربح تحدي اليوم";
                case MissionKind.Special: return "اربح مرحلة بشوتة خاصة";
            }
            return "";
        }

        /// <summary>The kinds this player can do now, with an easy and a hard count and the dates each pays.</summary>
        static List<(MissionKind kind, int easy, int hard, int coins)> Pool(Profile p)
        {
            int beaten = Progress.HighestBeaten(p);
            var l = new List<(MissionKind, int, int, int)>
            {
                (MissionKind.Break, 60, 120, 40),
                (MissionKind.Win, 2, 4, 50),
                (MissionKind.ThreeStars, 1, 2, 60),
                (MissionKind.Gold, 3, 6, 50),
            };
            if (beaten >= 4) l.Add((MissionKind.Plus, 4, 8, 40));                 // the +1 shows up on level 4
            if (beaten >= 6) l.Add((MissionKind.Combo, 1, 2, 60));
            if (p.introduced != 0) l.Add((MissionKind.Clean, 1, 2, 50));          // only means something once he has items
            if (Progress.DailyOpen(p)) l.Add((MissionKind.Daily, 1, 1, 70));
            if (Progress.OpenSpecials(p).Count > 0) l.Add((MissionKind.Special, 1, 1, 60));
            return l;
        }

        /// <summary>A new day's missions, once a day (dayKey: Progress.DayKey). Nothing changes later the same day.</summary>
        public static void Roll(Profile p, string dayKey)
        {
            if (p.missionDay == dayKey && p.missions.Count == Count) return;
            p.missionDay = dayKey;
            p.missions.Clear();
            Array.Clear(p.missionProgress, 0, p.missionProgress.Length);
            p.missionClaimed = 0;
            var pool = Pool(p);
            var rng = new SeededRandom(Hash(dayKey) ^ Progress.HighestBeaten(p) * 7919);
            // the first is always one of the plain ones (break, win, three stars, gold), so a day is never all hard
            int first = rng.Next(4);
            Pick(p, pool[first], rng);
            pool.RemoveAt(first);
            while (p.missions.Count < Count && pool.Count > 0)
            {
                int i = rng.Next(pool.Count);
                Pick(p, pool[i], rng);
                pool.RemoveAt(i);
            }
        }

        static void Pick(Profile p, (MissionKind kind, int easy, int hard, int coins) m, SeededRandom rng)
        {
            bool hard = rng.Chance(0.35);
            int n = hard ? m.hard : m.easy;
            int coins = hard && m.hard > m.easy ? m.coins * 2 : m.coins;
            p.missions.Add(m.kind + ":" + n + ":" + coins);
        }

        static int Hash(string s)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char c in s) h = (h ^ c) * 16777619;
                return h;
            }
        }

        /// <summary>Today's missions with their progress (empty before Roll, or when they are closed).</summary>
        public static List<Mission> Today(Profile p)
        {
            var l = new List<Mission>();
            for (int i = 0; i < p.missions.Count && i < Count; i++)
            {
                var parts = p.missions[i].Split(':');
                if (parts.Length != 3 || !Enum.TryParse(parts[0], out MissionKind k)) continue;
                int.TryParse(parts[1], out int target);
                int.TryParse(parts[2], out int coins);
                l.Add(new Mission
                {
                    kind = k, target = Math.Max(1, target), coins = coins,
                    progress = Math.Min(Math.Max(1, target), p.missionProgress[i]),
                    claimed = (p.missionClaimed & (1 << i)) != 0,
                });
            }
            return l;
        }

        /// <summary>Missions done but not yet taken, plus the bonus once all three are taken: the badge on the map.</summary>
        public static int Waiting(Profile p)
        {
            int n = 0;
            var today = Today(p);
            foreach (var m in today) if (m.Done && !m.claimed) n++;
            if (BonusReady(p)) n++;
            return n;
        }

        public static bool AllClaimed(Profile p) => p.missions.Count == Count && (p.missionClaimed & (BonusBit - 1)) == BonusBit - 1;
        public static bool BonusReady(Profile p) => AllClaimed(p) && (p.missionClaimed & BonusBit) == 0;

        /// <summary>Add to one kind. Gives back the missions (by slot) this finished just now.</summary>
        public static List<int> Add(Profile p, MissionKind kind, int n)
        {
            var done = new List<int>();
            if (n <= 0) return done;
            var today = Today(p);
            for (int i = 0; i < today.Count; i++)
            {
                var m = today[i];
                if (m.kind != kind || m.Done) continue;
                p.missionProgress[i] = Math.Min(m.target, p.missionProgress[i] + n);
                if (p.missionProgress[i] >= m.target) done.Add(i);
            }
            return done;
        }

        /// <summary>A level ended: everything it counts for. Gives back the missions it finished.</summary>
        public static List<int> Record(Profile p, MissionPlay play)
        {
            var done = new List<int>();
            if (p.missions.Count == 0) return done;
            done.AddRange(Add(p, MissionKind.Break, play.broken));
            done.AddRange(Add(p, MissionKind.Gold, play.gold));
            done.AddRange(Add(p, MissionKind.Plus, play.pickups));
            if (play.won && !play.practice)
            {
                done.AddRange(Add(p, MissionKind.Win, 1));
                if (play.stars >= 3) done.AddRange(Add(p, MissionKind.ThreeStars, 1));
                if (play.itemsUsed == 0) done.AddRange(Add(p, MissionKind.Clean, 1));
                if (play.daily) done.AddRange(Add(p, MissionKind.Daily, 1));
                if (play.special) done.AddRange(Add(p, MissionKind.Special, 1));
            }
            return done;
        }

        /// <summary>Take a finished mission's dates. False if it is not done or already taken.</summary>
        public static bool Claim(Profile p, int slot, out Reward reward)
        {
            reward = Reward.Coins(0);
            var today = Today(p);
            if (slot < 0 || slot >= today.Count || !today[slot].Done || today[slot].claimed) return false;
            p.missionClaimed |= 1 << slot;
            reward = Reward.Coins(today[slot].coins);
            Progress.Apply(p, reward);
            return true;
        }

        /// <summary>All three taken: the bonus, dates and one of the items he has (or more dates before he has any).</summary>
        public static bool ClaimBonus(Profile p, out List<Reward> rewards)
        {
            rewards = new List<Reward>();
            if (!BonusReady(p)) return false;
            p.missionClaimed |= BonusBit;
            rewards.Add(Reward.Coins(BonusCoins));
            var open = new List<Item>();
            foreach (Item i in Enum.GetValues(typeof(Item))) if (Progress.ItemOpen(p, i)) open.Add(i);
            if (open.Count > 0) rewards.Add(Reward.OfItem(open[new SeededRandom(Hash(p.missionDay)).Next(open.Count)]));
            else rewards[0] = Reward.Coins(BonusCoins * 2);
            foreach (var r in rewards) Progress.Apply(p, r);
            return true;
        }
    }
}
