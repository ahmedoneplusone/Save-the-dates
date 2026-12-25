using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>One goal on the map's banner: what to do (Arabic, {0} for the number), how far along, and the level it opens.</summary>
    public struct Goal
    {
        public string text;
        public int number;           // the level (or count) the text names
        public string name;          // {1}: what opens (Arabic; Loc gives the English)
        public int have, need;       // progress, for its little bar
        public int level;            // the level card a tap opens (0: none)
    }

    /// <summary>
    /// The map's goals banner (update 1.7, "home screen goals"): the next few things worth doing, so a player opening the
    /// game always sees a reason to play one more level. In order: the region's boss when it is close, the next thing that
    /// opens (an item, a boost, a special shot), the region itself, and a recent level short of three stars.
    /// </summary>
    public static class Goals
    {
        public static List<Goal> For(Profile p)
        {
            var l = new List<Goal>();
            int beaten = Progress.HighestBeaten(p);
            int next = Math.Min(Chapters.Levels, beaten + 1);
            if (beaten >= Chapters.Levels) next = 0;
            if (next > 0)
            {
                int ch = Chapters.Of(next), boss = Chapters.Last(ch), first = Chapters.First(ch);
                if (boss - beaten <= 6)
                    l.Add(new Goal { text = "الزعيم في المرحلة {0}", number = boss, have = beaten - first + 1, need = boss - first + 1, level = next });
                // the next thing that opens
                var opens = new List<(int at, string name)>();
                foreach (Item i in Enum.GetValues(typeof(Item))) opens.Add((Progress.IntroLevel(i), Progress.ItemNames[(int)i]));
                foreach (Boost b in Enum.GetValues(typeof(Boost))) opens.Add((Progress.IntroLevel(b), Progress.BoostNames[(int)b]));
                foreach (var g in Progress.SpecialsFor(p.hero)) opens.Add((GearRules.UnlockLevel(g), Progress.GearNames[(int)g]));
                opens.Sort((a, b) => a.at.CompareTo(b.at));
                foreach (var o in opens)
                {
                    if (o.at <= beaten + 1) continue;
                    l.Add(new Goal { text = "{1} تفتح في المرحلة {0}", name = o.name, number = o.at, have = beaten, need = o.at - 1, level = next });
                    break;
                }
                if (boss - beaten > 6)
                    l.Add(new Goal { text = "خلّص المنطقة: الزعيم في المرحلة {0}", number = boss, have = beaten - first + 1, need = boss - first + 1, level = next });
            }
            // the next win dance, when it is within reach (Dances)
            var dance = Dances.Next(p);
            int stars = Progress.TotalStars(p);
            if (dance != null && dance.stars - stars <= 30)
            {
                // Arabic counts: one نجمة وحدة, two نجمتين, three to ten نجوم, eleven and up نجمة
                int left = dance.stars - stars;
                string text = left == 1 ? "رقصة {1} بعد نجمة وحدة" : left == 2 ? "رقصة {1} بعد نجمتين"
                            : left <= 10 ? "رقصة {1} بعد {0} نجوم" : "رقصة {1} بعد {0} نجمة";
                l.Add(new Goal { text = text, name = dance.name, number = left, have = stars, need = dance.stars, level = next > 0 ? next : 0 });
            }
            // a recent level short of three stars (the nearest behind the player)
            for (int id = beaten; id >= Math.Max(1, beaten - 15); id--)
            {
                if (id >= p.stars.Length || p.stars[id] >= 3 || p.stars[id] == 0) continue;
                l.Add(new Goal { text = "جيب ٣ نجوم في المرحلة {0}", number = id, have = p.stars[id], need = 3, level = id });
                break;
            }
            return l;
        }
    }
}
