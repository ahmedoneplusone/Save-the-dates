using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    public enum RewardKind { Coins, Item, Boost, Special }

    /// <summary>Something the player is given: coins, an item, a boost or special shots (index = the Gear).</summary>
    public struct Reward
    {
        public RewardKind kind;
        public int index;      // Item, Boost or Gear as int
        public int amount;

        public static Reward Coins(int n) => new Reward { kind = RewardKind.Coins, amount = n };
        public static Reward OfItem(Item i, int n = 1) => new Reward { kind = RewardKind.Item, index = (int)i, amount = n };
        public static Reward OfBoost(Boost b, int n = 1) => new Reward { kind = RewardKind.Boost, index = (int)b, amount = n };
        public static Reward OfSpecial(Gear g, int n = 1) => new Reward { kind = RewardKind.Special, index = (int)g, amount = n };
        public override string ToString() => kind == RewardKind.Coins ? amount + " coins" : kind == RewardKind.Item ? (Item)index + " x" + amount
                                           : kind == RewardKind.Special ? (Gear)index + " x" + amount : (Boost)index + " x" + amount;
    }

    /// <summary>What a won level paid out, for the result card.</summary>
    public struct WinResult
    {
        public int levelCoins;     // first clear: grows with the level number, never shrinks
        public int starCoins;      // a replay that earns more stars
        public int dateCoins;      // dates the kid caught
        public int dayCoins;       // the first win of the day
        public bool firstClear;
        public bool newBest;
        public int oldStars;
        public bool hasBonus;      // the first 3-star clear of a level gives one random item
        public Reward bonus;
        public int Total => levelCoins + starCoins + dateCoins + dayCoins;
    }

    /// <summary>
    /// The no-purchase economy and progress rules (Port Plan "Power-ups", "Level choosing area", "Piffle's complaints, fixed").
    /// Everything here is plain arithmetic on a Profile, so it is unit-tested outside Unity.
    /// </summary>
    public static class Progress
    {
        // ------------------------------------------------------------------ prices (coins earned in play only)
        public const int ReviveCost = 120;
        public const int ChestEvery = 20;
        public const int ChestCoins = 100;
        public const int StarterSupply = 3;
        public const int DailyChallengeLevel = 20;
        public const int DailyChallengeCoins = 150;
        public const int FirstWinCoins = 50;

        public static int Price(Item i) => i == Item.Slipper ? 120 : i == Item.Shake ? 150 : i == Item.Faz3a ? 200 : 250;
        public static int Price(Boost b) => b == Boost.Sunglasses ? 150 : b == Boost.Sack ? 200 : 250;

        /// <summary>The level that introduces each item and boost, with a starter supply of 3.</summary>
        public static int IntroLevel(Item i) => i == Item.Shake ? 8 : i == Item.Slipper ? 12 : i == Item.Watermelon ? 16 : 20;
        public static int IntroLevel(Boost b) => b == Boost.Sack ? 10 : b == Boost.Sunglasses ? 14 : 18;

        public static readonly string[] ItemNames = { "هزّ النخلة", "فزعة", "النعال", "حبحبة" };          // by Item
        public static readonly string[] BoostNames = { "الجزمة الذهبية", "النظارة الشمسية", "كيس الكور" }; // by Boost, with the football
        public static readonly string[] GearNames = { "النبّاطة", "الكورة", "كورة التوأم", "كورة الجمر", "الكورة الصاروخية",
                                                      "حفنة القرقيعان", "نقش الحناء", "المبخرة", "الدوّامة" }; // by Gear, with the football

        public static readonly string[] WeaponNames = { "النبّاطة", "الكورة", "القوس" };   // by Weapon

        public static string WeaponName(Weapon w) => WeaponNames[(int)w];

        /// <summary>A shot's name for the weapon it leaves (the نبّاطة, the bow or the football).</summary>
        public static string GearName(Gear g, Weapon w, Hero h = Hero.Hamoudi)
        {
            if (w == Weapon.Ball && g != Gear.Pebbles) return GearNames[(int)g];
            bool bow = w == Weapon.Bow && g != Gear.Pebbles;      // the pebble levels are always the نبّاطة
            if (bow && h == Hero.Roya && g == Gear.Football) return "الخذاريف";   // her bow slot is the خذروف, not a bow
            switch (g)
            {
                case Gear.Twin: return bow ? "سهم التوأم" : "حصاة التوأم";
                case Gear.Ember: return bow ? "السهم الناري" : "الجمرة";
                case Gear.Rocket: return bow ? "السهم الصاروخي" : "الحصاة الصاروخية";
                case Gear.Candy: case Gear.Henna: case Gear.Incense: case Gear.Top: return GearNames[(int)g];   // her shots and the top keep their names
                default: return bow ? "السهام" : "الحصى";
            }
        }

        /// <summary>A boost's name for the weapon it goes with: the boot and the bag of balls are the football's.</summary>
        public static string BoostName(Boost b, Weapon w, Hero h = Hero.Hamoudi)
        {
            if (w == Weapon.Ball || b == Boost.Sunglasses) return BoostNames[(int)b];
            bool bow = w == Weapon.Bow;
            if (h == Hero.Roya)       // her مهفّة throws حصى; her bow slot is the خذروف (no bowstring, no quiver)
            {
                if (b == Boost.Boots) return bow ? "الخيط الذهبي" : "المهفّة الذهبية";
                return bow ? "كيس الخذاريف" : "كيس الحصى";
            }
            if (b == Boost.Boots) return bow ? "الوتر الذهبي" : "المطّاط الذهبي";
            return bow ? "جعبة السهام" : "كيس الحصى";
        }

        /// <summary>A boost's name for the weapon the player last picked (outside a level: the shop, gifts, chests).</summary>
        public static string BoostName(Boost b, Profile p) => BoostName(b, p.weapon, p.hero);

        public static string ItemHelp(Item i)
        {
            switch (i)
            {
                case Item.Shake: return Loc.T("يهزّ النخلة: الأرقام الصغيرة تنزل لك والتمر يرتفع صف");
                case Item.Faz3a: return Loc.T("الجيران يمسكون السعف: ما ينزل التمر هالدور");
                case Item.Slipper: return Loc.T("اختر تمرة والنعال يكسرها");
                default: return Loc.T("اختر مكان والحبحبة تفقع ٣×٣");
            }
        }

        public static string BoostHelp(Boost b) => BoostHelp(b, Weapon.Ball);

        public static string BoostHelp(Boost b, Profile p) => BoostHelp(b, p.weapon, p.hero);

        public static string BoostHelp(Boost b, Weapon w, Hero h = Hero.Hamoudi)
        {
            bool ball = w == Weapon.Ball, bow = w == Weapon.Bow, top = bow && h == Hero.Roya;
            switch (b)
            {
                case Boost.Boots: return Loc.T(ball ? "كل كورة تضرب ضربتين" : top ? "كل خذروف يضرب ضربتين" : bow ? "كل سهم يضرب ضربتين" : "كل حصاة تضرب ضربتين");
                case Boost.Sunglasses: return Loc.T("الخط يوريك الارتداد الثاني");
                default: return Loc.T(ball ? "+٣ كور من البداية" : top ? "+٣ خذاريف من البداية" : bow ? "+٣ سهام من البداية" : "+٣ حصى من البداية");
            }
        }

        public static string GearHelp(Gear g)
        {
            switch (g)
            {
                case Gear.Pebbles: return Loc.T("كل حصاة تنقص ١");
                case Gear.Football: return Loc.T("كل ضربة تنقص ١");
                case Gear.Twin: return Loc.T("تنقسم ثنتين أول ما تضرب");
                case Gear.Ember: return Loc.T("كل تمرة تلمسها تنقص ١ زيادة آخر الدور");
                case Gear.Candy: return Loc.T("تطلع ثلاث حلاوات، كل وحدة تضرب أول تمرة وتتفتت");
                case Gear.Henna: return Loc.T("تنقش كل تمرة تلمسها، وآخر الدور كل صف منقوش ينقص ١");
                case Gear.Incense: return Loc.T("دخانها يطلع فوق أول تمرة تضربها: كل اللي فوقها ينقص ١");
                case Gear.Top: return Loc.T("تدوّر عند أول تمرة تضربها: كل اللي حولها ينقص ١");
                default: return Loc.T("تخترق أول تمرة تضربها");
            }
        }

        // ------------------------------------------------------------------ levels

        public static int TotalStars(Profile p)
        {
            int s = 0;
            for (int i = 1; i <= Profile.MaxLevel; i++) s += p.stars[i];
            return s;
        }

        public static int HighestBeaten(Profile p)
        {
            for (int i = Profile.MaxLevel; i >= 1; i--) if (p.stars[i] > 0) return i;
            return 0;
        }

        /// <summary>The level the kid stands on: the first one not beaten yet (stars never block progress).</summary>
        public static int Current(Profile p) => Math.Min(Profile.MaxLevel, HighestBeaten(p) + 1);

        /// <summary>
        /// A level can be played when it is the next one or behind it — levels are always played in order. Without the
        /// game bought, play stops at the end of the free first chapter; buying it (p.allLevels) lifts that cap so the
        /// next level keeps opening past chapter 1. Buying never opens levels out of turn.
        /// </summary>
        public static bool IsOpen(Profile p, int levelId) =>
            levelId >= 1 && levelId <= Profile.MaxLevel && levelId <= Current(p) && (p.allLevels || levelId <= Chapters.FirstLength);

        public static bool AllBeaten(Profile p) => HighestBeaten(p) >= Profile.MaxLevel;

        public static int WorldOf(int levelId) => Chapters.Of(levelId);

        public static bool IsBoss(int levelId) => Chapters.IsBoss(levelId);

        public static bool GearOpen(Profile p, Gear g) => g != Gear.Pebbles && HighestBeaten(p) + 1 >= GearRules.UnlockLevel(g);

        /// <summary>
        /// The shot the level card starts on: the نبّاطة for 1–3, else the last one chosen if it is open and, for a special
        /// shot, one is left; otherwise the plain shot.
        /// </summary>
        public static Gear GearFor(Profile p, int levelId)
        {
            var g = GearRules.Resolve(levelId, p.gear, HighestBeaten(p));
            return IsSpecial(g) && (SpecialsLeft(p, g) <= 0 || !SpecialFor(g, p.hero)) ? Gear.Football : g;
        }

        // ------------------------------------------------------------------ special shots: a stock, like Piffle's super balls
        // Piffle's "super balls" are a level item: each level played with one uses one, and more come from coins and chests
        // (TouchArcade's review, October 2018). Free and unlimited, ours were simply better than the plain shot, so nobody
        // would ever pick the plain one again (the developer's phone test of 1.4.0, 14 November 2026).

        /// <summary>The special shots, in the order of their stock in Profile.specials.</summary>
        public static readonly Gear[] Specials = { Gear.Twin, Gear.Ember, Gear.Rocket, Gear.Candy, Gear.Henna, Gear.Incense, Gear.Top };

        /// <summary>Whose special shot it is: his three, her three (update 1.7), and الدوّامة for both.</summary>
        public static bool SpecialFor(Gear g, Hero h) =>
            g == Gear.Top || (h == Hero.Roya ? g == Gear.Candy || g == Gear.Henna || g == Gear.Incense : g == Gear.Twin || g == Gear.Ember || g == Gear.Rocket);

        /// <summary>The special shots of the kid being played, in their order.</summary>
        public static List<Gear> SpecialsFor(Hero h)
        {
            var l = new List<Gear>();
            foreach (var g in Specials) if (SpecialFor(g, h)) l.Add(g);
            return l;
        }
        public const int SpecialPrice = 300;

        public static bool IsSpecial(Gear g) => g >= Gear.Twin && g <= Gear.Top;
        public static int SpecialIndex(Gear g) => (int)g - (int)Gear.Twin;
        public static int SpecialsLeft(Profile p, Gear g) => IsSpecial(g) ? p.specials[SpecialIndex(g)] : 0;
        public static int Price(Gear g) => SpecialPrice;

        public static List<Gear> OpenSpecials(Profile p)
        {
            var l = new List<Gear>();
            foreach (var g in Specials) if (SpecialFor(g, p.hero) && GearOpen(p, g)) l.Add(g);
            return l;
        }

        public static bool Buy(Profile p, Gear g)
        {
            if (!IsSpecial(g) || !Spend(p, SpecialPrice)) return false;
            p.specials[SpecialIndex(g)]++;
            return true;
        }

        /// <summary>A level started with a special shot uses one (a retry of that level keeps it).</summary>
        public static bool UseSpecial(Profile p, Gear g)
        {
            if (!IsSpecial(g) || p.specials[SpecialIndex(g)] <= 0) return false;
            p.specials[SpecialIndex(g)]--;
            return true;
        }

        /// <summary>
        /// Every special shot that is open gets a starter supply, once (bit 16 + its index in Profile.introduced). Runs after
        /// each win and when a save is loaded, so saves from before the stock get theirs too.
        /// </summary>
        public static List<Reward> IntroduceSpecials(Profile p)
        {
            var given = new List<Reward>();
            foreach (var g in Specials)
            {
                int bit = 1 << (16 + SpecialIndex(g));
                if ((p.introduced & bit) != 0 || !GearOpen(p, g)) continue;
                p.introduced |= bit;
                p.specials[SpecialIndex(g)] += StarterSupply;
                given.Add(Reward.OfSpecial(g, StarterSupply));
            }
            return given;
        }

        /// <summary>Gear that opens when this level is beaten (shown as a new-ball card): the shot of the kid being played.</summary>
        public static Gear? GearUnlockedBy(int beatenLevel, Hero h = Hero.Hamoudi)
        {
            var list = h == Hero.Roya ? new[] { Gear.Football, Gear.Candy, Gear.Henna, Gear.Incense, Gear.Top } : new[] { Gear.Football, Gear.Twin, Gear.Ember, Gear.Rocket, Gear.Top };
            foreach (Gear g in list)
                if (GearRules.UnlockLevel(g) == beatenLevel + 1) return g;
            return null;
        }

        public static bool ItemOpen(Profile p, Item i) => (p.introduced & (1 << (int)i)) != 0;
        public static bool BoostOpen(Profile p, Boost b) => (p.introduced & (1 << (8 + (int)b))) != 0;

        /// <summary>
        /// Give the starter supply for every item and boost whose introduction level has been reached.
        /// Returns what was given, so the game can show the new item's card.
        /// </summary>
        public static List<Reward> Introduce(Profile p, int levelId)
        {
            var given = new List<Reward>();
            foreach (Item i in Enum.GetValues(typeof(Item)))
            {
                if (levelId < IntroLevel(i) || ItemOpen(p, i)) continue;
                p.introduced |= 1 << (int)i;
                p.items[(int)i] += StarterSupply;
                given.Add(Reward.OfItem(i, StarterSupply));
            }
            foreach (Boost b in Enum.GetValues(typeof(Boost)))
            {
                if (levelId < IntroLevel(b) || BoostOpen(p, b)) continue;
                p.introduced |= 1 << (8 + (int)b);
                p.boosts[(int)b] += StarterSupply;
                given.Add(Reward.OfBoost(b, StarterSupply));
            }
            return given;
        }

        /// <summary>
        /// A won level on the player's local date: everything <see cref="RecordWin(Profile,int,int,int,int)"/> pays,
        /// plus <see cref="FirstWinCoins"/> for the first win of each day (any level or تحدي اليوم).
        /// </summary>
        public static WinResult RecordWin(Profile p, int levelId, int stars, int score, int dates, DateTime localDate)
        {
            string day = DayKey(localDate);
            bool first = p.winDay != day;
            p.winDay = day;
            var r = RecordWin(p, levelId, stars, score, dates);
            if (first)
            {
                r.dayCoins = FirstWinCoins;
                p.coins += FirstWinCoins;
            }
            return r;
        }

        /// <summary>A won level: coins, stars, best score and the first-3-star bonus item.</summary>
        public static WinResult RecordWin(Profile p, int levelId, int stars, int score, int dates)
        {
            var r = new WinResult();
            stars = Math.Max(1, Math.Min(3, stars));
            bool daily = levelId <= 0 || levelId > Profile.MaxLevel;
            r.dateCoins = Scoring.CoinsForDates(dates);
            p.wins++;
            p.plays++;
            p.dates += dates;
            if (!daily)
            {
                r.oldStars = p.stars[levelId];
                r.firstClear = r.oldStars == 0;
                if (r.firstClear) r.levelCoins = Scoring.LevelReward(levelId, stars);
                else if (stars > r.oldStars) r.starCoins = 10 * (stars - r.oldStars);
                if (stars == 3 && r.oldStars < 3)
                {
                    r.hasBonus = true;
                    var rng = new SeededRandom(levelId * 7919 + p.wins);
                    r.bonus = Reward.OfItem((Item)rng.Next(4));
                    Apply(p, r.bonus);
                }
                p.stars[levelId] = Math.Max(p.stars[levelId], stars);
                r.newBest = score > p.best[levelId];
                if (r.newBest) p.best[levelId] = score;
                IntroduceSpecials(p);                           // a boss beaten opens a special shot, with its starter supply
            }
            p.coins += r.Total;
            return r;
        }

        /// <summary>A practice win (a replay just for fun): the dates still pay, but stars, best score and prizes stay as they were.</summary>
        public static int RecordPractice(Profile p, int dates)
        {
            int coins = Scoring.CoinsForDates(dates);
            p.plays++;
            p.dates += dates;
            p.coins += coins;
            return coins;
        }

        /// <summary>
        /// How likely the golden goat is on a level: never on levels 1–7 (the goat is still being introduced), harvest days,
        /// تحدي اليوم or تحدي الأسبوع; otherwise one level in twelve.
        /// </summary>
        public static double GoldenGoatChance(int levelId)
        {
            if (levelId < 8 || levelId > Profile.MaxLevel || IsBoss(levelId)) return 0;
            return 1.0 / 12.0;
        }

        /// <summary>A lost level still pays for the dates the kid caught.</summary>
        public static int RecordLoss(Profile p, int dates)
        {
            int coins = Scoring.CoinsForDates(dates);
            p.plays++;
            p.dates += dates;
            p.coins += coins;
            return coins;
        }

        public static void Apply(Profile p, Reward r)
        {
            switch (r.kind)
            {
                case RewardKind.Coins: p.coins += r.amount; break;
                case RewardKind.Item: p.items[r.index] += r.amount; break;
                case RewardKind.Special: if (IsSpecial((Gear)r.index)) p.specials[SpecialIndex((Gear)r.index)] += r.amount; break;
                default: p.boosts[r.index] += r.amount; break;
            }
        }

        // ------------------------------------------------------------------ spending

        public static bool Spend(Profile p, int coins)
        {
            if (coins < 0 || p.coins < coins) return false;
            p.coins -= coins;
            return true;
        }

        public static bool Buy(Profile p, Item i) { if (!Spend(p, Price(i))) return false; p.items[(int)i]++; return true; }
        public static bool Buy(Profile p, Boost b) { if (!Spend(p, Price(b))) return false; p.boosts[(int)b]++; return true; }

        public static bool Buy(Profile p, Look look)
        {
            if (p.Owns(look)) return true;
            if (!Spend(p, look.price)) return false;
            p.owned.Add(look.id);
            return true;
        }

        /// <summary>
        /// Try a piece in a level before buying it (update 1.7, "try before buy"): it is worn (or played with) for the next
        /// level, then EndTrial puts the player's own piece back and the game offers it. False if it is owned already.
        /// </summary>
        public static bool StartTrial(Profile p, Look look)
        {
            if (look == null || p.Owns(look)) return false;
            if (!string.IsNullOrEmpty(p.trialLook)) EndTrial(p);
            p.trialLook = look.id;
            p.trialPrev = p.Equipped(look.shelf);
            p.trialWeapon = p.weapon;
            p.Equip(look);
            return true;
        }

        /// <summary>The trial level is over: his own piece goes back on. Gives the piece tried (null if there was none).</summary>
        public static Look EndTrial(Profile p)
        {
            if (string.IsNullOrEmpty(p.trialLook)) return null;
            var tried = Looks.Find(p.trialLook);
            var prev = Looks.Find(p.trialPrev);
            p.trialLook = p.trialPrev = "";
            if (tried != null && p.Owns(tried)) return tried;           // bought during the trial: keep it on
            if (prev != null) p.Equip(prev);
            else if (tried != null && tried.shelf == Shelf.Bow) p.bow = "";
            p.weapon = p.trialWeapon;
            if (p.weapon == Weapon.Bow && !p.HasBow) p.weapon = Weapon.Sling;
            return tried;
        }

        /// <summary>Buy whatever pieces of an outfit are missing (all or nothing) and wear it.</summary>
        public static bool Buy(Profile p, Outfit o)
        {
            int cost = Looks.MissingPrice(p, o);
            if (!Spend(p, cost)) return false;
            foreach (var id in o.Pieces())
            {
                var look = Looks.Find(id);
                if (look != null && !p.Owns(look)) p.owned.Add(id);
                if (look != null) p.Equip(look);
            }
            return true;
        }

        public static bool UseItem(Profile p, Item i)
        {
            if (p.items[(int)i] <= 0) return false;
            p.items[(int)i]--;
            return true;
        }

        public static bool UseBoost(Profile p, Boost b)
        {
            if (p.boosts[(int)b] <= 0) return false;
            p.boosts[(int)b]--;
            return true;
        }

        // ------------------------------------------------------------------ the star chest (a date basket every 20 stars)

        public static int ChestTarget(Profile p) => (p.chests + 1) * ChestEvery;
        public static bool ChestReady(Profile p) => TotalStars(p) >= ChestTarget(p);

        /// <summary>Stars toward the next chest, as (have, need).</summary>
        public static (int have, int need) ChestMeter(Profile p) => (Math.Min(ChestEvery, TotalStars(p) - p.chests * ChestEvery), ChestEvery);

        /// <summary>What the player's next chest holds: once a special shot is open, one of them as well.</summary>
        public static List<Reward> ChestContents(Profile p) => ChestContents(p.chests, OpenSpecials(p));

        /// <summary>What the next chest holds; chests show what is inside before they open (no gamble).</summary>
        public static List<Reward> ChestContents(int chestIndex, List<Gear> openSpecials = null)
        {
            var rng = new SeededRandom(1000 + chestIndex * 31);
            var l = new List<Reward> { Reward.Coins(ChestCoins + 25 * Math.Min(chestIndex, 8)) };
            for (int k = 0; k < 2; k++)
            {
                if (rng.Chance(0.6)) l.Add(Reward.OfItem((Item)rng.Next(4)));
                else l.Add(Reward.OfBoost((Boost)rng.Next(3)));
            }
            if (openSpecials != null && openSpecials.Count > 0) l.Add(Reward.OfSpecial(openSpecials[rng.Next(openSpecials.Count)]));
            return l;
        }

        public static List<Reward> OpenChest(Profile p)
        {
            if (!ChestReady(p)) return new List<Reward>();
            var l = ChestContents(p);
            foreach (var r in l) Apply(p, r);
            p.chests++;
            return l;
        }

        // ------------------------------------------------------------------ the daily gift: pick one of nine boxes

        static readonly DateTime Epoch = new DateTime(2026, 1, 1);
        public static int DayNumber(DateTime localDate) => (int)Math.Floor((localDate.Date - Epoch).TotalDays);
        public static string DayKey(DateTime localDate) => localDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        public static bool GiftReady(Profile p, string dayKey) => p.giftDay != dayKey;

        /// <summary>The player's nine boxes today: once a special shot is open, the 75-date box holds one instead.</summary>
        public static Reward[] GiftBoxes(int dayNumber, Profile p)
        {
            var open = p == null ? null : OpenSpecials(p);
            if (open == null || open.Count == 0) return GiftBoxes(dayNumber);
            var pick = new SeededRandom(4242 + dayNumber * 17);
            return GiftBoxes(dayNumber, Reward.OfSpecial(open[pick.Next(open.Count)]));
        }

        /// <summary>The nine boxes of a day, the same for everyone that day.</summary>
        public static Reward[] GiftBoxes(int dayNumber) => GiftBoxes(dayNumber, Reward.Coins(75));

        static Reward[] GiftBoxes(int dayNumber, Reward second)
        {
            var rng = new SeededRandom(777 + dayNumber * 131);
            var boxes = new List<Reward>
            {
                Reward.Coins(50), second, Reward.Coins(100), Reward.Coins(150), Reward.Coins(250),
                Reward.OfItem((Item)rng.Next(4)), Reward.OfItem((Item)rng.Next(4), 2),
                Reward.OfBoost((Boost)rng.Next(3)), Reward.OfBoost((Boost)rng.Next(3)),
            };
            for (int i = boxes.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (boxes[i], boxes[j]) = (boxes[j], boxes[i]);
            }
            return boxes.ToArray();
        }

        public static Reward ClaimGift(Profile p, DateTime localDate, int pick)
        {
            var boxes = GiftBoxes(DayNumber(localDate), p);
            var r = boxes[Math.Max(0, Math.Min(boxes.Length - 1, pick))];
            if (!GiftReady(p, DayKey(localDate))) return Reward.Coins(0);
            Apply(p, r);
            // a gift on the day after the last one keeps the streak; the seventh day in a row pays a bonus, then it starts again
            p.giftStreak = p.giftDay == DayKey(localDate.AddDays(-1)) ? p.giftStreak % 7 + 1 : 1;
            if (p.giftStreak == 7) Apply(p, Reward.Coins(GiftStreakBonus));
            p.giftDay = DayKey(localDate);
            return r;
        }

        public const int GiftStreakBonus = 300;          // dates for the seventh daily gift in a row

        /// <summary>Days of the current streak to show (0 to 7): today's count once the gift is opened, yesterday's while it waits.</summary>
        public static int GiftStreakDays(Profile p, DateTime localDate)
        {
            if (p.giftDay == DayKey(localDate)) return p.giftStreak;
            if (p.giftDay == DayKey(localDate.AddDays(-1))) return p.giftStreak % 7;
            return 0;
        }

        // ------------------------------------------------------------------ تحدي الأسبوع: one long level a week, chased for a better score

        public const int WeeklyChallengeLevel = Chapters.FirstLength;      // opens once the first world's harvest day is beaten
        public const int WeeklyBoard = 5;                // the best five winning scores of the week are kept
        public const int WeeklyCoins = 200;

        /// <summary>Weeks start on Sunday, as in Saudi Arabia; week 0 starts on Sunday 4 January 2026.</summary>
        static readonly DateTime WeekEpoch = new DateTime(2026, 1, 4);
        public static int WeekNumber(DateTime localDate) => (int)Math.Floor((localDate.Date - WeekEpoch).TotalDays / 7.0);
        public static string WeekKey(DateTime localDate) => "w" + WeekNumber(localDate).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Days left in this week, today included (1 on Saturday).</summary>
        public static int WeekDaysLeft(DateTime localDate) => 7 - (int)(((localDate.Date - WeekEpoch).TotalDays % 7 + 7) % 7);

        public static bool WeeklyOpen(Profile p) => HighestBeaten(p) >= WeeklyChallengeLevel;

        /// <summary>A new week clears the board of scores (keeping last week's best for the card).</summary>
        public static void RollWeek(Profile p, DateTime localDate)
        {
            string key = WeekKey(localDate);
            if (p.weekKey == key) return;
            if (p.weekScores.Count > 0) p.lastWeekBest = p.weekScores[0];
            p.weekScores.Clear();
            p.weekKey = key;
        }

        public static int WeeklyBest(Profile p, DateTime localDate)
        {
            RollWeek(p, localDate);
            return p.weekScores.Count > 0 ? p.weekScores[0] : 0;
        }

        /// <summary>What a weekly win did: its place among the week's best five (0 = not in it) and the once-a-week prize.</summary>
        public struct WeeklyResult
        {
            public int rank;
            public bool newBest;
            public List<Reward> prize;      // the first win of the week: coins and a boost
        }

        /// <summary>A won weekly challenge: the score goes on the week's board, and the first win of the week pays a prize.</summary>
        public static WeeklyResult RecordWeekly(Profile p, DateTime localDate, int score)
        {
            RollWeek(p, localDate);
            var r = new WeeklyResult { prize = new List<Reward>() };
            r.newBest = p.weekScores.Count == 0 || score > p.weekScores[0];
            int at = 0;
            while (at < p.weekScores.Count && p.weekScores[at] >= score) at++;
            if (at < WeeklyBoard)
            {
                p.weekScores.Insert(at, score);
                if (p.weekScores.Count > WeeklyBoard) p.weekScores.RemoveAt(p.weekScores.Count - 1);
                r.rank = at + 1;
            }
            if (p.weeklyWinWeek != p.weekKey)
            {
                p.weeklyWinWeek = p.weekKey;
                p.weeklyWins++;
                var rng = new SeededRandom(9000 + WeekNumber(localDate));
                r.prize.Add(Reward.Coins(WeeklyCoins));
                r.prize.Add(Reward.OfBoost((Boost)rng.Next(3)));
                foreach (var x in r.prize) Apply(p, x);
            }
            return r;
        }

        // ------------------------------------------------------------------ تحدي اليوم

        public static bool DailyOpen(Profile p) => HighestBeaten(p) + 1 >= DailyChallengeLevel;
        public static bool DailyDone(Profile p, string dayKey) => p.dailyDay == dayKey;

        /// <summary>Winning the daily challenge: a chest's worth of prizes, once a day.</summary>
        public static List<Reward> RecordDailyWin(Profile p, DateTime localDate)
        {
            var l = new List<Reward>();
            string key = DayKey(localDate);
            if (p.dailyDay == key) return l;
            p.dailyDay = key;
            p.dailyWins++;
            var rng = new SeededRandom(5000 + DayNumber(localDate));
            l.Add(Reward.Coins(DailyChallengeCoins));
            l.Add(Reward.OfItem((Item)rng.Next(4)));
            l.Add(Reward.OfBoost((Boost)rng.Next(3)));
            foreach (var r in l) Apply(p, r);
            return l;
        }
    }
}
