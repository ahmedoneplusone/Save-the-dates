using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// Win dances (update 1.7): what the kid does when a level is won. The plain hop is there from the start; the others
    /// open as stars are earned across the map, and the player picks one in the shop. Looks only, nothing to buy.
    /// </summary>
    public static class Dances
    {
        public sealed class Dance
        {
            public int id;
            public string name;     // Arabic; Loc.T gives the English
            public int stars;       // total stars that open it
        }

        public static readonly IReadOnlyList<Dance> All = new[]
        {
            new Dance { id = 0, name = "النطّة", stars = 0 },
            new Dance { id = 1, name = "العرضة", stars = 40 },
            new Dance { id = 2, name = "السامري", stars = 90 },
            new Dance { id = 3, name = "اللفّة", stars = 150 },
            new Dance { id = 4, name = "قفزة الكورة", stars = 220 },
        };

        public static bool IsOpen(Profile p, int id) =>
            id >= 0 && id < All.Count && Progress.TotalStars(p) >= All[id].stars;

        /// <summary>The dance to play: the one picked, or the hop if the pick is unknown or (after a reset) not open.</summary>
        public static int Current(Profile p) => IsOpen(p, p.dance) ? p.dance : 0;

        public static bool Pick(Profile p, int id)
        {
            if (!IsOpen(p, id)) return false;
            p.dance = id;
            return true;
        }

        /// <summary>The next dance still shut, or null when all are open (for the goals banner and the shop).</summary>
        public static Dance Next(Profile p)
        {
            int have = Progress.TotalStars(p);
            foreach (var d in All) if (have < d.stars) return d;
            return null;
        }
    }
}
