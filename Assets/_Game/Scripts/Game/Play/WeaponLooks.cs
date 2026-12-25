using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// How each نبّاطة, bow and حصى style from محل الشكل looks in play (looks only: the shot's strength is the gear's).
    /// The pictures come from Tools/weapons (designs.py draws them, game_art.py cuts the play pieces): a fork without its
    /// bands and a bow without its string, both drawn about the grip, with the bands and string drawn here between the
    /// tips; each نبّاطة has its own مخباة and each bow its own جعبة. A حصى style is a stone, an arrow in the same colours
    /// and the trail they leave.
    /// </summary>
    public static class WeaponLooks
    {
        public sealed class Kit
        {
            public string id;
            public bool bow;
            public string piece;          // the fork or the bow's limbs, pivot at the grip (fork pointing up, a bow's target to the left)
            public string worn;           // the مخباة at his hip or the جعبة on his back
            public Color line;            // the bands or the string
            public float lineWidth;       // board units
            public Vector2 tipA, tipB;    // where the bands or the string meet the piece (board units from the grip, unrotated, y up)
            public bool glow;             // the neon one: the bands glow
            public bool fan, top;         // her tools (update 1.7): المهفّة (a flap sends the حصاة) and الخذروف (a wound-up spin flings it); both bandless
            public string note = "";      // her tools: the line under them in the shop
            public string sound = "sling";   // what a shot sounds like
            public bool NoBands => fan || top;
        }

        static readonly Dictionary<string, Kit> _weapons = new Dictionary<string, Kit>();
        static readonly Dictionary<string, Ammo> _ammo = new Dictionary<string, Ammo>();
        static readonly Dictionary<string, Ammo> _ballTrails = new Dictionary<string, Ammo>();

        static WeaponLooks()
        {
            // the forks: 28 board units from prong tip to handle end, the bands meet the prongs 18.4 above the grip
            void Sling(string id, string band, float width = 2.2f, bool glow = false) =>
                _weapons[id] = new Kit
                {
                    id = id, piece = "weapons/fork_" + id, worn = "weapons/pouch_" + id.Substring(3), line = Art.Hex(band), lineWidth = width,
                    tipA = new Vector2(-6f, 18.4f), tipB = new Vector2(6f, 18.4f), glow = glow,
                };
            Sling("sl_default", "#EE5A4A");
            Sling("sl_shemagh", "#E8384F");
            Sling("sl_palm", "#3E7D3A");
            Sling("sl_melon", "#FF6F91");
            Sling("sl_sadu", "#1E1A22");
            Sling("sl_najdi", "#2F6DB5");
            Sling("sl_rose", "#D8B27A");
            Sling("sl_pearl", "#C3CBD6", 1.7f);
            Sling("sl_falcon", "#A86B3C");
            Sling("sl_neon", "#FF8FE6", 2f, true);
            Sling("sl_gold", "#7A0E1C");
            // the bows: 40 board units tall (the warrior's bow 32), the string meets the limbs at the recurved tips
            void Bow(string id, string str, float tx, float ty) =>
                _weapons[id] = new Kit
                {
                    id = id, bow = true, piece = "weapons/limbs_" + id.Substring(4), worn = "weapons/quiver_" + id.Substring(4), line = Art.Hex(str), lineWidth = 0.9f,
                    tipA = new Vector2(tx, ty), tipB = new Vector2(tx, -ty),
                };
            Bow("bow_bedouin", "#F4ECDC", 3.46f, 20f);
            Bow("bow_crescent", "#FFFFFF", 3.85f, 19.2f);
            Bow("bow_falcon", "#E6B422", 4.8f, 18.85f);
            Bow("bow_warrior", "#F4ECDC", 2.7f, 16.15f);
            // رؤيا's tools (update 1.7, Tools/roya/weapons.py): the woven palm-frond fan held up like the fork, which flaps
            // the حصاة away on a gust (her نبّاطة), and the خذروف, a spinning top she winds up and flings (her bow-slot weapon)
            _weapons["rw_fan"] = new Kit
            {
                id = "rw_fan", piece = "weapons/fork_rw_fan", worn = "weapons/pouch_roya", line = new Color(0, 0, 0, 0), lineWidth = 0f,
                tipA = new Vector2(-6f, 18.4f), tipB = new Vector2(6f, 18.4f), fan = true, sound = "fan_whoosh",
                note = "تهفّ بالمهفّة وتطيّر الحصاة مع الهوا",
            };
            // the خذروف sits in the bow slot (so the weapon button cycles مهفّة → خذروف → كورة) but is no bow: no arrows, no
            // quiver, no bow boosts. She winds its string round it and throws it; the top itself flies (ammo.top, upright,
            // with wind round its waist in BallsView) and the string stays in her hand
            _weapons["rw_top"] = new Kit
            {
                // thrown by its string (WeaponRig.TopThrow): the string is the line, and it stays in her hand
                id = "rw_top", piece = "weapons/fork_rw_top", worn = "weapons/pouch_roya", line = Art.Hex("#D9B25E"), lineWidth = 1.7f,
                tipA = new Vector2(-6f, 18.4f), tipB = new Vector2(6f, 18.4f), top = true, sound = "top_whirl",
                note = "تلفّ الخيط على الخذروف وترميه، يطير وهو يدوّر",
            };

            // the حصى: the streak behind each shot and the particles it sheds
            Add("rk_plain", "#FFFFFF99", "#FFFFFF00", P(Emit.Puff, "#E7DCC8", "#D8CCB6", 26f, 7f, 0.45f, 6f, 4f, 0f, true));
            Add("rk_sand", "#E8C68AAA", "#E8C68A00", P(Emit.Puff, "#E8C68A", "#D9B06A", 14f, 8f, 0.55f, 10f, 3f, 0f, true), P(Emit.Dot, "#A8742F", "#C9944A", 7f, 2.2f, 0.5f, 18f, -6f));
            Add("rk_mint", "#A8E6B566", "#A8E6B500", P(Emit.Leaf, "#FFFFFF", "#D8F5DC", 16f, 9f, 0.9f, 14f, -4f, 240f));
            Add("rk_rose", "#FFB3C866", "#FFB3C800", P(Emit.Petal, "#FFFFFF", "#FFE0E8", 15f, 8f, 0.9f, 12f, -6f, 200f));
            Add("rk_pearl", "#E4F6FF77", "#E4F6FF00", P(Emit.Bubble, "#FFFFFF", "#E0F4FF", 13f, 7f, 0.8f, 8f, 16f));
            Add("rk_water", "#9BDCFFCC", "#5CC2FF00", P(Emit.Drop, "#FFFFFF", "#D8F0FF", 12f, 5.5f, 0.55f, 16f, -18f, 0f), P(Emit.Bubble, "#FFFFFF", "#E6F7FF", 30f, 5f, 0.6f, 6f, 10f), 1f);
            Add("rk_ice", "#DDF4FF99", "#DDF4FF00", P(Emit.Flake, "#FFFFFF", "#E8F8FF", 14f, 7.5f, 0.9f, 10f, -5f, 160f));
            Add("rk_oud", "#9C8AB455", "#9C8AB400", P(Emit.Wisp, "#9C8AB4", "#B9AECB", 9f, 10f, 0.9f, 6f, 14f, 60f, true));
            Add("rk_suhail", "#5B7BFF99", "#5B7BFF00", P(Emit.Star, "#FFD447", "#FFFFFF", 13f, 7f, 0.7f, 10f, 0f, 120f));
            Add("rk_rainbow", "#FFFFFFFF", "#FFFFFF00", default, default, 0.95f, true);
            Add("rk_lightning", "#7FF3FFCC", "#22E1FF00", P(Emit.Bolt, "#FFFFFF", "#C8FBFF", 11f, 10f, 0.16f, 4f, 0f, 0f), P(Emit.Dot, "#7FF3FF", "#FFFFFF", 9f, 2f, 0.3f, 30f));
            Add("rk_meteor", "#FFB347DD", "#FF450000", P(Emit.Flame, "#FFFFFF", "#FFE0B0", 8f, 11f, 0.28f, 6f, 6f, 0f, true), P(Emit.Dot, "#FFB347", "#FF7A1A", 8f, 2.2f, 0.5f, 22f, 8f), 1f);

            // the football skins' trails (update 1.5, the developer's ask): chalk dust, water, sun sparkles, grass, smoke
            void Ball(string id, string trailA, string trailB, Particles p1, Particles p2 = default, float width = 0.85f) =>
                _ballTrails[id] = new Ammo { id = id, trailA = Art.Hex(trailA), trailB = Art.Hex(trailB), trailWidth = width, p1 = p1, p2 = p2 };
            Ball("ball_classic", "#FFFFFFAA", "#FFFFFF00", P(Emit.Puff, "#FFFFFF", "#EEEAE2", 13f, 7.5f, 0.5f, 7f, 3f, 0f, true), P(Emit.Dot, "#FFFFFF", "#E6E1D6", 9f, 2f, 0.4f, 20f, -4f));
            Ball("ball_blue", "#8CC4FFCC", "#4C9BFF00", P(Emit.Drop, "#FFFFFF", "#D8F0FF", 12f, 5.5f, 0.55f, 16f, -18f), P(Emit.Bubble, "#FFFFFF", "#E6F2FF", 28f, 5f, 0.6f, 6f, 10f), 1f);
            Ball("ball_yellow", "#FFE27ACC", "#FFC93C00", P(Emit.Star, "#FFE27A", "#FFFFFF", 12f, 7f, 0.6f, 12f, 0f, 160f), P(Emit.Dot, "#FFD447", "#FFF6C8", 8f, 2.2f, 0.4f, 22f, 4f));
            Ball("ball_green", "#8FE3A888", "#2FA36B00", P(Emit.Leaf, "#FFFFFF", "#D8F5DC", 14f, 8f, 0.85f, 14f, -5f, 240f));
            Ball("ball_black", "#4A455099", "#1E1A2200", P(Emit.Puff, "#5A5560", "#3A353F", 9f, 9f, 0.6f, 6f, 8f, 0f, true));
        }

        /// <summary>The trail a football skin leaves: its streak and what it sheds (looks only).</summary>
        public static Ammo BallTrail(string ballId) => ballId != null && _ballTrails.TryGetValue(ballId, out var a) ? a : _ballTrails[Looks.DefaultBall];

        public static Kit Get(string id) => id != null && _weapons.TryGetValue(id, out var w) ? w : _weapons[Looks.DefaultWeapon];

        // ------------------------------------------------------------------ the حصى and their trails

        public enum Emit { None, Puff, Dot, Flame, Drop, Bubble, Bolt, Leaf, Petal, Star, Flake, Wisp, Ring }

        /// <summary>One kind of particle a shot leaves behind it.</summary>
        public struct Particles
        {
            public Emit kind;
            public Color a, b;            // each particle takes a colour between these
            public float every;           // board units of flight between two
            public float size;            // board units across (each one 70% to 130% of this)
            public float life;            // seconds
            public float drift;           // board units a second, outwards
            public float rise;            // board units a second, up (negative falls)
            public float spin;            // degrees a second at most
            public bool grow;             // swells as it fades (smoke, dust)
        }

        public sealed class Ammo
        {
            public string id, rock, arrow, top;    // the same حصى style as a stone (نبّاطة/مهفّة), an arrow (قوس), a spinning top (خذروف)
            public Color trailA, trailB;           // the streak behind the shot, from its head to its tail
            public float trailWidth = 0.85f;       // as a share of the shot's width
            public bool rainbow;                   // the streak is a rainbow ribbon
            public Particles p1, p2;
        }


        static Particles P(Emit k, string a, string b, float every, float size, float life, float drift, float rise = 0f, float spin = 0f, bool grow = false) =>
            new Particles { kind = k, a = Art.Hex(a), b = Art.Hex(b), every = every, size = size, life = life, drift = drift, rise = rise, spin = spin, grow = grow };

        static void Add(string id, string trailA, string trailB, Particles p1, Particles p2 = default, float width = 0.85f, bool rainbow = false) =>
            _ammo[id] = new Ammo
            {
                id = id, rock = "ammo/rock_" + id.Substring(3), arrow = "ammo/arrow_" + id.Substring(3), top = "ammo/top_" + id.Substring(3),
                trailA = Art.Hex(trailA), trailB = Art.Hex(trailB), trailWidth = width, rainbow = rainbow, p1 = p1, p2 = p2,
            };

        public static Ammo GetAmmo(string id) => id != null && _ammo.TryGetValue(id, out var a) ? a : _ammo[Looks.DefaultAmmo];

        /// <summary>What a weapon shoots: a special shot keeps its own look, otherwise the حصى style picked (each weapon then
        /// draws it in its own form — stone, arrow or spinning top — at render time).</summary>
        public static Ammo AmmoFor(string weaponId, Gear gear, string ammoId)
        {
            var kit = Get(weaponId);
            return Special(gear, kit.bow) ?? GetAmmo(ammoId);
        }

        /// <summary>The sprite the حصى style takes for a weapon: an arrow for a bow, a spinning top for the خذروف, else a stone.</summary>
        public static string ShotSprite(Ammo ammo, Kit kit) => kit.bow ? ammo.arrow : kit.top ? ammo.top : ammo.rock;

        /// <summary>
        /// The ember and the rocket keep their own looks with any weapon (the look is what they do) and their own trail. The
        /// twin is only a shot that splits, so it keeps the chosen حصى, arrow or ball and its trail (null here; update 1.5).
        /// </summary>
        public static Ammo Special(Gear g, bool bow)
        {
            switch (g)
            {
                case Gear.Ember:
                    return new Ammo { id = "ember", rock = "gear/ember_rock", arrow = "gear/ember_arrow", trailA = Art.Hex("#FF8A2EDD"), trailB = Art.Hex("#FF450000"), trailWidth = 1f,
                                      p1 = P(Emit.Flame, "#FFFFFF", "#FFD0A0", 9f, 10f, 0.3f, 6f, 8f, 0f, true), p2 = P(Emit.Dot, "#FFB347", "#FF6A1A", 8f, 2.4f, 0.55f, 20f, 10f) };
                case Gear.Rocket:
                    return new Ammo { id = "rocket", rock = "gear/rocket_rock", arrow = "gear/rocket_arrow", trailA = Art.Hex("#FFD27ADD"), trailB = Art.Hex("#FF7A1A00"), trailWidth = 0.7f,
                                      p1 = P(Emit.Puff, "#E0E0E8", "#C8CAD6", 9f, 8f, 0.5f, 6f, 4f, 0f, true), p2 = P(Emit.Flame, "#FFFFFF", "#FFE0B0", 12f, 8f, 0.18f, 3f) };
                case Gear.Candy:
                    return new Ammo { id = "candy", rock = "gear/candy_rock", arrow = "gear/candy_arrow", trailA = Art.Hex("#FF8FB8BB"), trailB = Art.Hex("#FFC93C00"), trailWidth = 0.7f,
                                      p1 = P(Emit.Dot, "#FF5FA2", "#FFC93C", 9f, 2.4f, 0.5f, 18f, -6f), p2 = P(Emit.Star, "#FFFFFF", "#FFE29A", 20f, 5f, 0.5f, 8f) };
                case Gear.Henna:
                    return new Ammo { id = "henna", rock = "gear/henna_rock", arrow = "gear/henna_arrow", trailA = Art.Hex("#C0583ACC"), trailB = Art.Hex("#7A2A1400"), trailWidth = 0.75f,
                                      p1 = P(Emit.Petal, "#FFF1E0", "#F2C9A0", 16f, 6f, 0.7f, 10f, -4f, 160f) };
                case Gear.Incense:
                    return new Ammo { id = "incense", rock = "gear/incense_rock", arrow = "gear/incense_arrow", trailA = Art.Hex("#B9AECB88"), trailB = Art.Hex("#9C8AB400"), trailWidth = 0.9f,
                                      p1 = P(Emit.Wisp, "#C9BCD8", "#E6DDF0", 8f, 10f, 1.0f, 6f, 16f, 60f, true), p2 = P(Emit.Dot, "#FF8A2E", "#FFE0A0", 14f, 2f, 0.4f, 10f, 6f) };
                case Gear.Top:
                    return new Ammo { id = "top", rock = "gear/top_rock", arrow = "gear/top_arrow", trailA = Art.Hex("#FFFFFFAA"), trailB = Art.Hex("#F0C27A00"), trailWidth = 0.8f,
                                      p1 = P(Emit.Ring, "#FFFFFF", "#F0C27A", 18f, 7f, 0.4f, 4f) };
                default:
                    return null;
            }
        }

        public static string ParticleSprite(Emit k)
        {
            switch (k)
            {
                case Emit.Puff: return "trails/puff";
                case Emit.Dot: return "trails/dot";
                case Emit.Flame: return "trails/flame";
                case Emit.Drop: return "trails/drop";
                case Emit.Bubble: return "trails/bubble";
                case Emit.Bolt: return "trails/bolt";
                case Emit.Leaf: return "trails/leaf";
                case Emit.Petal: return "trails/petal";
                case Emit.Star: return "trails/star";
                case Emit.Flake: return "trails/flake";
                case Emit.Wisp: return "trails/wisp";
                case Emit.Ring: return "trails/ring";
                default: return null;
            }
        }
    }
}
