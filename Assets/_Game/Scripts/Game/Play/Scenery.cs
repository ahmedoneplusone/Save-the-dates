using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.UI;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Alhaq.Game.Play
{
    /// <summary>The time of day (or season) a level is played in.</summary>
    public enum Theme { Day, Asr, Night, Winter, Summer }

    /// <summary>
    /// Everything behind and around the board, from the play concept's layers: sky, far village, ground and the two big
    /// palms whose fronds carry the date rows. Every level has a time of day (day, عصر, night, winter or summer) with its
    /// own sky, light, props and townsfolk, and the town is alive: cats stroll the wall and greet each other, sparrows hop
    /// and fly off, the goat grazes, the coffee seller sips, the bike kid rides by, birds and a falcon cross the sky.
    /// Fronds follow the rows down; on harvest day two farmers climb the palms and net the bunches (Climber); فزعة brings
    /// grandpa and أم سعد.
    /// </summary>
    public sealed class Scenery
    {
        readonly GameRules _r;
        readonly Transform _root, _palms;
        readonly SpriteRenderer _sky, _far, _ground, _trunkL, _trunkR, _crownL, _crownR, _wash, _skyFill, _sandFill;
        readonly List<Frond> _fronds = new List<Frond>();
        readonly List<GameObject> _props = new List<GameObject>();
        readonly List<Func<float, bool>> _life = new List<Func<float, bool>>();   // everything that moves on its own
        SpriteRenderer _grandpa, _umSaad;
        Climber _climberL, _climberR;                     // harvest day: the farmers on the two palms
        const float ClimberLHip = 470f, ClimberRHip = 430f;   // where they work when no bunch hangs low on their side
        float _t, _shakeT = -1f, _helpT = -1f, _helpOutT = -1f, _sway = 0.8f;
        bool _boss;
        Color _palmTint = Color.white, _actorTint = Color.white;

        public Theme Theme { get; private set; }
        public string AmbienceClip { get; private set; } = "amb_day";

        sealed class Frond
        {
            public SpriteRenderer sr;
            public int row;
            public bool right;
            public float fromY, toY, t = 1f, fade = 1f;
            public bool dying;
        }

        static readonly Color[] SkyTint =
        {
            Color.white,                                 // الحارة: the concept as drawn
            new Color(0.93f, 1f, 0.93f),                 // مزرعة النخل: a greener noon
            new Color(1f, 0.95f, 0.88f),                 // سوق التمور: warm market light
            new Color(0.88f, 0.98f, 1f),                 // الواحة: cool water air
            new Color(1f, 0.86f, 0.74f),                 // العلا: rock-orange light
        };

        struct Look { public string sky, amb; public Color far, ground, palms, actors, skyFill, wash; }

        static Look LookOf(Theme t)
        {
            switch (t)
            {
                case Theme.Asr:
                    return new Look { sky = "play/sky_asr", amb = "amb_asr", far = new Color(1f, 0.82f, 0.68f), ground = new Color(1f, 0.86f, 0.74f),
                                      palms = new Color(1f, 0.88f, 0.78f), actors = new Color(1f, 0.9f, 0.82f), skyFill = Art.Hex("#42589A"), wash = Art.Hex("#F3CFA6") };
                case Theme.Night:
                    return new Look { sky = "play/sky_night", amb = "amb_night", far = new Color(0.42f, 0.47f, 0.68f), ground = new Color(0.5f, 0.53f, 0.72f),
                                      palms = new Color(0.55f, 0.6f, 0.78f), actors = new Color(0.62f, 0.66f, 0.84f), skyFill = Art.Hex("#08102A"), wash = Art.Hex("#3A4062") };
                case Theme.Winter:
                    return new Look { sky = "play/sky_winter", amb = "amb_winter", far = new Color(0.86f, 0.9f, 0.95f), ground = new Color(0.9f, 0.92f, 0.96f),
                                      palms = new Color(0.88f, 0.92f, 0.95f), actors = new Color(0.93f, 0.95f, 0.98f), skyFill = Art.Hex("#7690A8"), wash = Art.Hex("#E2E2DE") };
                case Theme.Summer:
                    return new Look { sky = "play/sky_summer", amb = "amb_summer", far = new Color(1f, 0.98f, 0.92f), ground = new Color(1f, 0.97f, 0.9f),
                                      palms = Color.white, actors = Color.white, skyFill = Art.Hex("#0C74D6"), wash = Art.Hex("#F8E4BE") };
                default:
                    return new Look { sky = "play/bg_sky", amb = "amb_day", far = Color.white, ground = Color.white,
                                      palms = Color.white, actors = Color.white, skyFill = Art.Hex("#45A4E6"), wash = Art.Hex("#F6E1BD") };
            }
        }

        /// <summary>
        /// The time of day for a level. It changes every 3 levels so night comes early (level 7) and every region shows
        /// each time twice: day, عصر, night, then winter (نجد, القصيم, العلا) or summer (the two Al-Ahsa regions),
        /// twice over, and the boss level is day. تحدي اليوم rotates.
        /// </summary>
        public static Theme ThemeFor(LevelData level)
        {
            if (level == null || level.id <= 0) return Theme.Day;
            if (level.id > Profile.MaxLevel) return (Theme)(level.id % 5);
            return ThemeForId(level.id);
        }

        public static Theme ThemeForId(int id)
        {
            switch (Regions.TimeSlot(id))
            {
                case 0: return Theme.Day;
                case 1: return Theme.Asr;
                case 2: return Theme.Night;
                default: return Regions.IsGreen(Chapters.Of(id)) ? Theme.Summer : Theme.Winter;
            }
        }

        public Scenery(Transform parent, GameRules r)
        {
            _r = r;
            _root = new GameObject("Scenery").transform;
            _root.SetParent(parent, false);
            // fills for screens taller or wider than the 390 x 844 frame
            _skyFill = Backdrop.Box(_root, "Sky fill", -400, -800, 1190, 900, Art.Hex("#45A4E6"), -112);
            _sandFill = Backdrop.Box(_root, "Sand fill", -400, 700, 1190, 900, Art.Hex("#F2C98E"), -111);
            _wash = Backdrop.Box(_root, "Side wash", -400, -800, 1190, 2500, Art.Hex("#F6E1BD"), -113);
            _sky = Layer("Sky", "play/bg_sky", -100);
            _far = Layer("Far", "play/bg_far", -96);
            _ground = Layer("Ground", "play/bg_ground", -92);
            _palms = new GameObject("Palms").transform;
            _palms.SetParent(_root, false);
            _trunkL = Layer("Trunk L", "play/bg_palms_left_trunk", -80, _palms);
            _trunkR = Layer("Trunk R", "play/bg_palms_right_trunk", -80, _palms);
            _crownL = Layer("Crown L", "play/bg_palms_left_crown", 6, _palms);
            _crownR = Layer("Crown R", "play/bg_palms_right_crown", 6, _palms);
        }

        SpriteRenderer Layer(string name, string sprite, int order, Transform parent = null)
        {
            var sr = Art.SpriteObj(name, parent ?? _root, Sprites.Get(sprite), Color.white, order);
            sr.transform.localPosition = BoardSpace.ToWorld(195, 422, 0.5f);
            return sr;
        }

        /// <summary>Set the world for a level; theme picks a replay's time of day (null = the level's own).</summary>
        public void Build(LevelData level, Theme? theme = null)
        {
            foreach (var f in _fronds) Object.Destroy(f.sr.gameObject);
            _fronds.Clear();
            foreach (var p in _props) Object.Destroy(p);
            _props.Clear();
            _life.Clear();
            _climberL?.Destroy();
            _climberR?.Destroy();
            _climberL = _climberR = null;
            _grandpa = _umSaad = null;
            _helpT = _helpOutT = -1f;
            int w = Regions.Look(level.world);          // the art set this region is drawn with (Regions)
            _boss = level.boss;
            Theme = theme ?? ThemeFor(level);
            var look = LookOf(Theme);
            AmbienceClip = look.amb;
            var sky = Sprites.Get(look.sky);
            _sky.sprite = sky != null ? sky : Sprites.Get("play/bg_sky");
            Color tint = Theme == Theme.Day ? SkyTint[w - 1] : Color.white;
            _sky.color = tint;
            _far.color = look.far * Color.Lerp(Color.white, tint, 0.7f);
            _ground.color = look.ground;
            _palmTint = look.palms;
            foreach (var p in new[] { _trunkL, _trunkR, _crownL, _crownR }) p.color = _palmTint;
            _actorTint = look.actors;
            Lit.Set(Theme);
            _skyFill.color = look.skyFill * tint;
            _sandFill.color = Art.Hex("#F2C98E") * look.ground;
            _wash.color = look.wash;
            _sway = Theme == Theme.Winter ? 2.4f : 0.8f;
            _palms.localRotation = Quaternion.identity;
            // the palms stand a few units further out, clear of the first and last columns (not where men climb them: their
            // hands and ropes are fitted to the trunks)
            float apart = _boss && Bosses.MoveFor(level.id) == BossMove.Harvest ? 0f : 5f;
            _trunkL.transform.localPosition = _crownL.transform.localPosition = BoardSpace.ToWorld(195f - apart, 422, 0.5f);
            _trunkR.transform.localPosition = _crownR.transform.localPosition = BoardSpace.ToWorld(195f + apart, 422, 0.5f);

            BuildSky(w, level.id);
            BuildTown(w, level.id);
            if (w == 2 || w == 4)
            {
                Prop("town/palm_mid_1", 70, 600, 0.45f, -93).color = look.far;
                Prop("town/palm_mid_2", 320, 604, 0.42f, -93).color = look.far;
            }
            if (w == 3)
            {
                Prop("town/date_mat", 140, 668, 0.9f, -91).color = _actorTint;
                Prop("town/date_cluster_red", 300, 640, 0.35f, -91).color = _actorTint;
            }
            if (_boss && Bosses.MoveFor(level.id) == BossMove.Harvest)
            {
                // they come in climbing from lower down the trunks
                _climberL = new Climber(_root, false, "a", ClimberLHip + 5f * Climber.Step, ClimberLHip);
                _climberR = new Climber(_root, true, "b", ClimberRHip + 6f * Climber.Step, ClimberRHip);
                _climberL.Tint(_actorTint);
                _climberR.Tint(_actorTint);
            }
            BuildSeason(Seasons.Now);
            BuildWeather(level.id);
        }

        // ------------------------------------------------------------------ weather (update 1.7)

        /// <summary>
        /// The air: on a windy level (Weather) sand streaks and grains blow across, a sandy haze hangs over the town and the
        /// palms lean into the wind; otherwise the time of day brings its own light particles: golden dust in the عصر light,
        /// shimmering motes on a summer noon, a drifting feather or palm fibre by day. Rain and fireflies were already there.
        /// </summary>
        void BuildWeather(int levelId)
        {
            var w = Weather.For(levelId);
            if (w != WeatherKind.Calm)
            {
                float dir = w == WeatherKind.WindRight ? 1f : -1f;
                Wind = dir;
                _sway = 3.2f;
                var haze = Art.SpriteObj("Sand haze", _root, Art.Pill(420f, 760f), new Color(0.93f, 0.78f, 0.52f, 0.13f), -84);
                _props.Add(haze.gameObject);
                Put(haze, 195f, 400f, 0.28f);
                var streak = Art.Pill(26f, 1.6f);
                for (int i = 0; i < 26; i++)
                {
                    var s = Art.SpriteObj("Sand streak", _root, streak, new Color(0.96f, 0.84f, 0.6f, 0.45f), -83);
                    _props.Add(s.gameObject);
                    float x = Random.Range(-40f, 430f), y = Random.Range(60f, 700f), v = Random.Range(260f, 420f), ph = Random.value * 6f;
                    Live(dt =>
                    {
                        x += dir * v * dt;
                        if (dir > 0 && x > 440f || dir < 0 && x < -50f) { x = dir > 0 ? -40f : 430f; y = Random.Range(60f, 700f); }
                        Put(s, x, y + Mathf.Sin(Time.time * 2f + ph) * 6f, 0.27f);
                        return true;
                    });
                }
                Grains(34, dir, new Color(0.88f, 0.7f, 0.42f, 0.8f), 1.6f, 300f);
                return;
            }
            Wind = 0f;
            switch (Theme)
            {
                case Theme.Asr: Motes(16, new Color(1f, 0.86f, 0.55f, 0.7f), 2.2f); break;
                case Theme.Summer: Motes(12, new Color(1f, 1f, 0.9f, 0.55f), 1.8f); break;
                case Theme.Day: if (levelId % 2 == 0) Drifters(3); break;
            }
        }

        /// <summary>The wind's side on this level: +1 toward the right, -1 the left, 0 calm (the HUD shows it).</summary>
        public float Wind { get; private set; }

        /// <summary>Sand grains blown along, low and quick, bouncing a little.</summary>
        void Grains(int n, float dir, Color c, float size, float speed)
        {
            var dot = Art.SoftDisc();
            for (int i = 0; i < n; i++)
            {
                var g = Art.SpriteObj("Grain", _root, dot, c, -82);
                float k = size * Random.Range(0.6f, 1.2f) / 32f;
                g.transform.localScale = new Vector3(k, k, 1);
                _props.Add(g.gameObject);
                float x = Random.Range(-20f, 410f), y = Random.Range(380f, 700f), v = speed * Random.Range(0.7f, 1.3f), ph = Random.value * 9f;
                Live(dt =>
                {
                    x += dir * v * dt;
                    if (dir > 0 && x > 420f || dir < 0 && x < -30f) { x = dir > 0 ? -20f : 410f; y = Random.Range(380f, 700f); }
                    Put(g, x, y - Mathf.Abs(Mathf.Sin(Time.time * 5f + ph)) * 10f, 0.26f);
                    return true;
                });
            }
        }

        /// <summary>Soft glowing motes drifting slowly in the light.</summary>
        void Motes(int n, Color c, float size)
        {
            var dot = Art.SoftDisc();
            for (int i = 0; i < n; i++)
            {
                var m = Art.SpriteObj("Mote", _root, dot, c, -82);
                float k = size * Random.Range(0.7f, 1.4f) / 32f * 3f;
                m.transform.localScale = new Vector3(k, k, 1);
                _props.Add(m.gameObject);
                float x0 = Random.Range(10f, 380f), y0 = Random.Range(120f, 640f), ph = Random.value * 20f, sp = Random.Range(0.15f, 0.35f);
                Live(dt =>
                {
                    float t = Time.time * sp + ph;
                    Put(m, x0 + Mathf.Sin(t) * 24f, y0 + Mathf.Sin(t * 0.7f + 1f) * 30f - (t % 10f) * 3f, 0.26f);
                    var col = c; col.a = c.a * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 1.7f)));
                    m.color = col;
                    return true;
                });
            }
        }

        /// <summary>A feather or a wisp of palm fibre drifting down, swinging, now and then.</summary>
        void Drifters(int n)
        {
            var wisp = Art.Pill(10f, 2.4f);
            for (int i = 0; i < n; i++)
            {
                var d = Art.SpriteObj("Drifter", _root, wisp, new Color(0.96f, 0.93f, 0.85f, 0.85f), -82);
                _props.Add(d.gameObject);
                float x = Random.Range(20f, 370f), y = Random.Range(-200f, 300f), ph = Random.value * 6f;
                Live(dt =>
                {
                    y += 26f * dt;
                    float sw = Mathf.Sin(Time.time * 1.4f + ph);
                    if (y > 720f) { y = Random.Range(-260f, -40f); x = Random.Range(20f, 370f); }
                    Put(d, x + sw * 22f, y, 0.27f);
                    d.transform.localRotation = Quaternion.Euler(0, 0, sw * 40f);
                    return true;
                });
            }
        }

        // ------------------------------------------------------------------ seasons: رمضان, the Eids, اليوم الوطني, يوم التأسيس

        /// <summary>
        /// A rope strung across the alley between the two palm trunks, over the village wall like a street decoration
        /// (behind the dates when they come that low): فوانيس and a crescent in Ramadan, green-and-white pennants on National
        /// Day and Founding Day, bright pennants for the Eids. Everything sways in the breeze.
        /// </summary>
        void BuildSeason(Season s)
        {
            if (s == Season.None) return;
            const float x0 = 18f, x1 = 372f, y0 = 546f, sag = 20f;
            Vector2 RopeAt(float k) => new Vector2(Mathf.Lerp(x0, x1, k), y0 + sag * 4f * k * (1f - k));
            const int pieces = 18;
            var ink = new Color(0.4f, 0.28f, 0.2f) * _actorTint;
            for (int i = 0; i < pieces; i++) Segment(RopeAt(i / (float)pieces), RopeAt((i + 1) / (float)pieces), 1.6f, ink, 4, _root);
            bool night = Theme == Theme.Night;
            if (s == Season.Ramadan)
            {
                for (int i = 0; i < 5; i++)
                {
                    float k = 0.1f + 0.2f * i;
                    if (i == 2) Hang(RopeAt(k), "town/moon", 20f, 12f, i, false, night);       // the crescent in the middle
                    else Hang(RopeAt(k), "town/lantern", 17f, 10f + 12f * (i % 2), i, true, night);
                }
                return;
            }
            bool green = Seasons.Green(s);
            Color[] eid = { new Color(0.94f, 0.3f, 0.36f), new Color(1f, 0.79f, 0.24f), new Color(0.18f, 0.72f, 0.6f), new Color(0.4f, 0.55f, 0.95f) };
            var flag = Sprites.Get("town/pennant");
            if (flag == null) return;
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f) / n;
                Vector2 p = RopeAt(k), q = RopeAt(k + 0.01f);
                Color c = green ? (i % 2 == 0 ? new Color(0f, 0.6f, 0.33f) : Color.white) : eid[i % eid.Length];
                var sr = Art.SpriteObj("Pennant", _root, flag, c * _actorTint, 5);
                float sc = 13f / Mathf.Max(0.01f, Sprites.Size(flag).x);
                sr.transform.localScale = new Vector3(sc, sc, 1);
                Put(sr, p.x, p.y, 0.42f);
                float baseRot = -Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg, phase = i * 0.9f;
                _props.Add(sr.gameObject);
                Live(dt => { sr.transform.localRotation = Quaternion.Euler(0, 0, baseRot + Mathf.Sin(_t * 1.6f + phase) * 5f * _sway); return true; });
            }
        }

        /// <summary>A thin straight piece between two board points (rope, string).</summary>
        SpriteRenderer Segment(Vector2 a, Vector2 b, float width, Color c, int order, Transform parent)
        {
            var sr = Art.SpriteObj("Rope", parent, Art.Rect(), c, order);
            Vector2 m = (a + b) / 2f, d = b - a;
            sr.transform.localPosition = BoardSpace.ToWorld(m.x, m.y, 0.42f);
            sr.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3((d.magnitude + 0.6f) / 8f, width / 8f, 1);      // the rect sprite is 8 x 8 board units
            if (parent == _root) _props.Add(sr.gameObject);
            return sr;
        }

        /// <summary>A lantern (or the crescent) on a string from the rope, swinging; lanterns glow, brightest at night.</summary>
        void Hang(Vector2 at, string sprite, float width, float stringLen, int i, bool glow, bool night)
        {
            var s = Sprites.Get(sprite);
            if (s == null) return;
            var pivot = new GameObject("Hanging " + sprite).transform;
            pivot.SetParent(_root, false);
            pivot.localPosition = BoardSpace.ToWorld(at.x, at.y, 0.42f);
            _props.Add(pivot.gameObject);
            var str = Art.SpriteObj("String", pivot, Art.Rect(), new Color(0.4f, 0.28f, 0.2f) * _actorTint, 4);
            str.transform.localPosition = new Vector3(0, -stringLen / 2f * BoardSpace.Scale, 0);
            str.transform.localScale = new Vector3(1.1f / 8f, stringLen / 8f, 1);
            float k = width / Mathf.Max(0.01f, Sprites.Size(s).x);
            float h = Sprites.Size(s).y * k;
            var body = Art.SpriteObj(sprite, pivot, s, Color.white, 5);
            body.transform.localScale = new Vector3(k, k, 1);
            body.transform.localPosition = new Vector3(0, -(stringLen + h / 2f) * BoardSpace.Scale, 0);
            SpriteRenderer halo = null;
            if (glow)
            {
                halo = Art.SpriteObj("Lantern glow", pivot, Art.SoftDisc(), new Color(1f, 0.8f, 0.4f, 0.4f), 3);
                float gk = (night ? 62f : 40f) / 32f;                    // the soft disc is 32 board units
                halo.transform.localScale = new Vector3(gk, gk, 1);
                halo.transform.localPosition = body.transform.localPosition;
            }
            float phase = i * 1.3f, amp = 5f + 2f * (i % 3);
            Live(dt =>
            {
                pivot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 1.15f + phase) * amp * Mathf.Max(1f, _sway * 0.7f));
                if (halo != null) halo.color = new Color(1f, 0.8f, 0.4f, (night ? 0.55f : 0.32f) * (0.8f + 0.2f * Mathf.Sin(_t * 2.3f + phase)));
                return true;
            });
        }

        SpriteRenderer Prop(string sprite, float x, float y, float scale, int order)
        {
            var s = Sprites.Get(sprite);
            var sr = Art.SpriteObj(sprite, _root, s, Color.white, order);
            sr.transform.localPosition = BoardSpace.ToWorld(x, y, 0.4f);
            sr.transform.localScale = new Vector3(scale, scale, 1);
            _props.Add(sr.gameObject);
            return sr;
        }

        /// <summary>A sprite sized by its width in board units (null if the art is missing).</summary>
        SpriteRenderer Make(string sprite, int order, float width, Color color, Transform parent = null)
        {
            var s = sprite != null ? Sprites.Get(sprite) : null;
            if (sprite != null && s == null) return null;
            var sr = Art.SpriteObj(sprite ?? "glow", parent ?? _root, s ?? Art.SoftDisc(), color, order);
            float k = width / Mathf.Max(0.01f, Sprites.Size(sr.sprite).x);
            sr.transform.localScale = new Vector3(k, k, 1);
            if (parent == null) _props.Add(sr.gameObject);
            return sr;
        }

        static void Put(SpriteRenderer sr, float x, float y, float z = 0.45f) => sr.transform.localPosition = BoardSpace.ToWorld(x, y, z);

        static void Face(SpriteRenderer sr, float k, bool left, float sy = 1f) => sr.transform.localScale = new Vector3(left ? -k : k, k * sy, 1);

        void Live(Func<float, bool> step) => _life.Add(step);

        // ------------------------------------------------------------------ the sky: sun or moon, clouds, birds, a kite

        void BuildSky(int w, int levelId)
        {
            switch (Theme)
            {
                case Theme.Night:
                    Moon(318f, 452f);                     // low over the village, clear of most of the board
                    Stars(18);
                    Bats(1);
                    break;
                case Theme.Asr:
                    Sun(108f, 540f, 210f, new Color(1f, 0.78f, 0.55f), 0.35f);
                    Clouds(2, new Color(1f, 0.84f, 0.8f), 0.9f, 4f);
                    Kite(78f, 476f);
                    Flocks(1, new Color(0.36f, 0.27f, 0.38f));
                    break;
                case Theme.Winter:
                    Clouds(3, new Color(0.84f, 0.86f, 0.9f), 1.1f, 8f);
                    Flocks(1, new Color(0.35f, 0.38f, 0.46f));
                    if (levelId % 3 != 0) Rain(46);
                    break;
                case Theme.Summer:
                    Sun(312f, 138f, 150f, Color.white, 0.5f);
                    Clouds(1, Color.white, 0.7f, 4f);
                    Flocks(1, new Color(0.24f, 0.3f, 0.45f));
                    Falcon();
                    break;
                default:
                    Clouds(2, Color.white, 0.95f, 4f);
                    Flocks(1, new Color(0.29f, 0.33f, 0.45f));
                    Falcon();
                    break;
            }
            if (Theme == Theme.Day || Theme == Theme.Asr || (w == 5 && Theme == Theme.Summer)) Balloons(w == 5 ? 2 : 1);
        }

        void Sun(float x, float y, float size, Color disc, float raysAlpha)
        {
            var rays = Make("town/sun_rays", -99, size * 1.9f, new Color(1f, 1f, 1f, raysAlpha));
            var sun = Make("town/sun", -98, size, disc);
            if (sun == null) return;
            Put(sun, x, y, 0.49f);
            if (rays != null) Put(rays, x, y, 0.495f);
            float spin = 0f;
            Live(dt =>
            {
                spin += dt * 3.5f;
                if (rays != null) rays.transform.localRotation = Quaternion.Euler(0, 0, spin);
                float pulse = 1f + 0.015f * Mathf.Sin(_t * 1.3f);
                sun.transform.localScale = new Vector3(pulse, pulse, 1) * (size / Sprites.Size(sun.sprite).x);
                return true;
            });
        }

        void Moon(float x, float y)
        {
            var glow = Make(null, -99, 150f, new Color(0.7f, 0.78f, 1f, 0.28f));
            var moon = Make("town/moon", -98, 48f, Color.white);
            if (moon == null) return;
            Put(glow, x, y, 0.495f);
            Put(moon, x, y, 0.49f);
            Live(dt =>
            {
                float k = 150f / 32f * (1f + 0.05f * Mathf.Sin(_t * 0.8f));
                glow.transform.localScale = new Vector3(k, k, 1);
                return true;
            });
        }

        void Stars(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float x = Random.Range(12f, 378f), y = Random.Range(60f, 430f);
                if (Mathf.Abs(x - 318f) < 40f && Mathf.Abs(y - 452f) < 40f) x = (x + 140f) % 370f;
                float size = Random.Range(5f, 11f), rate = Random.Range(0.8f, 2.4f), phase = Random.value * 6.3f;
                var s = Make("town/star", -98, size, Color.white);
                if (s == null) return;
                Put(s, x, y, 0.49f);
                float k = s.transform.localScale.x;
                Live(dt =>
                {
                    float tw = 0.5f + 0.5f * Mathf.Sin(_t * rate + phase);
                    s.color = new Color(1f, 1f, 0.92f, 0.3f + 0.7f * tw);
                    float sk = k * (0.75f + 0.35f * tw);
                    s.transform.localScale = new Vector3(sk, sk, 1);
                    return true;
                });
            }
        }

        // the sky behind the dates is kept calm (December 2026): clouds, birds, balloons and the kite stay in the band between
        // the rows a level starts with and the village roofs, a little faded, so nothing moves behind the numbers
        const float LowSky = 446f, Roofs = 536f;
        static Color Faded(Color c) { c.a *= 0.75f; return c; }

        void Clouds(int n, Color color, float size, float speed)
        {
            color = Faded(color);
            for (int i = 0; i < n; i++)
            {
                var c = Make(i % 2 == 0 ? "town/cloud_a" : "town/cloud_b", -95, Random.Range(58f, 92f) * size, color);
                if (c == null) return;
                float x = Random.Range(-30f, 420f), y = Random.Range(LowSky, Roofs - 14f);
                float v = speed * Random.Range(0.6f, 1.4f) * (Random.value < 0.5f ? -1f : 1f);
                Live(dt =>
                {
                    x += v * dt;
                    if (x > 480f) x = -90f;
                    if (x < -90f) x = 480f;
                    Put(c, x, y + Mathf.Sin(_t * 0.2f + y) * 2f, 0.47f);
                    return true;
                });
            }
        }

        /// <summary>A flock crossing the sky, wings beating; it comes round again at another height after a while.</summary>
        void Flocks(int n, Color color)
        {
            color = Faded(color);
            for (int i = 0; i < n; i++)
            {
                var f = Make("town/flock", -94, Random.Range(44f, 60f), color);
                if (f == null) return;
                float k = f.transform.localScale.x;
                bool left = Random.value < 0.5f;
                float x = Random.Range(0f, 390f), y = Random.Range(LowSky, Roofs - 30f), v = Random.Range(16f, 24f), wait = 0f, phase = Random.value * 6f;
                Live(dt =>
                {
                    if (wait > 0f) { wait -= dt; f.enabled = false; return true; }
                    f.enabled = true;
                    x += (left ? -v : v) * dt;
                    if (x < -80f || x > 470f)
                    {
                        left = Random.value < 0.5f;
                        x = left ? 460f : -70f;
                        y = Random.Range(LowSky, Roofs - 30f);
                        wait = Random.Range(6f, 14f);
                    }
                    float flap = 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(_t * 5.5f + phase));
                    Face(f, k, left, flap);
                    Put(f, x, y + Mathf.Sin(_t * 0.9f + phase) * 6f, 0.46f);
                    return true;
                });
            }
        }

        /// <summary>The falcon circling high over the village, banking into its turns.</summary>
        void Falcon()
        {
            var f = Make("town/falcon", -94, 46f, Faded(_actorTint));
            if (f == null) return;
            float k = f.transform.localScale.x, a = Random.value * 6.3f, cx = Random.Range(150f, 240f);
            Live(dt =>
            {
                a += dt * 0.2f;
                float x = cx + Mathf.Cos(a) * 150f, y = 478f + Mathf.Sin(a) * 26f;
                bool left = Mathf.Sin(a) > 0f;            // moving left on the near half of the loop
                float glide = 1f - 0.08f * Mathf.Abs(Mathf.Sin(_t * 1.7f));
                Face(f, k, left, glide);
                f.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Cos(a) * 10f * (left ? 1f : -1f));
                Put(f, x, y, 0.46f);
                return true;
            });
        }

        void Balloons(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Make(i == 0 ? "town/balloon1" : "town/balloon2", -95, i == 0 ? 26f : 22f, _actorTint);
                if (b == null) return;
                float x = Random.Range(40f, 350f), y = 470f + 34f * i, v = (i == 0 ? 3f : -2.4f);
                Live(dt =>
                {
                    x += v * dt;
                    if (x > 450f) x = -50f;
                    if (x < -50f) x = 450f;
                    Put(b, x, y + Mathf.Sin(_t * 0.6f + i) * 4f, 0.47f);
                    return true;
                });
            }
        }

        void Bats(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Make("town/bat", -94, 20f, Color.white);
                if (b == null) return;
                float k = b.transform.localScale.x, x = Random.Range(0f, 390f), y = Random.Range(LowSky, Roofs - 20f);
                float vx = Random.Range(26f, 40f) * (Random.value < 0.5f ? -1f : 1f), phase = Random.value * 6f, wait = 0f;
                Live(dt =>
                {
                    if (wait > 0f) { wait -= dt; b.enabled = false; return true; }
                    b.enabled = true;
                    x += vx * dt;
                    float yy = y + Mathf.Sin(_t * 2.3f + phase) * 18f + Mathf.Sin(_t * 5.1f + phase) * 5f;
                    if (x < -40f || x > 430f) { vx = -vx; y = Random.Range(LowSky, Roofs - 20f); wait = Random.Range(2f, 7f); }
                    float flap = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_t * 9f + phase));
                    Face(b, k, vx < 0f, flap);
                    Put(b, x, yy, 0.46f);
                    return true;
                });
            }
        }

        /// <summary>A kite on a long string, swaying, its bow tail rippling behind it.</summary>
        void Kite(float x0, float y0)
        {
            var line = Make(null, -95, 1f, new Color(1f, 1f, 1f, 0.55f));
            if (line != null) line.sprite = Art.Rect();
            var kite = Make("town/kite", -94, 30f, _actorTint);
            if (kite == null) return;
            var bows = new List<SpriteRenderer>();
            for (int i = 0; i < 4; i++) { var b = Make("town/kite_bow", -94, 8f, _actorTint); if (b != null) bows.Add(b); }
            Live(dt =>
            {
                float x = x0 + Mathf.Sin(_t * 0.55f) * 16f + Mathf.Sin(_t * 1.3f) * 4f;
                float y = y0 + Mathf.Sin(_t * 0.8f) * 9f;
                float rot = Mathf.Sin(_t * 0.9f) * 12f;
                Put(kite, x, y, 0.46f);
                kite.transform.localRotation = Quaternion.Euler(0, 0, rot);
                // the tail hangs from the bottom tip and ripples
                float bx = x - Mathf.Sin(rot * Mathf.Deg2Rad) * 19f, by = y + Mathf.Cos(rot * Mathf.Deg2Rad) * 19f;
                for (int i = 0; i < bows.Count; i++)
                {
                    bx += Mathf.Sin(_t * 3.2f - i * 0.9f) * 3.5f;
                    by += 9f;
                    Put(bows[i], bx, by, 0.46f);
                    bows[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 3.2f - i) * 20f);
                }
                if (line != null)
                {
                    // the string runs down behind the left palm to someone on the roof below
                    Vector2 a = new Vector2(x - 2f, y + 6f), b = new Vector2(16f, 556f);
                    Vector2 d = b - a;
                    line.transform.localPosition = BoardSpace.ToWorld((a.x + b.x) / 2f, (a.y + b.y) / 2f, 0.47f);
                    line.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    line.transform.localScale = new Vector3(d.magnitude / 8f, 0.7f / 8f, 1);
                }
                return true;
            });
        }

        /// <summary>Winter drizzle, slanting in the wind, behind the palms.</summary>
        void Rain(int n)
        {
            var drop = Art.Pill(1.6f, 12f);
            for (int i = 0; i < n; i++)
            {
                var d = Art.SpriteObj("Rain", _root, drop, new Color(0.88f, 0.92f, 1f, 0.5f), -86);
                d.transform.localRotation = Quaternion.Euler(0, 0, -8f);
                _props.Add(d.gameObject);
                float x = Random.Range(-40f, 430f), y = Random.Range(-20f, 720f), v = Random.Range(430f, 560f);
                Live(dt =>
                {
                    y += v * dt;
                    x -= v * 0.14f * dt;
                    if (y > 720f) { y = Random.Range(-60f, -10f); x = Random.Range(-20f, 460f); }
                    Put(d, x, y, 0.3f);
                    return true;
                });
            }
        }

        // ------------------------------------------------------------------ the town: wall, road and the folk on them

        const float WallY = 591f, RoadY = 634f;

        void BuildTown(int w, int levelId)
        {
            bool night = Theme == Theme.Night;
            SleepingCat(110f, WallY);
            WallCats(night);
            if (night) { Fireflies(9); Windows(); Lanterns(); }
            else Sparrows();
            GrazingGoat(332f, RoadY);
            CoffeeSeller(369.5f, RoadY, Theme == Theme.Winter, night);
            BikeKid(night);
            if (!night) Grandpa();
            if (Theme == Theme.Summer) Butterflies(2);
        }

        /// <summary>The ginger cat asleep on the wall: slow breaths and a «z» drifting up now and then.</summary>
        void SleepingCat(float x, float y)
        {
            var cat = Make("town/sleepcat", -90, 28f, _actorTint);
            if (cat == null) return;
            Put(cat, x, y);
            float k = cat.transform.localScale.x;
            var zs = new TextMesh[3];
            for (int i = 0; i < zs.Length; i++)
            {
                zs[i] = Art.Label("z", _root, "z", 9f * BoardSpace.Scale, new Color(1f, 1f, 1f, 0f), -89);
                _props.Add(zs[i].gameObject);
            }
            float next = 0.5f;
            var age = new float[3] { 9f, 9f, 9f };
            int z = 0;
            Live(dt =>
            {
                float b = Mathf.Sin(_t * 1.5f);
                cat.transform.localScale = new Vector3(k * (1f - 0.012f * b), k * (1f + 0.035f * b), 1);
                next -= dt;
                if (next <= 0f) { next = 1.7f; age[z] = 0f; z = (z + 1) % 3; }
                for (int i = 0; i < 3; i++)
                {
                    age[i] += dt;
                    float a = age[i] / 1.6f;
                    if (a > 1f) { zs[i].color = new Color(1, 1, 1, 0); continue; }
                    zs[i].transform.localPosition = BoardSpace.ToWorld(x + 9f + a * 10f + Mathf.Sin(a * 6f) * 2f, y - 16f - a * 22f, 0.44f);
                    float s = 0.7f + 0.6f * a;
                    zs[i].transform.localScale = new Vector3(s, s, 1);
                    zs[i].color = new Color(1f, 1f, 1f, (a < 0.2f ? a / 0.2f : 1f - (a - 0.2f) / 0.8f) * 0.9f);
                }
                return true;
            });
        }

        /// <summary>
        /// The grey tabby walks the wall, stops, turns back; the white cat sits and watches. When they meet they
        /// touch noses: a heart, a little hop from the white cat, sometimes a meow, and the tabby wanders off again.
        /// At night their eyes shine.
        /// </summary>
        void WallCats(bool night)
        {
            var white = Make("town/cat2", -90, 19f, _actorTint);
            var grey = Make("town/cat1", -90, 30f, _actorTint);
            var heart = Make("town/heart", -89, 9f, Color.white);
            if (white == null || grey == null) return;
            float kw = white.transform.localScale.x, kg = grey.transform.localScale.x, kh = heart != null ? heart.transform.localScale.x : 1f;
            float wx = 352f, gx = 250f, dir = 1f, pause = 1.5f, meetT = -1f, cooldown = 0f, heartT = -1f, hopT = -1f;
            if (night)
            {
                // two tiny glows for each cat's eyes, riding on the sprites
                Eyes(grey, new Vector2(170f, 60f), new Vector2(188f, 60f), 219f, 180f, new Vector2(113f, 16f));
                Eyes(white, new Vector2(48f, 40f), new Vector2(76f, 40f), 126f, 163f, new Vector2(63f, 10f));
            }
            Live(dt =>
            {
                cooldown -= dt;
                // the white cat: sits, head tilting; a hop when greeted
                float hop = 0f;
                if (hopT >= 0f) { hopT += dt; hop = Mathf.Sin(Mathf.Min(1f, hopT / 0.35f) * Mathf.PI) * 6f; if (hopT > 0.8f) hopT = -1f; }
                Put(white, wx, WallY - hop);
                white.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 0.7f) * 4f);
                // the tabby
                float step = 0f;
                if (meetT >= 0f)
                {
                    meetT += dt;
                    if (meetT > 1.6f) { meetT = -1f; dir = -1f; pause = 0.4f; cooldown = 9f; }
                }
                else if (pause > 0f) pause -= dt;
                else
                {
                    gx += dir * 15f * dt;
                    step = Mathf.Abs(Mathf.Sin(_t * 9f));
                    if (gx < 232f) { gx = 232f; dir = 1f; pause = Random.Range(1f, 3f); }
                    if (dir > 0f && cooldown <= 0f && wx - gx < 30f)
                    {
                        meetT = 0f; heartT = 0f; hopT = 0.05f;
                        if (Random.value < 0.6f) Sound.I?.Play("cat_meow", 0.22f, Random.Range(0.95f, 1.1f), 2f);
                    }
                    else if (dir > 0f && gx > 336f) { dir = -1f; pause = 1f; }
                    if (Random.value < dt * 0.12f) pause = Random.Range(1.5f, 4f);
                }
                Face(grey, kg, dir < 0f);
                grey.transform.localRotation = Quaternion.Euler(0, 0, step * 2f * dir);
                Put(grey, gx, WallY - step * 1.2f);
                if (heart != null)
                {
                    if (heartT >= 0f)
                    {
                        heartT += dt;
                        float a = heartT / 1.4f;
                        heart.enabled = a < 1f;
                        Put(heart, (gx + wx) / 2f, WallY - 26f - a * 14f, 0.44f);
                        float s = kh * (a < 0.15f ? Ease.OutBack(a / 0.15f) : 1f);
                        heart.transform.localScale = new Vector3(s, s, 1);
                        heart.color = new Color(1, 1, 1, a > 0.7f ? (1f - a) / 0.3f : 1f);
                        if (a >= 1f) heartT = -1f;
                    }
                    else heart.enabled = false;
                }
                return true;
            });
        }

        /// <summary>Glowing eyes for a cat sprite at night (points in sprite pixels, y down; pivot in pixels from the bottom).</summary>
        void Eyes(SpriteRenderer cat, Vector2 a, Vector2 b, float w, float h, Vector2 pivot)
        {
            foreach (var p in new[] { a, b })
            {
                var e = Art.SpriteObj("Eye", cat.transform, Art.SoftDisc(), new Color(1f, 0.92f, 0.45f, 0.95f), -89);
                // 400 sprite pixels per world unit before the cat's own scale
                e.transform.localPosition = new Vector3((p.x - pivot.x) / 400f, ((h - p.y) - pivot.y) / 400f, -0.001f);
                e.transform.localScale = new Vector3(0.09f, 0.09f, 1);
            }
        }

        /// <summary>Sparrows on the wall and the tower: hop, peck, chirp, fly off and come back.</summary>
        void Sparrows()
        {
            var spots = new[] { new Vector2(196f, WallY), new Vector2(214f, WallY), new Vector2(154f, 506f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var s = Make(i % 2 == 0 ? "town/sparrow1" : "town/sparrow2", -90, 13f, _actorTint);
                if (s == null) return;
                float k = s.transform.localScale.x;
                Vector2 home = spots[i];
                float x = home.x, y = home.y, next = Random.Range(0.5f, 2f), hopT = -1f, peckT = -1f, flyT = -1f, away = 0f;
                float hopFrom = x, hopTo = x;
                bool left = i % 2 == 1;
                Vector2 flyFrom = home, flyTo = home;
                Live(dt =>
                {
                    if (away > 0f)
                    {
                        away -= dt;
                        s.enabled = false;
                        if (away <= 0f) { flyT = 0f; flyFrom = new Vector2(left ? 420f : -30f, Random.Range(380f, 470f)); flyTo = home; left = flyFrom.x > home.x; }
                        return true;
                    }
                    s.enabled = true;
                    float sy = 1f, rot = 0f, lift = 0f;
                    if (flyT >= 0f)
                    {
                        // flying: wings beat (the sprite squashes), an arc from one spot to the other
                        flyT += dt / 2.2f;
                        float f = Mathf.Min(1f, flyT);
                        x = Mathf.Lerp(flyFrom.x, flyTo.x, f);
                        y = Mathf.Lerp(flyFrom.y, flyTo.y, f) - Mathf.Sin(f * Mathf.PI) * 70f;
                        sy = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(_t * 18f));
                        if (f >= 1f)
                        {
                            flyT = -1f;
                            if (flyTo != home) { away = Random.Range(4f, 10f); }
                            else next = Random.Range(1f, 3f);
                        }
                    }
                    else
                    {
                        next -= dt;
                        if (next <= 0f)
                        {
                            float r = Random.value;
                            if (r < 0.12f)
                            {
                                flyT = 0f; flyFrom = new Vector2(x, y);
                                left = Random.value < 0.5f;
                                flyTo = new Vector2(left ? -40f : 430f, Random.Range(380f, 460f));
                                if (Random.value < 0.5f) Sound.I?.Play("bird_chirp", 0.16f, Random.Range(0.9f, 1.15f), 1.5f);
                            }
                            else if (r < 0.55f) { hopT = 0f; hopFrom = x; hopTo = Mathf.Clamp(x + Random.Range(-7f, 7f), home.x - 12f, home.x + 12f); left = hopTo < x; }
                            else { peckT = 0f; if (Random.value < 0.15f) Sound.I?.Play("bird_chirp", 0.1f, Random.Range(1f, 1.2f), 2f); }
                            next = Random.Range(0.6f, 2.2f);
                        }
                        if (hopT >= 0f)
                        {
                            hopT += dt / 0.22f;
                            float h = Mathf.Min(1f, hopT);
                            x = Mathf.Lerp(hopFrom, hopTo, h);
                            lift = Mathf.Sin(h * Mathf.PI) * 4f;
                            if (hopT >= 1f) hopT = -1f;
                        }
                        if (peckT >= 0f)
                        {
                            peckT += dt / 0.3f;
                            rot = -Mathf.Sin(Mathf.Min(1f, peckT) * Mathf.PI) * 28f;
                            if (peckT >= 1f) peckT = -1f;
                        }
                    }
                    Face(s, k, left, sy);
                    s.transform.localRotation = Quaternion.Euler(0, 0, left ? -rot : rot);
                    Put(s, x, y - lift);
                    return true;
                });
            }
        }

        /// <summary>The goat on the road: grazing (head bobbing), now and then a few steps to fresh grass, a bleat.</summary>
        void GrazingGoat(float x0, float y)
        {
            var g = Make("town/goat1", -89, 30f, _actorTint);
            if (g == null) return;
            float k = g.transform.localScale.x, x = x0, target = x0, wait = Random.Range(3f, 7f);
            bool left = false;
            Live(dt =>
            {
                float bob = 0f, rot;
                if (Mathf.Abs(target - x) > 0.3f)
                {
                    x = Mathf.MoveTowards(x, target, 9f * dt);
                    bob = Mathf.Abs(Mathf.Sin(_t * 8f)) * 1.2f;
                    rot = Mathf.Sin(_t * 8f) * 1.5f;
                }
                else
                {
                    rot = Mathf.Sin(_t * 3.1f) * 2.5f + (Mathf.Sin(_t * 0.7f) > 0.6f ? 2f : 0f);
                    wait -= dt;
                    if (wait <= 0f)
                    {
                        wait = Random.Range(5f, 10f);
                        target = Mathf.Clamp(x + Random.Range(-18f, 18f), 300f, 350f);
                        left = target < x;
                        if (Random.value < 0.3f) Sound.I?.Play("goat_bleat_calm", 0.12f, 1.1f, 3f);
                    }
                }
                Face(g, k, left);
                g.transform.localRotation = Quaternion.Euler(0, 0, left ? -rot : rot);
                Put(g, x, y - bob);
                return true;
            });
        }

        /// <summary>The coffee seller on his mat: steam curls from the dallah, he sips now and then. In winter a fire burns beside him.</summary>
        void CoffeeSeller(float x, float y, bool fire, bool night)
        {
            var man = Make("town/coffee", -89, 41f, _actorTint);
            if (man == null) return;
            Put(man, x, y);
            var puffs = new SpriteRenderer[4];
            var puffAge = new float[4];
            for (int i = 0; i < puffs.Length; i++) { puffs[i] = Make(null, -88, 7f, new Color(1, 1, 1, 0)); puffAge[i] = i * 0.6f; }
            float sip = Random.Range(3f, 6f), sipT = -1f;
            if (night)
            {
                var lamp = Make(null, -90, 70f, new Color(1f, 0.78f, 0.4f, 0.32f));
                Put(lamp, x + 4f, y - 18f, 0.46f);
                Live(dt => { lamp.color = new Color(1f, 0.78f, 0.4f, 0.28f + 0.06f * Mathf.Sin(_t * 7f) * Mathf.Sin(_t * 3.3f)); return true; });
            }
            Live(dt =>
            {
                sip -= dt;
                if (sip <= 0f && sipT < 0f) { sipT = 0f; sip = Random.Range(4f, 8f); }
                float rot = 0f;
                if (sipT >= 0f)
                {
                    sipT += dt / 1.2f;
                    rot = Mathf.Sin(Mathf.Min(1f, sipT) * Mathf.PI) * 5f;
                    if (sipT >= 1f) sipT = -1f;
                }
                man.transform.localRotation = Quaternion.Euler(0, 0, rot);
                for (int i = 0; i < puffs.Length; i++)
                {
                    puffAge[i] += dt;
                    float a = puffAge[i] / 2.4f;
                    if (a >= 1f) { puffAge[i] = 0f; a = 0f; }
                    Put(puffs[i], x + 17f + Mathf.Sin(a * 5f + i) * 3f, y - 16f - a * 26f, 0.44f);
                    float s = (6f + a * 10f) / 32f;
                    puffs[i].transform.localScale = new Vector3(s, s, 1);
                    puffs[i].color = new Color(1f, 1f, 1f, 0.45f * Mathf.Sin(a * Mathf.PI));
                }
                return true;
            });
            if (fire) Campfire(x - 50f, y + 6f);
        }

        /// <summary>A winter fire: logs, two flickering flames, a warm glow, sparks and smoke.</summary>
        void Campfire(float x, float y)
        {
            var glow = Make(null, -90, 90f, new Color(1f, 0.6f, 0.25f, 0.35f));
            var logs = Make("town/campfire", -88, 32f, _actorTint);
            var flameBack = Make("town/flame", -89, 15f, new Color(1f, 0.85f, 0.7f));
            var flame = Make("town/flame", -87, 12f, Color.white);
            if (logs == null || flame == null) return;
            Put(glow, x, y - 10f, 0.46f);
            Put(logs, x, y);
            float kf = flame.transform.localScale.x, kb = flameBack.transform.localScale.x;
            var sparks = new SpriteRenderer[6];
            var sparkT = new float[6];
            var sparkX = new float[6];
            for (int i = 0; i < sparks.Length; i++) { sparks[i] = Make(null, -87, 2.4f, new Color(1f, 0.7f, 0.3f, 0f)); sparkT[i] = Random.value; }
            var smoke = new SpriteRenderer[4];
            var smokeT = new float[4];
            for (int i = 0; i < smoke.Length; i++) { smoke[i] = Make(null, -91, 12f, new Color(0.6f, 0.6f, 0.65f, 0f)); smokeT[i] = i * 0.75f; }
            Live(dt =>
            {
                float n1 = Mathf.PerlinNoise(_t * 6f, 0.3f), n2 = Mathf.PerlinNoise(0.7f, _t * 7f);
                flame.transform.localScale = new Vector3(kf * (0.9f + 0.2f * n2), kf * (0.85f + 0.3f * n1), 1);
                flame.transform.localRotation = Quaternion.Euler(0, 0, (n2 - 0.5f) * 14f);
                flameBack.transform.localScale = new Vector3(kb * (0.95f + 0.15f * n1), kb * (0.8f + 0.35f * n2), 1);
                flameBack.transform.localRotation = Quaternion.Euler(0, 0, (n1 - 0.5f) * 18f);
                Put(flame, x, y - 6f, 0.43f);
                Put(flameBack, x + 1f, y - 6f, 0.44f);
                glow.color = new Color(1f, 0.6f, 0.25f, 0.28f + 0.12f * n1);
                for (int i = 0; i < sparks.Length; i++)
                {
                    sparkT[i] += dt / 1.1f;
                    if (sparkT[i] >= 1f) { sparkT[i] = 0f; sparkX[i] = Random.Range(-5f, 5f); }
                    float a = sparkT[i];
                    Put(sparks[i], x + sparkX[i] + Mathf.Sin(a * 9f + i) * 3f, y - 10f - a * 34f, 0.42f);
                    sparks[i].color = new Color(1f, 0.75f, 0.3f, Mathf.Sin(a * Mathf.PI));
                }
                for (int i = 0; i < smoke.Length; i++)
                {
                    smokeT[i] += dt / 3f;
                    if (smokeT[i] >= 1f) smokeT[i] = 0f;
                    float a = smokeT[i];
                    Put(smoke[i], x - a * 16f + Mathf.Sin(a * 4f + i) * 4f, y - 26f - a * 60f, 0.45f);
                    float s = (10f + a * 22f) / 32f;
                    smoke[i].transform.localScale = new Vector3(s, s, 1);
                    smoke[i].color = new Color(0.62f, 0.62f, 0.68f, 0.32f * Mathf.Sin(a * Mathf.PI));
                }
                return true;
            });
        }

        /// <summary>The neighbour's boy rides his bike along the road, ringing his bell; at night his lamp lights the way.</summary>
        void BikeKid(bool night)
        {
            var bike = Make("town/bike", -89, 30f, _actorTint);
            if (bike == null) return;
            var lamp = night ? Make(null, -90, 36f, new Color(1f, 0.95f, 0.7f, 0.45f)) : null;
            float k = bike.transform.localScale.x, x = -60f, wait = Random.Range(1f, 5f), v = 58f;
            bool left = false, rang = false;
            Live(dt =>
            {
                if (wait > 0f)
                {
                    wait -= dt;
                    bike.enabled = false;
                    if (lamp != null) lamp.enabled = false;
                    if (wait <= 0f) { left = Random.value < 0.5f; x = left ? 450f : -60f; rang = false; v = Random.Range(50f, 66f); }
                    return true;
                }
                bike.enabled = true;
                x += (left ? -v : v) * dt;
                if (!rang && x > 10f && x < 380f) { rang = true; if (Random.value < 0.45f) Sound.I?.Play("bike_bell", 0.3f, Random.Range(0.97f, 1.05f), 4f); }
                if (x < -70f || x > 460f) wait = Random.Range(7f, 15f);
                float bump = Mathf.Abs(Mathf.Sin(_t * 11f)) * 0.8f;
                Face(bike, k, left);
                Put(bike, x, RoadY - 6f - bump);
                if (lamp != null) { lamp.enabled = true; Put(lamp, x + (left ? -24f : 24f), RoadY - 10f, 0.46f); }
                return true;
            });
        }

        /// <summary>Grandpa takes his slow walk along the road every so often.</summary>
        void Grandpa()
        {
            var g = Make("town/grandpa", -89, 22f, _actorTint);
            if (g == null) return;
            float k = g.transform.localScale.x, x = -40f, wait = Random.Range(6f, 14f);
            bool left = false;
            Live(dt =>
            {
                if (wait > 0f)
                {
                    wait -= dt;
                    g.enabled = false;
                    if (wait <= 0f) { left = Random.value < 0.5f; x = left ? 430f : -40f; }
                    return true;
                }
                g.enabled = true;
                x += (left ? -9f : 9f) * dt;
                if (x < -50f || x > 440f) wait = Random.Range(14f, 26f);
                float step = Mathf.Abs(Mathf.Sin(_t * 4f));
                Face(g, k, left);
                g.transform.localRotation = Quaternion.Euler(0, 0, (step - 0.5f) * 3f);
                Put(g, x, RoadY - 4f - step * 1.2f);
                return true;
            });
        }

        // ---- night

        static readonly Vector2[] WindowSpots = { new Vector2(7.8f, 566.8f), new Vector2(25.8f, 566.8f), new Vector2(127.1f, 557.5f), new Vector2(251.4f, 564.2f), new Vector2(272.3f, 564.2f), new Vector2(308.6f, 569.2f) };
        static readonly Vector2[] DoorSpots = { new Vector2(265.4f, 581.2f), new Vector2(319.3f, 581.2f) };

        /// <summary>Lamps on inside the houses: warm windows and doors that flicker a little.</summary>
        void Windows()
        {
            int i = 0;
            foreach (var p in WindowSpots) Light("town/window_lit", p, 7.3f, 20f, i++);
            foreach (var p in DoorSpots) Light("town/door_lit", p, 9.6f, 30f, i++);
        }

        void Light(string sprite, Vector2 p, float width, float glowSize, int seed)
        {
            var glow = Make(null, -95, glowSize, new Color(1f, 0.8f, 0.42f, 0.3f));
            var lit = Make(sprite, -95, width, Color.white);
            if (lit == null) return;
            Put(glow, p.x, p.y, 0.48f);
            Put(lit, p.x, p.y, 0.475f);
            Live(dt =>
            {
                float f = 0.85f + 0.15f * Mathf.PerlinNoise(_t * 2.5f, seed * 3.7f);
                lit.color = new Color(f, f, f, 1f);
                glow.color = new Color(1f, 0.8f, 0.42f, 0.22f + 0.12f * f);
                return true;
            });
        }

        /// <summary>فوانيس hanging on the walls, swaying a touch, their glow breathing.</summary>
        void Lanterns()
        {
            var spots = new[] { new Vector2(62f, 545f), new Vector2(180f, 548f), new Vector2(338f, 552f) };
            int i = 0;
            foreach (var p in spots)
            {
                var glow = Make(null, -91, 48f, new Color(1f, 0.74f, 0.32f, 0.42f));
                var lamp = Make("town/lantern", -90, 9f, Color.white);
                if (lamp == null) return;
                Put(glow, p.x, p.y + 12f, 0.46f);
                Put(lamp, p.x, p.y);
                float seed = i++ * 2.1f;
                Live(dt =>
                {
                    lamp.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 1.4f + seed) * 4f);
                    float f = Mathf.PerlinNoise(_t * 4f, seed);
                    glow.color = new Color(1f, 0.74f, 0.32f, 0.3f + 0.2f * f);
                    float s = (44f + 8f * f) / 32f;
                    glow.transform.localScale = new Vector3(s, s, 1);
                    return true;
                });
            }
        }

        void Fireflies(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var f = Make(null, -87, 7f, new Color(0.85f, 1f, 0.45f, 0f));
                float cx = Random.Range(20f, 370f), cy = Random.Range(470f, 650f), seed = Random.value * 50f;
                Live(dt =>
                {
                    float x = cx + (Mathf.PerlinNoise(_t * 0.25f, seed) - 0.5f) * 90f;
                    float y = cy + (Mathf.PerlinNoise(seed, _t * 0.25f) - 0.5f) * 60f;
                    float blink = Mathf.Clamp01(Mathf.Sin(_t * 1.7f + seed) * 2f);
                    Put(f, x, y, 0.42f);
                    f.color = new Color(0.85f, 1f, 0.45f, 0.85f * blink);
                    return true;
                });
            }
        }

        void Butterflies(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Make("town/butterfly", -87, 8f, Color.white);
                if (b == null) return;
                float k = b.transform.localScale.x, seed = Random.value * 40f, cx = Random.Range(40f, 350f);
                Live(dt =>
                {
                    float x = cx + (Mathf.PerlinNoise(_t * 0.3f, seed) - 0.5f) * 160f;
                    float y = 612f + (Mathf.PerlinNoise(seed, _t * 0.4f) - 0.5f) * 70f;
                    float flap = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(_t * 13f + seed));
                    b.transform.localScale = new Vector3(k * flap, k, 1);
                    Put(b, x, y, 0.42f);
                    return true;
                });
            }
        }

        // ------------------------------------------------------------------ fronds follow the rows

        /// <summary>Each row with dates hangs on a frond from the trunk on its side (both trunks when it spans the board).</summary>
        public void OnRowsMoved(Board board, bool snap)
        {
            _climberL?.ClimbTo(ClimberGoal(board, 0, 1, ClimberLHip, _r));
            _climberR?.ClimbTo(ClimberGoal(board, 5, 6, ClimberRHip, _r));
            var want = new List<(int row, bool right)>();
            var leftRows = new HashSet<int>();
            var rightRows = new HashSet<int>();
            foreach (var b in board.Blocks)
            {
                if (!board.IsActive(b) || !b.Solid) continue;
                if (b.Col <= 3) leftRows.Add(b.Row);
                if (b.Col >= 3) rightRows.Add(b.Row);
            }
            foreach (int row in leftRows) want.Add((row, false));
            foreach (int row in rightRows) want.Add((row, true));
            // pair existing fronds with wanted ones on the same side, nearest row first
            var free = new List<Frond>(_fronds.FindAll(f => !f.dying));
            want.Sort((a, b) => a.row.CompareTo(b.row));
            foreach (var (row, right) in want)
            {
                Frond best = null;
                int bestD = int.MaxValue;
                foreach (var f in free)
                {
                    if (f.right != right) continue;
                    int d = Mathf.Abs(f.row + 1 - row);
                    if (d < bestD) { bestD = d; best = f; }
                }
                if (best != null && bestD <= 2)
                {
                    free.Remove(best);
                    best.fromY = Y(best);
                    best.row = row;
                    best.toY = FrondY(row);
                    best.t = snap ? 1f : 0f;
                }
                else MakeFrond(row, right, snap);
            }
            foreach (var f in free) f.dying = true;
            if (_helpT >= 0f && !snap) _helpOutT = 0f;           // فزعة is over: the neighbours walk off
        }

        float FrondY(int row) => (float)_r.RowY(row) - 12.6f;

        float Y(Frond f) => Mathf.Lerp(f.fromY, f.toY, Ease.InOutQuad(f.t));

        Frond MakeFrond(int row, bool right, bool snap)
        {
            string sprite = right ? (row % 2 == 0 ? "play/frond_3" : "play/frond_5") : (row % 2 == 0 ? "play/frond_4" : "play/frond_6");
            var sr = Art.SpriteObj("Frond " + row + (right ? "R" : "L"), _palms, Sprites.Get(sprite), _palmTint, 2 + (row % 3));
            var f = new Frond { sr = sr, row = row, right = right, toY = FrondY(row), t = 1f, fade = snap ? 1f : 0f };
            f.fromY = f.toY - (snap ? 0 : 52);
            f.t = snap ? 1f : 0f;
            _fronds.Add(f);
            Place(f);
            return f;
        }

        void Place(Frond f)
        {
            float x = f.right ? 273.4f : 112.75f;
            float sway = Mathf.Sin(_t * 1.3f + f.row * 0.7f) * _sway;
            if (_shakeT >= 0f) sway += Mathf.Sin(_shakeT * 32f) * 5f * Mathf.Clamp01(1f - _shakeT / 0.9f);
            f.sr.transform.localPosition = BoardSpace.ToWorld(x, Y(f), 0.3f);
            f.sr.transform.localRotation = Quaternion.Euler(0, 0, (f.right ? -1f : 1f) * sway);
            var c = f.sr.color; c.a = f.fade; f.sr.color = c;
        }

        // ------------------------------------------------------------------ items and the harvest

        public void ShakePalms() => _shakeT = 0f;

        /// <summary>فزعة: grandpa and أم سعد run in and hold the fronds up for this turn.</summary>
        public void Faz3a()
        {
            if (_grandpa == null)
            {
                _grandpa = Prop("town/grandpa", -60, 640, 0.42f, 7);
                _umSaad = Prop("town/umsaad", 450, 640, 0.42f, 7);
                _umSaad.transform.localScale = new Vector3(-0.42f, 0.42f, 1);
                _grandpa.color = _umSaad.color = _actorTint;
            }
            _helpT = 0f;
            _helpOutT = -1f;
        }

        /// <summary>
        /// Harvest day: each farmer nets the bunches on his side of the board, one after another; landed(block id) runs as
        /// each net comes down on its bunch (the board then wraps it).
        /// </summary>
        public void ThrowNets(List<Block> netted, Action<int> landed)
        {
            // each takes his own side, from the edge in; the other helps (with the middle ones) when a side has two more
            var order = new List<Block>(netted);
            order.Sort((a, b) => Math.Abs(b.Col - 3).CompareTo(Math.Abs(a.Col - 3)));
            int nL = 0, nR = 0;
            foreach (var b in order)
            {
                bool left = b.Col <= 3;
                if (left && nL > nR + 1) left = false;
                else if (!left && nR > nL + 1) left = true;
                if (left) nL++; else nR++;
                var who = left ? _climberL : _climberR;
                int id = b.Id;
                if (who == null) { landed?.Invoke(id); continue; }
                var c = b.Centre;
                who.Net(new Vector2((float)c.X, (float)c.Y), BoardView.NetTie(b), BoardView.NetSprite(b), () => landed?.Invoke(id));
            }
        }

        /// <summary>
        /// Where a farmer works: just below the lowest bunch hanging in front of him (his side's two outer columns), so the
        /// dates never hide him; where he likes to be when none hangs low.
        /// </summary>
        static float ClimberGoal(Board board, int colA, int colB, float rest, GameRules r)
        {
            float lowest = -1f;
            foreach (var b in board.Blocks)
            {
                if (!board.IsActive(b) || !b.Solid || (b.Col != colA && b.Col != colB)) continue;
                lowest = Mathf.Max(lowest, (float)r.RowY(b.Row) + (float)r.CellSize);
            }
            return lowest < 0f ? rest : Mathf.Max(rest, lowest + 58f);
        }


        // ------------------------------------------------------------------ frame

        public void Tick(float dt)
        {
            _t += dt;
            if (_shakeT >= 0f)
            {
                _shakeT += dt;
                float s = Mathf.Sin(_shakeT * 30f) * 1.6f * Mathf.Clamp01(1f - _shakeT / 0.9f);
                _palms.localRotation = Quaternion.Euler(0, 0, s * 0.3f);
                if (_shakeT > 0.9f) { _shakeT = -1f; _palms.localRotation = Quaternion.identity; }
            }
            for (int i = _fronds.Count - 1; i >= 0; i--)
            {
                var f = _fronds[i];
                if (f.t < 1f) f.t = Mathf.Min(1f, f.t + dt / 0.35f);
                if (f.dying)
                {
                    f.fade -= dt / 0.3f;
                    if (f.fade <= 0f) { Object.Destroy(f.sr.gameObject); _fronds.RemoveAt(i); continue; }
                }
                else if (f.fade < 1f) f.fade = Mathf.Min(1f, f.fade + dt / 0.3f);
                Place(f);
            }
            for (int i = _life.Count - 1; i >= 0; i--) if (!_life[i](dt)) _life.RemoveAt(i);
            _climberL?.Tick(dt);
            _climberR?.Tick(dt);
            if (_grandpa != null && _helpT >= 0f)
            {
                _helpT += dt;
                float k = Mathf.Clamp01(_helpT / 0.6f);
                float outK = _helpOutT >= 0f ? Mathf.Clamp01((_helpOutT += dt) / 0.6f) : 0f;
                float hop = Mathf.Abs(Mathf.Sin(_helpT * 12f)) * 6f * (k < 1f || outK > 0f ? 1f : 0.2f);
                _grandpa.transform.localPosition = BoardSpace.ToWorld(Mathf.Lerp(-60, 42, Ease.OutBack(k)) - outK * 120f, 640 - hop, 0.1f);
                _umSaad.transform.localPosition = BoardSpace.ToWorld(Mathf.Lerp(450, 348, Ease.OutBack(k)) + outK * 120f, 640 - hop, 0.1f);
                if (outK >= 1f) _helpT = -1f;
            }
        }
    }
}
