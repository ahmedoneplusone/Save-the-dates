using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// Everything the game remembers about one player, saved as one small JSON file.
    /// Unknown or missing fields fall back to defaults, so old saves keep working after updates.
    /// </summary>
    public sealed class Profile
    {
        public const int CurrentVersion = 2;              // 2: chapter 1 is 16 levels (Chapters), so 116 levels instead of 125
        public const int MaxLevel = Chapters.Levels;

        public int version = CurrentVersion;
        public int coins;
        public int[] stars = new int[MaxLevel + 1];       // by level id; 0 = not beaten yet
        public int[] best = new int[MaxLevel + 1];        // best score by level id
        public int[] items = new int[4];                  // by Item
        public int[] boosts = new int[3];                 // by Boost
        public int[] specials = new int[4];               // special shots left, by Progress.Specials (twin, ember, rocket, the top), for either kid
        public int introduced;                            // bit per item (0..3), boost (8..10) and special shot (16..18) whose starter supply was given
        public Gear gear = Gear.Football;                 // the shot last chosen on the level card (plain or a special)
        public Weapon weapon = Weapon.Sling;              // from level 4: play with the نبّاطة, the bow or the football (looks only)
        public List<string> owned = new List<string>();   // looks bought in محل الشكل, in the order they were bought
        public string thobe = Looks.DefaultThobe, head = Looks.DefaultHead, glasses = Looks.DefaultGlasses, hair = Looks.DefaultHair;
        public Hero hero = Hero.Hamoudi;                  // who he plays as: حمودي or his sister رؤيا (update 1.7)
        // her look, kept beside his so each kid wears their own (her glasses are her own pick from the shared shelf)
        public string rDress = Looks.RoyaDress, rHead = Looks.RoyaHead, rGlasses = Looks.DefaultGlasses, rHair = Looks.RoyaHair;
        public string ball = Looks.DefaultBall;           // football skin (looks only)
        public string sling = Looks.DefaultWeapon;        // the نبّاطة, whoever is played (looks only)
        public string bow = "";                           // the bow, once one is bought from السلاح, whoever is played (looks only); "" = none yet
        public string ammo = Looks.DefaultAmmo;           // the حصى and its trail, for the نبّاطة and the bow alike (looks only)
        public bool music = true, sfx = true, haptics = true;
        public bool allLevels;                            // every level open (the unlock purchase, once it is on sale)
        public bool lessMotion;                           // no screen shake and no freeze frames (settings)
        public string trialLook = "", trialPrev = "";     // a piece tried in a level before buying it (Progress.StartTrial), and what it replaced
        public Weapon trialWeapon;
        public bool notify = true;                        // reminders on the phone (Reminders), once the player said yes to them
        public bool notifyAsked;                          // the game has asked whether to remind (once, after the first levels)
        public int giftStreak;                            // daily gifts opened on days in a row (1 to 7, then it starts again)
        public string giftDay = "";                       // the day the daily gift was last opened (yyyy-MM-dd)
        public string winDay = "";                        // the day the first-win-of-the-day coins were last paid
        public string dailyDay = "";                      // the day تحدي اليوم was last won
        public int dailyWins;
        public int chests;                                // star chests opened so far
        public int dates, wins, plays;                    // lifetime counters
        public int cleanWins;                             // levels won without using an item
        public int goldenGoats;                           // levels the golden goat saved
        public int legendCombos;                          // legendary (tier 3) combos
        public List<string> achieved = new List<string>(); // achievements already paid out
        public string weekKey = "";                       // the week the scores below belong to (Progress.WeekKey)
        public List<int> weekScores = new List<int>();    // تحدي الأسبوع: this week's best winning scores, highest first (top 5)
        public int lastWeekBest;                          // the best score of the last week played
        public string weeklyWinWeek = "";                 // the week the weekly prize was last paid
        public int weeklyWins;                            // weeks with a weekly challenge win
        public bool footballScene;                        // the level 4 scene has played
        public bool tutorialDone;                         // the first aim hint has been shown and used
        public List<string> tips = new List<string>();    // the tips already read (Tips), by id
        public bool fast;                                 // تسريع stays on until it is switched off
        public int lossLevel, lossCount;                  // losses in a row on a level: after two, a free نعال for the next try (Progress.HelpAfter)
        public int lastLevel = 1;                         // the tray the map scrolls to
        public string missionDay = "";                    // the day today's missions were drawn (Missions)
        public List<string> missions = new List<string>(); // "Kind:target:coins", one per mission
        public int[] missionProgress = new int[Missions.Count];
        // «الكشتة» (update 1.7): the winter's firewood and the rungs already taken
        public string kashtaKey = "";
        public int kashtaWood, kashtaClaimed;
        // «دوري الحواري» (update 1.7): this week's points and last week's unpaid table
        public string leagueWeek = "", leagueDay = "", leaguePrizeWeek = "", leaguePrizeTaken = "";
        public int leaguePoints, leagueToday, leaguePrizePoints;
        public string momentWeek = "";                   // «لقطة الأسبوع» (update 1.7): the week its few dates were taken
        public int dialect;                               // kept for save compatibility (the لهجة packs were dropped in 1.7)
        public int alleyBuilt;                            // «حارتي» (update 1.7): a bit per piece already built (Alley)
        public int endlessBest, endlessScore, endlessRuns;   // «بلا نهاية»: the most turns lasted, the best score, runs played
        public int dance;                                 // the win dance picked (Dances), 0 = the hop
        public int missionClaimed;                        // bit per mission taken, then Missions.BonusBit
        public long savedAt;                              // when this copy last changed (UTC Unix seconds): the newer copy's wallet and outfit win a cloud merge (CloudSave)

        public bool IsRoya => hero == Hero.Roya;

        /// <summary>What the kid being played wears or plays with from a shelf.</summary>
        public string Equipped(Shelf s) => Equipped(s, hero);

        public string Equipped(Shelf s, Hero h)
        {
            bool r = h == Hero.Roya;
            switch (s)
            {
                case Shelf.Thobe: return r ? rDress : thobe;
                case Shelf.Head: return r ? rHead : head;
                case Shelf.Glasses: return r ? rGlasses : glasses;
                case Shelf.Hair: return r ? rHair : hair;
                case Shelf.Ball: return ball;
                case Shelf.Weapon: return sling;
                case Shelf.Bow: return bow;
                default: return ammo;
            }
        }

        /// <summary>The look of the kid being played: (thobe or جلابية, head piece, glasses, hair).</summary>
        public (string thobe, string head, string glasses, string hair) Wearing() => Wearing(hero);

        public (string thobe, string head, string glasses, string hair) Wearing(Hero h) =>
            h == Hero.Roya ? (rDress, rHead, rGlasses, rHair) : (thobe, head, glasses, hair);

        /// <summary>A bow has been bought: it joins the level card's weapon button, for either kid.</summary>
        public bool HasBow => !string.IsNullOrEmpty(bow);

        /// <summary>The look a weapon is drawn with: the bow while one is owned, else the نبّاطة. The same for both kids.</summary>
        public string WeaponLook(Weapon w) => w == Weapon.Bow && HasBow ? bow : sling;

        /// <summary>
        /// Wear a piece. A نبّاطة, a bow or a ball skin from السلاح is also what he plays with from then on (he can switch
        /// back on the level card); a حصى style goes with the نبّاطة and the bow alike, so it leaves the weapon as it is.
        /// </summary>
        public void Equip(Look look)
        {
            // her pieces go on her, his on him; the glasses on whoever is being played; the weapons are shared
            bool r = look.hero == Hero.Roya || look.hero == null && IsRoya;
            if (r && (look.shelf == Shelf.Thobe || look.shelf == Shelf.Head || look.shelf == Shelf.Glasses || look.shelf == Shelf.Hair))
            {
                switch (look.shelf)
                {
                    case Shelf.Thobe: rDress = look.id; break;
                    case Shelf.Head: rHead = look.id; break;
                    case Shelf.Glasses: rGlasses = look.id; break;
                    default: rHair = look.id; break;
                }
                return;
            }
            switch (look.shelf)
            {
                case Shelf.Thobe: thobe = look.id; break;
                case Shelf.Head: head = look.id; break;
                case Shelf.Glasses: glasses = look.id; break;
                case Shelf.Ball: ball = look.id; weapon = Weapon.Ball; break;
                case Shelf.Weapon: sling = look.id; weapon = Weapon.Sling; break;
                case Shelf.Bow: bow = look.id; weapon = Weapon.Bow; break;
                case Shelf.Ammo: ammo = look.id; break;
                default: hair = look.id; break;
            }
        }

        public bool Owns(Look look) => look.price == 0 || owned.Contains(look.id);

        // ------------------------------------------------------------------ JSON

        public string ToJson()
        {
            var o = new Dictionary<string, object>
            {
                ["version"] = version,
                ["coins"] = coins,
                ["stars"] = IntList(stars),
                ["best"] = IntList(best),
                ["items"] = IntList(items),
                ["boosts"] = IntList(boosts),
                ["specials"] = IntList(specials),
                ["introduced"] = introduced,
                ["gear"] = gear.ToString(),
                ["owned"] = new List<object>(owned),
                ["thobe"] = thobe,
                ["head"] = head,
                ["glasses"] = glasses,
                ["hair"] = hair,
                ["hero"] = hero.ToString(),
                ["rDress"] = rDress,
                ["rHead"] = rHead,
                ["rGlasses"] = rGlasses,
                ["rHair"] = rHair,
                ["ball"] = ball,
                ["weapon"] = weapon.ToString(),
                ["sling"] = sling,
                ["bow"] = bow,
                ["ammo"] = ammo,
                ["music"] = music,
                ["sfx"] = sfx,
                ["haptics"] = haptics,
                ["lessMotion"] = lessMotion,
                ["notify"] = notify,
                ["trialLook"] = trialLook,
                ["trialPrev"] = trialPrev,
                ["trialWeapon"] = trialWeapon.ToString(),
                ["notifyAsked"] = notifyAsked,
                ["allLevels"] = allLevels,
                ["giftStreak"] = giftStreak,
                ["giftDay"] = giftDay,
                ["winDay"] = winDay,
                ["dailyDay"] = dailyDay,
                ["dailyWins"] = dailyWins,
                ["chests"] = chests,
                ["dates"] = dates,
                ["wins"] = wins,
                ["plays"] = plays,
                ["cleanWins"] = cleanWins,
                ["goldenGoats"] = goldenGoats,
                ["legendCombos"] = legendCombos,
                ["achieved"] = new List<object>(achieved),
                ["weekKey"] = weekKey,
                ["weekScores"] = IntList(weekScores.ToArray()),
                ["lastWeekBest"] = lastWeekBest,
                ["weeklyWinWeek"] = weeklyWinWeek,
                ["weeklyWins"] = weeklyWins,
                ["footballScene"] = footballScene,
                ["tutorialDone"] = tutorialDone,
                ["tips"] = new List<object>(tips),
                ["fast"] = fast,
                ["lossLevel"] = lossLevel, ["lossCount"] = lossCount,
                ["lastLevel"] = lastLevel,
                ["missionDay"] = missionDay,
                ["missions"] = new List<object>(missions),
                ["missionProgress"] = IntList(missionProgress),
                ["missionClaimed"] = missionClaimed,
                ["dance"] = dance,
                ["kashtaKey"] = kashtaKey,
                ["kashtaWood"] = kashtaWood,
                ["kashtaClaimed"] = kashtaClaimed,
                ["leagueWeek"] = leagueWeek,
                ["leagueDay"] = leagueDay,
                ["leaguePrizeWeek"] = leaguePrizeWeek,
                ["leaguePrizeTaken"] = leaguePrizeTaken,
                ["leaguePoints"] = leaguePoints,
                ["leagueToday"] = leagueToday,
                ["leaguePrizePoints"] = leaguePrizePoints,
                ["momentWeek"] = momentWeek,
                ["dialect"] = dialect,
                ["alleyBuilt"] = alleyBuilt,
                ["endlessBest"] = endlessBest,
                ["endlessScore"] = endlessScore,
                ["endlessRuns"] = endlessRuns,
                ["savedAt"] = (double)savedAt,
            };
            return Json.Write(o, true);
        }

        public static Profile FromJson(string text)
        {
            var p = new Profile();
            Dictionary<string, object> o;
            try { o = Json.Obj(Json.Parse(text)); }
            catch (Exception) { return p; }
            if (o == null) return p;
            p.version = o.Int("version", CurrentVersion);
            p.coins = Math.Max(0, o.Int("coins"));
            if (p.version < 2)
            {
                // a save from the 25-levels-a-world layout: move each level's stars and score to where the level is now
                var oldStars = new int[126]; var oldBest = new int[126];
                ReadInts(o.Get("stars"), oldStars, 0, 3);
                ReadInts(o.Get("best"), oldBest, 0, int.MaxValue);
                for (int old = 1; old <= 125; old++)
                {
                    int now = Chapters.FromOld(old);
                    if (now > 0) { p.stars[now] = oldStars[old]; p.best[now] = oldBest[old]; }
                }
            }
            else
            {
                ReadInts(o.Get("stars"), p.stars, 0, 3);
                ReadInts(o.Get("best"), p.best, 0, int.MaxValue);
            }
            ReadInts(o.Get("items"), p.items, 0, 999);
            ReadInts(o.Get("boosts"), p.boosts, 0, 999);
            p.introduced = o.Int("introduced");
            ReadSpecials(o.Get("specials"), p);
            string gearName = o.Str("gear", "Football");
            gearName = gearName == "Candy" ? "Twin" : gearName == "Henna" ? "Ember" : gearName == "Incense" ? "Rocket" : gearName;   // her old shots
            if (Enum.TryParse(gearName, out Gear g) && g != Gear.Pebbles) p.gear = g;
            var owned = Json.Arr(o.Get("owned"));
            if (owned != null)
                foreach (var x in owned)
                    if (x is string s)
                    {
                        if (Looks.Find(s) != null) { if (!p.owned.Contains(s)) p.owned.Add(s); }
                        else p.coins += Looks.Refund(s);              // once: the piece is not written back
                    }
            p.thobe = ValidLook(o.Str("thobe"), Shelf.Thobe, p);
            p.head = ValidLook(o.Str("head"), Shelf.Head, p);
            p.glasses = ValidLook(o.Str("glasses"), Shelf.Glasses, p);
            p.hair = ValidLook(o.Str("hair"), Shelf.Hair, p);
            p.ball = ValidLook(o.Str("ball"), Shelf.Ball, p);
            if (Enum.TryParse(o.Str("hero", "Hamoudi"), out Hero h) && Enum.IsDefined(typeof(Hero), h)) p.hero = h;
            p.rDress = ValidLook(o.Str("rDress"), Shelf.Thobe, p, Hero.Roya);
            p.rHead = ValidLook(o.Str("rHead"), Shelf.Head, p, Hero.Roya);
            p.rGlasses = ValidLook(o.Str("rGlasses"), Shelf.Glasses, p, Hero.Roya);
            p.rHair = ValidLook(o.Str("rHair"), Shelf.Hair, p, Hero.Roya);
            string oldSling = o.Str("sling");
            p.sling = ValidLook(oldSling, Shelf.Weapon, p);
            p.bow = ValidLook(o.Str("bow"), Shelf.Bow, p);          // "" when he has none
            p.ammo = ValidLook(o.Str("ammo"), Shelf.Ammo, p);
            if (Enum.TryParse(o.Str("weapon", "Sling"), out Weapon wpn) && Enum.IsDefined(typeof(Weapon), wpn)) p.weapon = wpn;
            // until update 1.6 a bow was worn in the نبّاطة's place: it is his bow now (and what he plays with, if he played
            // with it), and his نبّاطة is the last one he bought
            if (Looks.IsBow(oldSling) && ValidLook(oldSling, Shelf.Bow, p) == oldSling)
            {
                if (!p.HasBow) p.bow = oldSling;
                p.sling = LastBought(p, Shelf.Weapon);
                if (p.weapon == Weapon.Sling) p.weapon = Weapon.Bow;
            }
            if (!p.HasBow) p.bow = LastBought(p, Shelf.Bow);   // a bow bought then, but not worn last: his bow all the same
            if (p.weapon == Weapon.Bow && string.IsNullOrEmpty(p.bow)) p.weapon = Weapon.Sling;
            p.music = o.Bool("music", true);
            p.sfx = o.Bool("sfx", true);
            p.haptics = o.Bool("haptics", true);
            p.lessMotion = o.Bool("lessMotion", false);
            p.notify = o.Bool("notify", true);
            // a save taken during a trial (the game closed mid-level) comes back with the player's own piece on
            string trialPrev = o.Str("trialPrev", "");
            if (o.Str("trialLook", "") != "")
            {
                var prev = Looks.Find(trialPrev);
                if (prev != null && p.Owns(prev)) p.Equip(prev);
                if (Enum.TryParse(o.Str("trialWeapon", "Sling"), out Weapon tw) && Enum.IsDefined(typeof(Weapon), tw)) p.weapon = tw;
                if (p.weapon == Weapon.Bow && string.IsNullOrEmpty(p.bow)) p.weapon = Weapon.Sling;
            }
            p.notifyAsked = o.Bool("notifyAsked", false);
            p.allLevels = o.Bool("allLevels", false);
            p.giftStreak = Math.Max(0, Math.Min(7, o.Int("giftStreak")));
            p.giftDay = o.Str("giftDay", "");
            p.winDay = o.Str("winDay", "");
            p.dailyDay = o.Str("dailyDay", "");
            p.dailyWins = Math.Max(0, o.Int("dailyWins"));
            p.chests = Math.Max(0, o.Int("chests"));
            p.dates = Math.Max(0, o.Int("dates"));
            p.wins = Math.Max(0, o.Int("wins"));
            p.plays = Math.Max(0, o.Int("plays"));
            p.cleanWins = Math.Max(0, o.Int("cleanWins"));
            p.goldenGoats = Math.Max(0, o.Int("goldenGoats"));
            p.legendCombos = Math.Max(0, o.Int("legendCombos"));
            var achieved = Json.Arr(o.Get("achieved"));
            if (achieved != null)
                foreach (var x in achieved)
                    if (x is string s && !p.achieved.Contains(s)) p.achieved.Add(s);
            p.weekKey = o.Str("weekKey", "");
            var week = Json.Arr(o.Get("weekScores"));
            if (week != null)
                foreach (var x in week)
                    if (x is double d && d > 0 && p.weekScores.Count < Progress.WeeklyBoard) p.weekScores.Add((int)Math.Min(int.MaxValue, d));
            p.weekScores.Sort((a, b) => b.CompareTo(a));
            p.lastWeekBest = Math.Max(0, o.Int("lastWeekBest"));
            p.weeklyWinWeek = o.Str("weeklyWinWeek", "");
            p.weeklyWins = Math.Max(0, o.Int("weeklyWins"));
            p.footballScene = o.Bool("footballScene");
            p.tutorialDone = o.Bool("tutorialDone");
            p.savedAt = (long)o.Num("savedAt", 0);
            p.missionDay = o.Str("missionDay", "");
            var missions = Json.Arr(o.Get("missions"));
            if (missions != null)
                foreach (var x in missions)
                    if (x is string s && p.missions.Count < Missions.Count) p.missions.Add(s);
            ReadInts(o.Get("missionProgress"), p.missionProgress, 0, 9999);
            p.missionClaimed = o.Int("missionClaimed");
            p.dance = o.Int("dance");
            p.kashtaKey = o.Str("kashtaKey", "");
            p.kashtaWood = o.Int("kashtaWood");
            p.kashtaClaimed = o.Int("kashtaClaimed");
            p.leagueWeek = o.Str("leagueWeek", "");
            p.leagueDay = o.Str("leagueDay", "");
            p.leaguePrizeWeek = o.Str("leaguePrizeWeek", "");
            p.leaguePrizeTaken = o.Str("leaguePrizeTaken", "");
            p.leaguePoints = o.Int("leaguePoints");
            p.leagueToday = o.Int("leagueToday");
            p.leaguePrizePoints = o.Int("leaguePrizePoints");
            p.momentWeek = o.Str("momentWeek", "");
            p.dialect = o.Int("dialect");
            p.alleyBuilt = o.Int("alleyBuilt");
            p.endlessBest = o.Int("endlessBest");
            p.endlessScore = o.Int("endlessScore");
            p.endlessRuns = o.Int("endlessRuns");
            var tips = Json.Arr(o.Get("tips"));
            if (tips != null)
            {
                foreach (var x in tips)
                    if (x is string s && !p.tips.Contains(s)) p.tips.Add(s);
            }
            else Tips.ReadUpTo(p, Progress.HighestBeaten(p));    // a save from before the tips: what was met counts as read
            p.lastLevel = Math.Max(1, Math.Min(MaxLevel, o.Int("lastLevel", 1)));
            p.fast = o.Bool("fast");
            p.lossLevel = o.Int("lossLevel"); p.lossCount = Math.Max(0, o.Int("lossCount"));
            if (p.version < 2) { p.lastLevel = Math.Max(1, Chapters.FromOld(o.Int("lastLevel", 1))); p.version = CurrentVersion; }
            Progress.IntroduceSpecials(p);                    // saves from before the special shots were a stock: a starter supply each
            return p;
        }

        /// <summary>
        /// The special shots' stock. Update 1.7 saved seven (twin, ember, rocket, رؤيا's three, the top); hers were dropped
        /// on 25 December 2026, so what was left of them joins his: the handful the twin, the henna the ember, the incense
        /// the rocket. The "starter supply given" bits (16 up) move the same way.
        /// </summary>
        static void ReadSpecials(object src, Profile p)
        {
            var l = Json.Arr(src);
            if (l == null || l.Count != 7) { ReadInts(src, p.specials, 0, 999); return; }
            var old = new int[7];
            ReadInts(src, old, 0, 999);
            for (int i = 0; i < 3; i++) p.specials[i] = Math.Min(999, old[i] + old[i + 3]);
            p.specials[3] = old[6];
            bool top = (p.introduced & (1 << 22)) != 0;
            p.introduced &= ~(0xF << 19);
            if (top) p.introduced |= 1 << 19;
        }

        static List<object> IntList(int[] a)
        {
            var l = new List<object>(a.Length);
            foreach (int x in a) l.Add(x);
            return l;
        }

        static void ReadInts(object src, int[] into, int min, int max)
        {
            var l = Json.Arr(src);
            if (l == null) return;
            for (int i = 0; i < into.Length && i < l.Count; i++)
                if (l[i] is double d) into[i] = (int)Math.Max(min, Math.Min(max, d));
        }

        static string ValidLook(string id, Shelf shelf, Profile p, Hero h = Hero.Hamoudi)
        {
            var look = id == null ? null : Looks.Find(id);
            if (look == null || look.shelf != shelf || !look.For(h) || !p.Owns(look)) return Looks.Default(shelf, h);
            return id;
        }

        /// <summary>The piece of a shelf he bought last (owned is kept in buying order), or its free one.</summary>
        static string LastBought(Profile p, Shelf shelf)
        {
            for (int i = p.owned.Count - 1; i >= 0; i--)
            {
                var look = Looks.Find(p.owned[i]);
                if (look != null && look.shelf == shelf && look.For(Hero.Hamoudi)) return look.id;
            }
            return Looks.Default(shelf);
        }
    }
}
