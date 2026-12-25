using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// The shelves of محل الشكل (Port Plan "Look shop"), plus ball skins ("looks for the balls, never strength"), and
    /// the السلاح page: the نبّاطات (Weapon) and the bows (Bow), each with its own مخباة or جعبة, and the حصى with their
    /// trails, which both of them shoot. Bow came last (update 1.6, when the bow became a weapon of its own).
    /// </summary>
    public enum Shelf { Thobe, Head, Glasses, Hair, Ball, Weapon, Ammo, Bow }

    /// <summary>
    /// Who the player plays as: حمودي, or his sister رؤيا (update 1.7, the developer's request of 15 November 2026). Each
    /// has a wardrobe of their own (his ثياب, شماغ and قصّات; her جلابيات, طرح and قصّات) and their own weapons (his
    /// نبّاطات and bows; her مهافات and التيلة); the glasses, balls and حصى are shared.
    /// </summary>
    public enum Hero { Hamoudi, Roya }

    public static partial class HeroPlaying
    {
        /// <summary>
        /// رؤيا is the one being played (update 1.7). Set from the profile when a level starts (PlaySession), and read
        /// wherever a line is worded for a boy: her praise is «بطلة», not «بطل», and his named lines are skipped.
        /// </summary>
        public static bool Roya;
    }

    /// <summary>One piece of the kid's look: bought once with coins earned in play, never changes the ball.</summary>
    public sealed class Look
    {
        public readonly string id;
        public readonly Shelf shelf;
        public readonly string name;      // Arabic shelf label
        public readonly int price;        // 0 = he already has it
        public readonly string color;     // main colour (thobes) or accent, as #RRGGBB
        public readonly Hero? hero;       // whose piece it is (null: either kid's, as glasses, balls and حصى)

        public Look(string id, Shelf shelf, string name, int price, string color = "#FFFFFF", Hero? hero = null)
        {
            this.id = id; this.shelf = shelf; this.name = name; this.price = price; this.color = color;
            this.hero = hero ?? (shelf == Shelf.Thobe || shelf == Shelf.Head || shelf == Shelf.Hair || shelf == Shelf.Weapon || shelf == Shelf.Bow
                                 ? Hero.Hamoudi : (Hero?)null);
        }

        public bool For(Hero h) => hero == null || hero == h;
    }

    /// <summary>A ready-made combination of pieces («لوكات جاهزة»).</summary>
    public sealed class Outfit
    {
        public readonly string id, name, thobe, head, glasses, hair;
        public readonly Hero hero;
        public Outfit(string id, string name, string thobe, string head, string glasses, string hair, Hero hero = Hero.Hamoudi)
        {
            this.id = id; this.name = name; this.thobe = thobe; this.head = head; this.glasses = glasses; this.hair = hair; this.hero = hero;
        }
        public IEnumerable<string> Pieces() { yield return thobe; yield return head; yield return glasses; yield return hair; }
    }

    /// <summary>
    /// The look catalogue with the Port Plan's starting prices (to tune against coin income).
    /// Names follow Saudi usage: ثوب, شماغ (red and white) or غترة (white), with or without عقال.
    /// </summary>
    public static class Looks
    {
        public const string DefaultThobe = "thobe_white", DefaultHead = "head_none", DefaultGlasses = "glasses_none", DefaultHair = "hair_kadash", DefaultBall = "ball_classic";
        public const string DefaultWeapon = "sl_default", DefaultAmmo = "rk_plain";

        public static readonly Look[] All =
        {
            new Look("thobe_white", Shelf.Thobe, "أبيض", 0, "#F9FAFE"),
            new Look("thobe_sukkari", Shelf.Thobe, "سكري", 300, "#F3E7CF"),
            new Look("thobe_grey", Shelf.Thobe, "رمادي", 400, "#B9BFCB"),
            new Look("thobe_navy", Shelf.Thobe, "كحلي", 400, "#3A4A78"),
            new Look("thobe_brown", Shelf.Thobe, "بني", 400, "#9C7552"),
            new Look("thobe_green", Shelf.Thobe, "أخضر", 500, "#2FA36B"),

            new Look("head_none", Shelf.Head, "بدون", 0),
            new Look("head_taqiya", Shelf.Head, "طاقية", 0, "#FFFFFF"),
            new Look("head_shmagh", Shelf.Head, "شماغ", 500, "#E8384F"),
            new Look("head_ghutra", Shelf.Head, "غترة", 500, "#FFFFFF"),
            new Look("head_shmagh_iqal", Shelf.Head, "شماغ وعقال", 800, "#E8384F"),
            new Look("head_ghutra_iqal", Shelf.Head, "غترة وعقال", 800, "#FFFFFF"),

            new Look("glasses_none", Shelf.Glasses, "بدون", 0),
            new Look("glasses_round", Shelf.Glasses, "مدوّرة", 250, "#3C3D55"),
            new Look("glasses_sun", Shelf.Glasses, "شمسية", 350, "#1E1A22"),
            new Look("glasses_color", Shelf.Glasses, "ملوّنة", 350, "#2FBFA0"),
            new Look("glasses_stars", Shelf.Glasses, "نجوم", 450, "#FFC233"),

            new Look("hair_kadash", Shelf.Hair, "كدش", 0, "#1E1A22"),
            new Look("hair_naem", Shelf.Hair, "ناعم", 200, "#1E1A22"),
            new Look("hair_spiky", Shelf.Hair, "سبايكي", 200, "#1E1A22"),
            new Look("hair_marines", Shelf.Hair, "مارينز", 200, "#1E1A22"),
            new Look("hair_combed", Shelf.Hair, "مسرّح", 250, "#1E1A22"),
            new Look("hair_captain", Shelf.Hair, "كابتن", 300, "#1E1A22"),

            // رؤيا (update 1.7): her جلابيات, haircuts and head pieces (Tools/roya), priced like his
            new Look("rdress_pink", Shelf.Thobe, "وردي", 0, "#E2457F", Hero.Roya),
            new Look("rdress_purple", Shelf.Thobe, "بنفسجي", 400, "#6A3FB5", Hero.Roya),
            new Look("rdress_teal", Shelf.Thobe, "فيروزي", 400, "#17A398", Hero.Roya),
            new Look("rdress_yellow", Shelf.Thobe, "ليموني", 400, "#FFC93C", Hero.Roya),
            new Look("rdress_sadu", Shelf.Thobe, "سدو", 500, "#F4E6CC", Hero.Roya),
            new Look("rdress_green", Shelf.Thobe, "أخضر", 500, "#1C8C4E", Hero.Roya),

            new Look("rhead_none", Shelf.Head, "بدون", 0, "#FFFFFF", Hero.Roya),
            new Look("rhead_band", Shelf.Head, "طوق", 0, "#FF5FA2", Hero.Roya),
            new Look("rhead_flowers", Shelf.Head, "ورد", 250, "#FF8FB8", Hero.Roya),
            new Look("rhead_garangao", Shelf.Head, "طاقية القرقيعان", 500, "#D63A5A", Hero.Roya),
            new Look("rhead_shayla", Shelf.Head, "شيلة وردية", 500, "#F7B6CF", Hero.Roya),
            new Look("rhead_shayla_white", Shelf.Head, "شيلة بيضاء", 500, "#FFFFFF", Hero.Roya),
            new Look("rhead_bukhnaq", Shelf.Head, "بخنق", 800, "#221D27", Hero.Roya),

            new Look("rhair_braids", Shelf.Hair, "ضفيرتين", 0, "#2B1B17", Hero.Roya),
            new Look("rhair_ponytail", Shelf.Hair, "ذيل حصان", 200, "#2B1B17", Hero.Roya),
            new Look("rhair_bun", Shelf.Hair, "كعكة", 200, "#2B1B17", Hero.Roya),
            new Look("rhair_long", Shelf.Hair, "مفتوح", 250, "#2B1B17", Hero.Roya),
            new Look("rhair_side_braid", Shelf.Hair, "ضفيرة جنب", 250, "#2B1B17", Hero.Roya),
            new Look("rhair_curly", Shelf.Hair, "كيرلي", 300, "#2B1B17", Hero.Roya),

            new Look("ball_classic", Shelf.Ball, "الكلاسيكية", 0, "#FFFFFF"),
            new Look("ball_blue", Shelf.Ball, "زرقاء", 250, "#3B82F6"),
            new Look("ball_yellow", Shelf.Ball, "صفراء", 250, "#FFC93C"),
            new Look("ball_green", Shelf.Ball, "خضراء", 250, "#2FA36B"),
            new Look("ball_black", Shelf.Ball, "سوداء", 300, "#1E1A22"),

            // the نبّاطات, each with its own مخباة at his hip where the حصى come back to
            new Look("sl_default", Shelf.Weapon, "نبّاطة الحارة", 0, "#BE7C40"),
            new Look("sl_shemagh", Shelf.Weapon, "الشماغ", 300, "#E8384F"),
            new Look("sl_palm", Shelf.Weapon, "جريد النخل", 350, "#C9963F"),
            new Look("sl_melon", Shelf.Weapon, "البطيخة", 400, "#2E7D32"),
            new Look("sl_sadu", Shelf.Weapon, "السدو", 500, "#B3262E"),
            new Look("sl_najdi", Shelf.Weapon, "الباب النجدي", 600, "#2F6DB5"),
            new Look("sl_rose", Shelf.Weapon, "وردة الصحراء", 700, "#D99A7E"),
            new Look("sl_pearl", Shelf.Weapon, "اللؤلؤ", 800, "#6B4423"),
            new Look("sl_falcon", Shelf.Weapon, "الصقر", 1000, "#C08A55"),
            new Look("sl_neon", Shelf.Weapon, "النيون", 1000, "#FF3FD1"),
            new Look("sl_gold", Shelf.Weapon, "الذهب", 1500, "#D4A21C"),
            // her main weapon (update 1.7): the woven palm-frond fan, her counterpart to his نبّاطة — a flap sends the حصاة on a gust
            new Look("rw_fan", Shelf.Weapon, "المهفّة", 0, "#C9963F", Hero.Roya),
            // the bows, a weapon of their own and the dearest things in the shop: their own draw and release, and a جعبة on his
            // back the arrows fly back into (none is free: the bow joins the level card's weapon button once one is bought)
            new Look("bow_bedouin", Shelf.Bow, "قوس البدو", 1800, "#A2652F"),
            new Look("bow_crescent", Shelf.Bow, "قوس الهلال", 2200, "#C0C8D8"),
            new Look("bow_falcon", Shelf.Bow, "قوس الصقر", 2600, "#C08A55"),
            new Look("bow_warrior", Shelf.Bow, "قوس المحارب", 3500, "#1C1C24"),
            // رؤيا's bow-slot weapon: the خذروف (spinning top), her counterpart to his bow — wound up and flung, flinging the حصاة as a spinning top
            new Look("rw_top", Shelf.Bow, "الخذروف", 900, "#C8923F", Hero.Roya),

            // the حصى and the trail each leaves behind it (with a bow, the arrows take the same colours and trail)
            new Look("rk_plain", Shelf.Ammo, "حصاة", 0, "#B09E84"),
            new Look("rk_sand", Shelf.Ammo, "عجاج", 200, "#C98F45"),
            new Look("rk_mint", Shelf.Ammo, "نعناع", 250, "#3DBE6C"),
            new Look("rk_rose", Shelf.Ammo, "ورد الطائف", 300, "#F06A8F"),
            new Look("rk_pearl", Shelf.Ammo, "لؤلؤة", 300, "#E4DAF0"),
            new Look("rk_water", Shelf.Ammo, "موجة", 350, "#3FA9F5"),
            new Look("rk_ice", Shelf.Ammo, "ثلج", 350, "#9BDCFF"),
            new Look("rk_oud", Shelf.Ammo, "بخور", 400, "#7E6E96"),
            new Look("rk_suhail", Shelf.Ammo, "سهيل", 450, "#33458A"),
            new Look("rk_rainbow", Shelf.Ammo, "قوس قزح", 500, "#B04CD8"),
            new Look("rk_lightning", Shelf.Ammo, "برق", 600, "#22E1FF"),
            new Look("rk_meteor", Shelf.Ammo, "شهاب", 700, "#FF7A1A"),
        };

        public static readonly Outfit[] Outfits =
        {
            new Outfit("school", "يوم المدرسة", "thobe_white", "head_none", "glasses_round", "hair_combed"),
            new Outfit("eid", "العيد", "thobe_white", "head_shmagh_iqal", "glasses_none", "hair_kadash"),
            new Outfit("winter", "الشتاء", "thobe_brown", "head_ghutra", "glasses_none", "hair_kadash"),
            new Outfit("kashta", "الكشتة", "thobe_grey", "head_none", "glasses_sun", "hair_marines"),
            new Outfit("captain", "كابتن الحارة", "thobe_navy", "head_none", "glasses_color", "hair_spiky"),
            new Outfit("national", "اليوم الوطني", "thobe_green", "head_ghutra", "glasses_none", "hair_kadash"),
            new Outfit("r_school", "يوم المدرسة", "rdress_teal", "rhead_band", "glasses_round", "rhair_ponytail", Hero.Roya),
            new Outfit("r_eid", "العيد", "rdress_pink", "rhead_flowers", "glasses_none", "rhair_long", Hero.Roya),
            new Outfit("r_garangao", "القرقيعان", "rdress_purple", "rhead_garangao", "glasses_none", "rhair_braids", Hero.Roya),
            new Outfit("r_kashta", "الكشتة", "rdress_sadu", "rhead_none", "glasses_sun", "rhair_side_braid", Hero.Roya),
            new Outfit("r_captain", "كابتن الحارة", "rdress_yellow", "rhead_none", "glasses_color", "rhair_bun", Hero.Roya),
            new Outfit("r_national", "اليوم الوطني", "rdress_green", "rhead_shayla_white", "glasses_none", "rhair_braids", Hero.Roya),
        };

        public static readonly string[] ShelfNames = { "ثياب", "شماغ", "نظارات", "قصّات", "كور", "نبّاطات", "حصى", "أقواس" };
        /// <summary>Her shelves' names where they differ from his.</summary>
        public static readonly string[] ShelfNamesRoya = { "جلابيات", "طرحة", "نظارات", "قصّات", "كور", "مهفّات", "حصى", "خذاريف" };
        public static string ShelfName(Shelf s, Hero h) => (h == Hero.Roya ? ShelfNamesRoya : ShelfNames)[(int)s];

        public const string RoyaDress = "rdress_pink", RoyaHead = "rhead_band", RoyaHair = "rhair_braids", RoyaWeapon = "rw_fan";
        public static bool IsRoya(string lookId) => lookId != null && (lookId.StartsWith("rdress_") || lookId.StartsWith("rhead_") || lookId.StartsWith("rhair_") || lookId.StartsWith("rw_"));

        /// <summary>A bow, not a نبّاطة: arrows and a جعبة instead of حصى and a مخباة.</summary>
        public static bool IsBow(string weaponId) => weaponId != null && weaponId.StartsWith("bow_");

        /// <summary>The نبّاطات and the bows: the shelves of things he shoots حصى or arrows with.</summary>
        public static bool IsWeaponShelf(Shelf s) => s == Shelf.Weapon || s == Shelf.Bow;

        /// <summary>The picture of a نبّاطة or bow as a whole (shop tiles, the level card).</summary>
        public static string WeaponIcon(string weaponId)
        {
            var look = Find(weaponId);
            return "weapons/" + (look != null && IsWeaponShelf(look.shelf) ? weaponId : DefaultWeapon);
        }

        static Dictionary<string, Look> _byId;

        public static Look Find(string id)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, Look>();
                foreach (var l in All) _byId[l.id] = l;
            }
            return id != null && _byId.TryGetValue(id, out var look) ? look : null;
        }

        /// <summary>The free piece of a shelf; the bows have none, so "" (no bow yet).</summary>
        public static string Default(Shelf s)
        {
            switch (s)
            {
                case Shelf.Thobe: return DefaultThobe;
                case Shelf.Head: return DefaultHead;
                case Shelf.Glasses: return DefaultGlasses;
                case Shelf.Ball: return DefaultBall;
                case Shelf.Weapon: return DefaultWeapon;
                case Shelf.Ammo: return DefaultAmmo;
                case Shelf.Bow: return "";
                default: return DefaultHair;
            }
        }

        /// <summary>The free piece of a shelf for one kid (her wardrobe starts in the pink جلابية, braids and the طوق).</summary>
        public static string Default(Shelf s, Hero h)
        {
            if (h == Hero.Hamoudi) return Default(s);
            switch (s)
            {
                case Shelf.Thobe: return RoyaDress;
                case Shelf.Head: return RoyaHead;
                case Shelf.Hair: return RoyaHair;
                case Shelf.Weapon: return RoyaWeapon;
                default: return Default(s);
            }
        }

        /// <summary>A shelf's pieces: his (Hero.Hamoudi) unless a kid is given; the shared ones are on both.</summary>
        public static List<Look> OnShelf(Shelf s, Hero h = Hero.Hamoudi)
        {
            var l = new List<Look>();
            foreach (var x in All) if (x.shelf == s && x.For(h)) l.Add(x);
            return l;
        }

        public static List<Outfit> OutfitsFor(Hero h)
        {
            var l = new List<Outfit>();
            foreach (var o in Outfits) if (o.hero == h) l.Add(o);
            return l;
        }

        /// <summary>Coins still needed to own every piece of an outfit.</summary>
        public static int MissingPrice(Profile p, Outfit o)
        {
            int sum = 0;
            foreach (var id in o.Pieces())
            {
                var look = Find(id);
                if (look != null && !p.Owns(look)) sum += look.price;
            }
            return sum;
        }

        /// <summary>Haircuts show only without a شماغ or غترة (a couple of curls peek out under one).</summary>
        /// <summary>
        /// The haircut to draw: a طاقية sits on the hair, so under it he always shows the short cut (the longer ones poked
        /// out all round it). Only the picture changes: the cut he owns and picked stays his, and comes back with the cap off.
        /// </summary>
        public static string HairDrawn(string headId, string hairId) => headId == "head_taqiya" ? "hair_marines" : (hairId ?? DefaultHair);

        public static bool HairShows(string headId) => headId == "head_none" || headId == "head_taqiya" || RoyaHairShows(headId);

        /// <summary>Her hair shows under everything but a شيلة or the بخنق, which cover it.</summary>
        public static bool RoyaHairShows(string headId) => headId != null && headId.StartsWith("rhead_") && !headId.StartsWith("rhead_shayla") && headId != "rhead_bukhnaq";
    }
}
