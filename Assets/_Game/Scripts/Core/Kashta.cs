using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// «الكشتة» (update 1.7): the winter camp. From December to mid-February every win brings back حطب (firewood);
    /// the fire on the map grows with it, and a ladder of prizes opens as it burns higher. It runs on the phone's own
    /// calendar, like the other seasons, and starts again each winter.
    /// </summary>
    public static class Kashta
    {
        public sealed class Rung
        {
            public int wood;
            public Reward reward;
            public string name;       // Arabic; Loc.T gives the English
        }

        /// <summary>The ladder, in order. The last rung hands over the الكشتة look itself.</summary>
        public static readonly IReadOnlyList<Rung> Ladder = new[]
        {
            new Rung { wood = 6,  name = "٢٠٠ تمرة",      reward = Reward.Coins(200) },
            new Rung { wood = 14, name = "رمية خاصة",      reward = Reward.OfSpecial(Gear.Ember) },
            new Rung { wood = 24, name = "كيس الكور",      reward = Reward.OfBoost(Boost.Sack, 2) },
            new Rung { wood = 36, name = "٥٠٠ تمرة",      reward = Reward.Coins(500) },
            new Rung { wood = 50, name = "لوك الكشتة",     reward = Reward.Coins(0) },      // the look, handed over by Progress
        };

        public const string LookId = "kashta";          // the ready look given at the top of the ladder
        public static int Top => Ladder[Ladder.Count - 1].wood;

        /// <summary>1 December to 15 February, on the phone's own date.</summary>
        public static bool InSeason(DateTime local) =>
            local.Month == 12 || local.Month == 1 || (local.Month == 2 && local.Day <= 15);

        /// <summary>The winter a date belongs to, named by the December it starts in, so January keeps the same run.</summary>
        public static string SeasonKey(DateTime local) => "k" + (local.Month == 12 ? local.Year : local.Year - 1);

        public static bool Open(Profile p, DateTime local) => InSeason(local) && Progress.HighestBeaten(p) >= Missions.OpenAfter;

        /// <summary>A new winter wipes the last one's firewood and prizes.</summary>
        public static void Roll(Profile p, DateTime local)
        {
            string key = SeasonKey(local);
            if (!InSeason(local) || p.kashtaKey == key) return;
            p.kashtaKey = key;
            p.kashtaWood = 0;
            p.kashtaClaimed = 0;
        }

        /// <summary>The firewood a finished level brings back: 1 for the win, 1 more for three stars, 2 more for a boss.</summary>
        public static int WoodFor(MissionPlay play, bool boss)
        {
            if (!play.won || play.practice) return 0;
            return 1 + (play.stars >= 3 ? 1 : 0) + (boss ? 2 : 0);
        }

        /// <summary>Adds the firewood from a win. Returns what was added (0 outside the season).</summary>
        public static int Add(Profile p, DateTime local, int wood)
        {
            if (!InSeason(local) || wood <= 0) return 0;
            Roll(p, local);
            p.kashtaWood = Math.Min(Top, p.kashtaWood + wood);
            return wood;
        }

        public static bool Claimed(Profile p, int rung) => (p.kashtaClaimed & (1 << rung)) != 0;
        public static bool Ready(Profile p, int rung) => rung >= 0 && rung < Ladder.Count && p.kashtaWood >= Ladder[rung].wood && !Claimed(p, rung);

        /// <summary>How many rungs are waiting, for the red dot on the map button.</summary>
        public static int Waiting(Profile p)
        {
            int n = 0;
            for (int i = 0; i < Ladder.Count; i++) if (Ready(p, i)) n++;
            return n;
        }

        /// <summary>Takes one rung's prize. The last rung hands over the الكشتة look instead of a reward.</summary>
        public static bool Claim(Profile p, int rung, out Reward reward, out bool look)
        {
            reward = Reward.Coins(0);
            look = false;
            if (!Ready(p, rung)) return false;
            p.kashtaClaimed |= 1 << rung;
            if (rung == Ladder.Count - 1)
            {
                look = true;
                foreach (var o in Looks.Outfits)
                {
                    if (o.id != LookId) continue;
                    foreach (var piece in o.Pieces()) if (piece != null && !p.owned.Contains(piece)) p.owned.Add(piece);
                }
                return true;
            }
            reward = Ladder[rung].reward;
            Progress.Apply(p, reward);
            return true;
        }

        /// <summary>How high the fire burns, 0 to 1, for the map button and the card.</summary>
        public static float Flame(Profile p) => Math.Min(1f, p.kashtaWood / (float)Top);
    }
}
