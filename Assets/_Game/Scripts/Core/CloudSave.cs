using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// Merging the save on this phone with the copy in the player's cloud (iCloud on iPhone, Play Games saved games on
    /// Android; the developer's request, 15 November 2026), so progress follows the player to a new phone and nothing is lost
    /// when two phones played offline.
    ///
    /// Progress only ever grows, so it is merged piece by piece and nothing earned on either phone is lost: stars and best
    /// scores per level (the higher), looks bought, achievements and tips (both lists together), the unlock, the starter
    /// supplies given, the scenes seen, the lifetime counters (the higher), and the latest daily and weekly days.
    ///
    /// The wallet (dates, items, boosts, special shots) and what he wears come whole from the copy that changed last
    /// (Profile.savedAt). Adding them up would pay the same dates twice, and the higher of each could be spent on one phone
    /// and spent again on the other; the last copy is the one the player last saw. The phone's own settings (sound, music,
    /// haptics, less motion, language) stay as they are on each phone.
    /// </summary>
    public static class CloudSave
    {
        /// <summary>The key the save sits under in the cloud store.</summary>
        public const string Key = "profile";

        /// <summary>Merge the cloud copy into the phone's profile, in place. True when anything changed.</summary>
        public static bool Merge(Profile local, Profile cloud)
        {
            if (cloud == null) return false;
            string before = local.ToJson();
            bool cloudNewer = cloud.savedAt > local.savedAt;

            // ---- progress: the best of both
            for (int i = 0; i < local.stars.Length && i < cloud.stars.Length; i++) local.stars[i] = Math.Max(local.stars[i], cloud.stars[i]);
            for (int i = 0; i < local.best.Length && i < cloud.best.Length; i++) local.best[i] = Math.Max(local.best[i], cloud.best[i]);
            Union(local.owned, cloud.owned);
            Union(local.achieved, cloud.achieved);
            Union(local.tips, cloud.tips);
            local.allLevels |= cloud.allLevels;
            local.introduced |= cloud.introduced;
            local.footballScene |= cloud.footballScene;
            local.tutorialDone |= cloud.tutorialDone;
            local.chests = Math.Max(local.chests, cloud.chests);
            local.dates = Math.Max(local.dates, cloud.dates);
            local.wins = Math.Max(local.wins, cloud.wins);
            local.plays = Math.Max(local.plays, cloud.plays);
            local.cleanWins = Math.Max(local.cleanWins, cloud.cleanWins);
            local.goldenGoats = Math.Max(local.goldenGoats, cloud.goldenGoats);
            local.legendCombos = Math.Max(local.legendCombos, cloud.legendCombos);
            local.dailyWins = Math.Max(local.dailyWins, cloud.dailyWins);
            local.weeklyWins = Math.Max(local.weeklyWins, cloud.weeklyWins);
            local.lastLevel = Math.Max(local.lastLevel, cloud.lastLevel);

            // the days: the later one (yyyy-MM-dd sorts as text); the gift streak goes with its day
            if (string.CompareOrdinal(cloud.giftDay, local.giftDay) > 0) { local.giftDay = cloud.giftDay; local.giftStreak = cloud.giftStreak; }
            else if (cloud.giftDay == local.giftDay) local.giftStreak = Math.Max(local.giftStreak, cloud.giftStreak);
            if (string.CompareOrdinal(cloud.winDay, local.winDay) > 0) local.winDay = cloud.winDay;
            if (string.CompareOrdinal(cloud.dailyDay, local.dailyDay) > 0) local.dailyDay = cloud.dailyDay;
            if (Week(cloud.weeklyWinWeek) > Week(local.weeklyWinWeek)) local.weeklyWinWeek = cloud.weeklyWinWeek;

            // this week's scores: the later week's, both lists together when it is the same week
            int lw = Week(local.weekKey), cw = Week(cloud.weekKey);
            if (cw > lw) { local.weekKey = cloud.weekKey; local.weekScores = new List<int>(cloud.weekScores); local.lastWeekBest = cloud.lastWeekBest; }
            else if (cw == lw && cw > 0)
            {
                var all = new List<int>(local.weekScores);
                all.AddRange(cloud.weekScores);
                all.Sort((a, b) => b.CompareTo(a));
                local.weekScores = all.GetRange(0, Math.Min(5, all.Count));
                local.lastWeekBest = Math.Max(local.lastWeekBest, cloud.lastWeekBest);
            }

            // today's missions: the later day's; the same day, the further progress and every one taken on either phone
            int md = string.CompareOrdinal(cloud.missionDay, local.missionDay);
            if (md > 0 && cloud.missions.Count > 0)
            {
                local.missionDay = cloud.missionDay;
                local.missions = new List<string>(cloud.missions);
                Array.Copy(cloud.missionProgress, local.missionProgress, Math.Min(cloud.missionProgress.Length, local.missionProgress.Length));
                local.missionClaimed = cloud.missionClaimed;
            }
            else if (md == 0 && SameList(local.missions, cloud.missions))
            {
                for (int i = 0; i < local.missionProgress.Length && i < cloud.missionProgress.Length; i++)
                    local.missionProgress[i] = Math.Max(local.missionProgress[i], cloud.missionProgress[i]);
                local.missionClaimed |= cloud.missionClaimed;
            }

            // ---- the wallet and the outfit: whole, from the copy that changed last
            if (cloudNewer)
            {
                local.coins = cloud.coins;
                Array.Copy(cloud.items, local.items, Math.Min(cloud.items.Length, local.items.Length));
                Array.Copy(cloud.boosts, local.boosts, Math.Min(cloud.boosts.Length, local.boosts.Length));
                Array.Copy(cloud.specials, local.specials, Math.Min(cloud.specials.Length, local.specials.Length));
                local.gear = cloud.gear;
                local.weapon = cloud.weapon;
                local.thobe = cloud.thobe; local.head = cloud.head; local.glasses = cloud.glasses; local.hair = cloud.hair;
                local.ball = cloud.ball; local.sling = cloud.sling; local.bow = cloud.bow; local.ammo = cloud.ammo;
                local.hero = cloud.hero;
                local.rDress = cloud.rDress; local.rHead = cloud.rHead; local.rGlasses = cloud.rGlasses; local.rHair = cloud.rHair; local.rWeapon = cloud.rWeapon;
                local.savedAt = cloud.savedAt;
            }
            local.version = Math.Max(local.version, cloud.version);
            return local.ToJson() != before;
        }

        /// <summary>Merge a cloud copy given as saved text (null or unreadable: nothing changes).</summary>
        public static bool Merge(Profile local, string cloudJson)
        {
            if (string.IsNullOrEmpty(cloudJson)) return false;
            Profile cloud;
            try { cloud = Profile.FromJson(cloudJson); }
            catch { return false; }
            return Merge(local, cloud);
        }

        static void Union(List<string> into, List<string> from)
        {
            foreach (var s in from) if (!into.Contains(s)) into.Add(s);
        }

        static bool SameList(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static int Week(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Length < 2) return 0;
            return int.TryParse(key.Substring(1), out int n) ? n : 0;
        }
    }
}
