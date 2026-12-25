using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// The loader's close-up on the way to the map: the kid from the chest up, in the player's look, reaches into a
    /// خوص basket, picks a date, eyes it, pops it in, chews with his cheeks puffing side to side, and grins.
    ///
    /// One timeline (<see cref="Play"/>, t in seconds) drives a small rig. The head layers turn, bob and squash on the
    /// neck. The front arm is two bones (upper arm and forearm) plus a hand, posed by keys: each key is solved by IK so
    /// the hand lands in the basket and the date in his open mouth, and the joint angles are eased between keys so the
    /// arm swings in arcs instead of sliding. The upper arm shortens as it comes towards us (foreshortening). The arm
    /// goes behind the basket's front wall to dip in, and in front of it to rest on the rim. Faces swap on cue.
    ///
    /// Everything is placed in the kit's concept units (Tools/teen/kit.py: a 440 x 800 canvas, feet at 220, 758), with the 1.1 little kid's points: the
    /// shot is a circle of radius 265 around (228, 340). The art is Tools/teen/bust.py (Resources/Art/loader) plus the
    /// dress-up layers under shop/parts.
    /// </summary>
    public sealed class KidBust : VisualElement
    {
        /// <summary>How long the moment lasts, in seconds (the loader holds this long, then fades while he grins).</summary>
        public const float Duration = 1.42f;

        // the shot
        const float ViewX = 228f, ViewY = 340f, ViewR = 265f;
        const float RoyaViewY = 335f, RoyaViewR = 310f;   // hers from a little further back: her bun was cut by the circle's edge
        // points of the kit the rig turns about
        static readonly Vector2 Shoulder = new Vector2(283f, 452f), Neck = new Vector2(220.6f, 437f), HeadAt = new Vector2(220.6f, 333f);
        static readonly Vector2 Mouth = new Vector2(224f, 408f), BasketAt = new Vector2(311f, 516f);
        const float Upper = 96f, Fore = 86f, Pinch = 44f;     // bone lengths; the held date's centre along the hand
        // cues (seconds)
        const float TPick = 0.345f, TGlint = 0.5f, TNear = 0.70f, TIn = 0.775f, TPop = 0.78f, TYum = 1.14f;
        static readonly float[] ChewSounds = { 0.86f, 0.98f, 1.1f };
        static readonly (float at, string face)[] Faces =
        {
            (0f, "smirk"), (0.07f, "look"), (0.46f, "eager"), (0.62f, "aah"), (TPop, "chew1"), (0.9f, "chew2"), (1.02f, "chew1"), (TYum, "yum"),
        };
        // the head: t, turn (degrees), dx, dy (concept units), sx, sy
        static readonly float[,] HeadKeys =
        {
            { 0f, 0f, 0f, 0f, 1f, 1f },
            { 0.14f, 3.5f, 1f, 3f, 1f, 1f },          // looks down at the basket
            { 0.42f, 4f, 1f, 3.5f, 1f, 1f },
            { 0.6f, -1f, 0f, -1f, 1f, 1f },           // follows the date up
            { 0.72f, -3f, 0f, -3f, 1f, 1.01f },       // head back, mouth wide
            { TPop, -3f, 0f, -3f, 1f, 1.01f },
            { 0.82f, -1.5f, 0f, 1.5f, 1.05f, 0.94f }, // the bite squashes him
            { 0.89f, 0f, 0f, 0f, 0.99f, 1.015f },
            { 1.14f, 0f, 0f, 0f, 1f, 1f },
            { 1.24f, 5f, 0f, -1.5f, 1.02f, 0.98f },   // the happy tilt
            { 1.7f, 4f, 0f, -1f, 1f, 1f },
        };

        enum Ease { Linear, InOut, In, Out }

        struct Key
        {
            public float t, s1, s2, hand;     // time, upper and fore squash (foreshortening), where the fingers point (deg)
            public Vector2 wrist;
            public Ease ease;                 // into the next key
            public float a1, a2;              // solved joint angles (deg)
        }

        readonly float _d, _k, _viewY;
        readonly VisualElement _kid, _head, _face, _basketBack, _basketFront, _arm, _upper, _fore, _date, _hand, _fx;
        readonly VisualElement _hairBack;     // رؤيا only: the back of her hair, behind the dress but moving with her head
        readonly Rays _rays;
        readonly Vector2 _upperO, _foreO, _dateO, _handO;
        readonly Key[] _keys;
        string _faceShown, _handShown;
        readonly bool _roya;                  // رؤيا: her faces and sleeves (loader/roya_*)
        bool _armFront;                       // built behind the basket's front wall; Play(0) brings it in front
        float _t = -1f;
        Vector2 _dateC;

        public KidBust(Profile p, float diameter)
        {
            _d = diameter;
            _viewY = p.IsRoya ? RoyaViewY : ViewY;
            _k = diameter / (2f * (p.IsRoya ? RoyaViewR : ViewR));
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0; style.top = 0; style.width = _d; style.height = _d;

            var w = p.Wearing();
            var parts = KidPortrait.Parts(w.thobe, w.head, w.glasses, w.hair);
            string colour = KidPortrait.Colour(w.thobe);
            _roya = p.IsRoya;
            string pre = _roya ? "roya_" : "";
            _rays = new Rays(_d);
            Add(_rays);
            _kid = Layer(this);
            Vector2 n = UI(Neck);
            // Slot 3 sits behind the body either way. His is the back of a شماغ, which hangs down his back and stays
            // put; hers is the back of her hair (or of a شيلة), which is on her head, so it gets its own layer that
            // takes the head's turn, bob and squash (update 1.7: her braids and curls stood still while she chewed).
            if (_roya)
            {
                _hairBack = Layer(_kid);
                _hairBack.style.transformOrigin = new TransformOrigin(n.x, n.y);
                Canvas(parts[3], _hairBack);
            }
            else Canvas(parts[3], _kid);
            Canvas(parts[1], _kid);                 // body: legs, thobe, his right arm
            Canvas(parts[2], _kid);                 // the شماغ over his shoulder (none when he wears one)
            _head = Layer(_kid);
            _head.style.transformOrigin = new TransformOrigin(n.x, n.y);
            Canvas(parts[4], _head);                // head
            Canvas(parts[5], _head);                // hair
            _face = Box("loader/" + pre + "face_smirk", _head, new Rect(105.7f, 235.4f, 235.1f, 195.9f));
            _faceShown = "smirk";
            Canvas(parts[7], _head);                // the plaster
            Canvas(parts[8], _head);                // front of the head wear, or the cap
            Canvas(parts[9], _head);                // عقال
            Canvas(parts[10], _head);               // glasses
            var basket = new Rect(BasketAt.x - 112f, BasketAt.y - 56f, 224f, 190f);
            _basketBack = Box("loader/basket_back", this, basket);
            _arm = Layer(this);
            _basketFront = Box("loader/basket_front", this, basket);
            _upper = Bone("loader/" + pre + "arm_upper_" + colour, new Rect(-21f, -21f, 42f, Upper + 42f), out _upperO);
            _fore = Bone("loader/" + pre + "arm_fore_" + colour, new Rect(-22f, -21f, 44f, Fore + 36f), out _foreO);
            _date = Bone("loader/date", new Rect(-11f, Pinch - 15f, 22f, 30f), out _dateO);
            _hand = Bone("loader/hand_open", new Rect(-22f, -10f, 44f, 50f), out _handO);
            _handShown = "open";
            _fx = Layer(this);
            _keys = MakeKeys();
            // load the pictures it swaps to now, so the first run has no hitch half way
            foreach (var f in Faces) Sprites.Get("loader/" + pre + "face_" + f.face);
            Sprites.Get("loader/hand_pinch");
            Play(0f);
        }

        // ------------------------------------------------------------------ building

        Vector2 UI(Vector2 c) => new Vector2((c.x - ViewX) * _k + _d / 2f, (c.y - _viewY) * _k + _d / 2f);

        VisualElement Layer(VisualElement parent)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.style.position = Position.Absolute;
            v.style.left = 0; v.style.top = 0; v.style.width = _d; v.style.height = _d;
            parent.Add(v);
            return v;
        }

        static void SetSprite(VisualElement v, string path)
        {
            var s = Sprites.Get(path);
            v.style.backgroundImage = s != null ? new StyleBackground(s) : new StyleBackground();
        }

        /// <summary>A picture covering a rectangle of the concept canvas.</summary>
        VisualElement Box(string path, VisualElement parent, Rect c)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            SetSprite(v, path);
            Vector2 tl = UI(c.position);
            v.style.position = Position.Absolute;
            v.style.left = tl.x; v.style.top = tl.y;
            v.style.width = c.width * _k; v.style.height = c.height * _k;
            parent.Add(v);
            return v;
        }

        /// <summary>A dress-up layer: the shared 192 x 320 canvas, which the kit maps from concept units at 0.42 around the feet.</summary>
        void Canvas(string part, VisualElement parent)
        {
            if (part == null) return;
            Box("shop/parts/" + part, parent, new Rect(220f + (139f - 235f) / 0.42f, 758f + (245f - 546f) / 0.42f, 192f / 0.42f, 320f / 0.42f));
        }

        /// <summary>A bone: its picture spans the rectangle c around the joint (concept units); it turns about the joint.</summary>
        VisualElement Bone(string path, Rect c, out Vector2 origin)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            SetSprite(v, path);
            v.style.position = Position.Absolute;
            v.style.left = 0; v.style.top = 0;
            v.style.width = c.width * _k; v.style.height = c.height * _k;
            origin = new Vector2(-c.x * _k, -c.y * _k);
            v.style.transformOrigin = new TransformOrigin(origin.x, origin.y);
            _arm.Add(v);
            return v;
        }

        void SetBone(VisualElement v, Vector2 origin, Vector2 jointC, float deg, float squash)
        {
            Vector2 j = UI(jointC);
            v.style.translate = new Translate(j.x - origin.x, j.y - origin.y);
            v.style.rotate = new Rotate(deg - 90f);           // the pictures point down
            v.style.scale = new Scale(new Vector3(1f, squash, 1f));
        }

        // ------------------------------------------------------------------ the timeline

        static float Eased(Ease e, float k)
        {
            switch (e)
            {
                case Ease.InOut: return k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;
                case Ease.In: return k * k * k;
                case Ease.Out: return 1f - Mathf.Pow(1f - k, 3f);
                default: return k;
            }
        }

        struct HeadPose { public float rot, dx, dy, sx, sy; }

        static HeadPose HeadAtTime(float t)
        {
            int last = HeadKeys.GetLength(0) - 1, i = 0;
            while (i < last - 1 && t > HeadKeys[i + 1, 0]) i++;
            float u = Eased(Ease.InOut, Mathf.Clamp01((t - HeadKeys[i, 0]) / (HeadKeys[i + 1, 0] - HeadKeys[i, 0])));
            var h = new HeadPose
            {
                rot = Mathf.Lerp(HeadKeys[i, 1], HeadKeys[i + 1, 1], u),
                dx = Mathf.Lerp(HeadKeys[i, 2], HeadKeys[i + 1, 2], u),
                dy = Mathf.Lerp(HeadKeys[i, 3], HeadKeys[i + 1, 3], u),
                sx = Mathf.Lerp(HeadKeys[i, 4], HeadKeys[i + 1, 4], u),
                sy = Mathf.Lerp(HeadKeys[i, 5], HeadKeys[i + 1, 5], u),
            };
            if (t > 0.84f && t < 1.14f)        // chewing: the jaw works and the head bobs with it
            {
                float c = (t - 0.84f) / 0.12f;
                float w = Mathf.Sin(c * Mathf.PI * 2f) * Mathf.Sin(Mathf.Clamp01((t - 0.84f) / 0.3f) * Mathf.PI);
                h.dy += 1.3f * w; h.sy += 0.022f * w; h.sx -= 0.012f * w;
                h.rot += 1.4f * Mathf.Sin(c * Mathf.PI);
            }
            return h;
        }

        /// <summary>Breathing: the whole kid rises and falls a little (concept units).</summary>
        static Vector2 Breath(float t) => new Vector2(0f, 1.2f * Mathf.Sin(t * Mathf.PI * 2f * 0.85f));

        /// <summary>A point on his head (concept units) after the head's pose and the breathing.</summary>
        static Vector2 OnHead(Vector2 p, HeadPose h, Vector2 breath)
        {
            float r = h.rot * Mathf.Deg2Rad, x = (p.x - Neck.x) * h.sx, y = (p.y - Neck.y) * h.sy;
            return new Vector2(Neck.x + h.dx + breath.x + x * Mathf.Cos(r) - y * Mathf.Sin(r),
                               Neck.y + h.dy + breath.y + x * Mathf.Sin(r) + y * Mathf.Cos(r));
        }

        /// <summary>The wrist that puts the held date's centre at his mouth, pushed in by depth along the hand.</summary>
        static Vector2 WristAtMouth(float t, float handDeg, float depth)
        {
            Vector2 m = OnHead(Mouth, HeadAtTime(t), Breath(t));
            float a = handDeg * Mathf.Deg2Rad;
            return m - (Pinch - depth) * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        static Key K(float t, Vector2 wrist, float s1, float s2, float hand, Ease e) =>
            new Key { t = t, wrist = wrist, s1 = s1, s2 = s2, hand = hand, ease = e };

        static Key[] MakeKeys()
        {
            var near = WristAtMouth(TNear, -112f, -12f);
            var keys = new[]
            {
                K(0f, new Vector2(255f, 530f), 1f, 1f, 92f, Ease.InOut),           // resting on the rim
                K(0.21f, new Vector2(297f, 468f), 0.9f, 0.92f, 100f, Ease.In),     // up and over the dates
                K(0.33f, new Vector2(311f, 504f), 0.9f, 0.9f, 105f, Ease.Out),     // in among them
                K(0.45f, new Vector2(299f, 482f), 0.85f, 0.9f, 75f, Ease.InOut),   // out, with one
                K(TNear, near, 0.5f, 1f, -112f, Ease.InOut),                       // at his open mouth
                K(TIn, WristAtMouth(TIn, -110f, 5f), 0.48f, 1f, -110f, Ease.Out),  // popped in
                K(0.88f, Vector2.zero, 0.7f, 1f, -175f, Ease.InOut),               // the hand drops away
                K(1.15f, new Vector2(255f, 530f), 1f, 1f, 92f, Ease.Linear),       // back on the rim
            };
            keys[6].wrist = keys[5].wrist + new Vector2(26f, 44f);
            for (int i = 0; i < keys.Length; i++)
            {
                Vector2 s = Shoulder + Breath(keys[i].t);
                Solve(s, keys[i].wrist, Upper * keys[i].s1, Fore * keys[i].s2, out keys[i].a1, out keys[i].a2);
            }
            return keys;
        }

        /// <summary>Two-bone IK: the elbow always bends to the same side (out and down), so poses blend without flips.</summary>
        static void Solve(Vector2 s, Vector2 w, float l1, float l2, out float a1, out float a2)
        {
            Vector2 dv = w - s;
            float d0 = Mathf.Max(0.001f, dv.magnitude);
            float d = Mathf.Clamp(d0, Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.01f);
            Vector2 u = dv / d0;
            float a = (l1 * l1 - l2 * l2 + d * d) / (2f * d), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a));
            var e = new Vector2(s.x + u.x * a + u.y * h, s.y + u.y * a - u.x * h);
            a1 = Mathf.Atan2(e.y - s.y, e.x - s.x) * Mathf.Rad2Deg;
            a2 = Mathf.Atan2(w.y - e.y, w.x - e.x) * Mathf.Rad2Deg;
        }

        /// <summary>Pose everything for time t (seconds) and fire the cues passed since the last call.</summary>
        public void Play(float t)
        {
            // the head and the face
            HeadPose hp = HeadAtTime(t);
            Vector2 br = Breath(t);
            _kid.style.translate = new Translate(br.x * _k, br.y * _k);
            _head.style.translate = new Translate(hp.dx * _k, hp.dy * _k);
            _head.style.rotate = new Rotate(hp.rot);
            _head.style.scale = new Scale(new Vector3(hp.sx, hp.sy, 1f));
            if (_hairBack != null)
            {
                _hairBack.style.translate = _head.style.translate;
                _hairBack.style.rotate = _head.style.rotate;
                _hairBack.style.scale = _head.style.scale;
            }
            string face = Faces[0].face;
            foreach (var f in Faces) if (t >= f.at) face = f.face;
            if (face != _faceShown) { _faceShown = face; SetSprite(_face, "loader/" + (_roya ? "roya_" : "") + "face_" + face); }

            // the arm
            int i = 0;
            while (i < _keys.Length - 2 && t > _keys[i + 1].t) i++;
            Key a = _keys[i], b = _keys[i + 1];
            float u = Eased(a.ease, Mathf.Clamp01((t - a.t) / (b.t - a.t)));
            float s1 = Mathf.Lerp(a.s1, b.s1, u), s2 = Mathf.Lerp(a.s2, b.s2, u);
            float a1 = Mathf.LerpAngle(a.a1, b.a1, u), a2 = Mathf.LerpAngle(a.a2, b.a2, u), ah = Mathf.LerpAngle(a.hand, b.hand, u);
            Vector2 sh = Shoulder + br;
            Vector2 el = sh + Upper * s1 * Dir(a1);
            Vector2 wr = el + Fore * s2 * Dir(a2);
            SetBone(_upper, _upperO, sh, a1, s1);
            SetBone(_fore, _foreO, el, a2, s2);
            SetBone(_hand, _handO, wr, ah, 1f);
            SetBone(_date, _dateO, wr, ah, 1f);
            _dateC = wr + Pinch * Dir(ah);
            bool holding = t >= TPick && t < TPop;
            _date.style.display = holding ? DisplayStyle.Flex : DisplayStyle.None;
            string hand = holding ? "pinch" : "open";
            if (hand != _handShown) { _handShown = hand; SetSprite(_hand, "loader/hand_" + hand); }
            // in front of the basket's front wall while it rests on the rim, behind it to dip in (switched when nothing overlaps)
            bool front = t < 0.2f || t >= TPop;
            if (front != _armFront)
            {
                _armFront = front;
                if (front) _arm.PlaceInFront(_basketFront); else _arm.PlaceBehind(_basketFront);
            }

            // the basket gives a little as he takes a date; the sun's rays turn slowly behind him
            float jig = t > 0.33f && t < 0.45f ? Mathf.Sin((t - 0.33f) / 0.12f * Mathf.PI) * 1.4f * _k : 0f;
            _basketBack.style.translate = new Translate(0, jig);
            _basketFront.style.translate = new Translate(0, jig);
            _rays.style.rotate = new Rotate(t * 14f);

            Cues(t, hp, br);
            _t = t;
        }

        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        bool Passed(float at, float t) => _t < at && t >= at;

        void Cues(float t, HeadPose hp, Vector2 br)
        {
            if (Passed(TPick, t)) Sound.I?.Play("eat_pick", 0.75f, Random.Range(0.96f, 1.05f), 0.02f);
            if (Passed(TGlint, t)) Glint(UI(_dateC + new Vector2(-4f, -8f)));
            if (Passed(TPop, t))
            {
                Sound.I?.Play("eat_bite", 0.9f, 1f, 0.02f);
                Sound.I?.Buzz(10);
                Crumbs(UI(OnHead(Mouth + new Vector2(0f, 6f), hp, br)));
            }
            foreach (float c in ChewSounds)
                if (Passed(c, t)) Sound.I?.Play("eat_chew", 0.6f, Random.Range(0.94f, 1.06f), 0.02f);
            if (Passed(TYum, t))
            {
                Sound.I?.Play("voice_yum", 1f, 1f, 0.02f);           // «يا الله!», delighted with the taste
                Sound.I?.Play("eat_yum", 0.6f, 1f, 0.02f);
                Vector2 head = OnHead(HeadAt, hp, br);
                Twinkle(UI(head + new Vector2(-150f, -100f)), 15f, 0f);
                Twinkle(UI(head + new Vector2(168f, -60f)), 19f, 0.07f);
                Twinkle(UI(head + new Vector2(158f, 70f)), 12f, 0.14f);
                Heart(UI(head + new Vector2(166f, 6f)));
            }
        }

        // ------------------------------------------------------------------ little extras

        void Glint(Vector2 at)
        {
            var g = new Sparkle(9f, Color.white);
            _fx.Add(g);
            g.Place(at);
            Anim.Run(0.26f, k =>
            {
                float s = Mathf.Sin(k * Mathf.PI);
                g.style.scale = new Scale(new Vector3(s, s, 1f));
                g.style.rotate = new Rotate(k * 90f);
            }, () => g.RemoveFromHierarchy(), 0f, g);
        }

        void Twinkle(Vector2 at, float size, float delay)
        {
            var g = new Sparkle(size, new Color(1f, 0.85f, 0.3f));
            g.style.scale = new Scale(Vector3.zero);
            _fx.Add(g);
            g.Place(at);
            Anim.Run(0.42f, k =>
            {
                float s = k < 0.35f ? Anim.OutBack(k / 0.35f, 2.5f) : 1f - Anim.InCubic((k - 0.35f) / 0.65f);
                g.style.scale = new Scale(new Vector3(s, s, 1f));
                g.style.rotate = new Rotate(k * 120f);
            }, () => g.RemoveFromHierarchy(), delay, g);
        }

        void Heart(Vector2 at)
        {
            var h = new HeartShape(14f, new Color(1f, 0.36f, 0.45f));
            h.style.opacity = 0;
            _fx.Add(h);
            h.Place(at);
            Anim.Run(0.6f, k =>
            {
                h.style.opacity = k < 0.2f ? k / 0.2f : 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
                h.style.translate = new Translate(at.x - 7f + Mathf.Sin(k * 9f) * 2f, at.y - 7f - 26f * Anim.OutCubic(k));
                float s = Mathf.LerpUnclamped(0.4f, 1f, Anim.OutBack(Mathf.Clamp01(k * 2.5f), 2.5f));
                h.style.scale = new Scale(new Vector3(s, s, 1f));
            }, () => h.RemoveFromHierarchy(), 0.05f, h);
        }

        void Crumbs(Vector2 at)
        {
            var colours = new[] { new Color(0.56f, 0.21f, 0.09f), new Color(0.78f, 0.42f, 0.2f), new Color(0.9f, 0.75f, 0.48f) };
            for (int i = 0; i < 4; i++)
            {
                var c = new VisualElement { pickingMode = PickingMode.Ignore };
                float size = Random.Range(2.2f, 3.4f);
                c.style.position = Position.Absolute;
                c.style.left = 0; c.style.top = 0;
                c.style.width = size; c.style.height = size;
                c.style.backgroundColor = colours[i % colours.Length];
                c.style.borderTopLeftRadius = c.style.borderTopRightRadius = c.style.borderBottomLeftRadius = c.style.borderBottomRightRadius = size / 2f;
                _fx.Add(c);
                float side = i % 2 == 0 ? -1f : 1f;
                float vx = side * Random.Range(10f, 34f), vy = Random.Range(-34f, -12f);
                Anim.Run(0.42f, k =>
                {
                    c.style.translate = new Translate(at.x + side * 6f + vx * k - size / 2f, at.y + vy * k + 120f * k * k - size / 2f);
                    c.style.opacity = 1f - k * k;
                }, () => c.RemoveFromHierarchy(), 0f, c);
            }
        }

        /// <summary>Soft rays behind him, turning slowly (drawn, so they stay sharp at any size).</summary>
        sealed class Rays : VisualElement
        {
            public Rays(float d)
            {
                pickingMode = PickingMode.Ignore;
                float r = d * 0.75f;
                style.position = Position.Absolute;
                style.left = d / 2f - r; style.top = d / 2f - r; style.width = 2f * r; style.height = 2f * r;
                style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    var c = new Vector2(r, r);
                    p.fillColor = new Color(1f, 1f, 1f, 0.28f);
                    const int n = 12;
                    for (int i = 0; i < n; i++)
                    {
                        float a0 = i * 360f / n;
                        p.BeginPath();
                        p.MoveTo(c);
                        p.Arc(c, r, a0, a0 + 11f);
                        p.ClosePath();
                        p.Fill();
                    }
                };
            }
        }

        /// <summary>A four-pointed twinkle.</summary>
        sealed class Sparkle : VisualElement
        {
            readonly float _s;

            public Sparkle(float size, Color colour)
            {
                _s = size;
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = 0; style.top = 0; style.width = size; style.height = size;
                style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    float h = _s / 2f;
                    var o = new Vector2(h, h);
                    p.fillColor = colour;
                    p.BeginPath();
                    p.MoveTo(o + new Vector2(0f, -h));
                    p.QuadraticCurveTo(o, o + new Vector2(h, 0f));
                    p.QuadraticCurveTo(o, o + new Vector2(0f, h));
                    p.QuadraticCurveTo(o, o + new Vector2(-h, 0f));
                    p.QuadraticCurveTo(o, o + new Vector2(0f, -h));
                    p.ClosePath();
                    p.Fill();
                };
            }

            public void Place(Vector2 centre) => style.translate = new Translate(centre.x - _s / 2f, centre.y - _s / 2f);
        }

        sealed class HeartShape : VisualElement
        {
            readonly float _s;

            public HeartShape(float size, Color colour)
            {
                _s = size;
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = 0; style.top = 0; style.width = size; style.height = size;
                style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    float s = _s;
                    p.fillColor = colour;
                    p.BeginPath();
                    p.MoveTo(new Vector2(0.5f * s, 0.92f * s));
                    p.BezierCurveTo(new Vector2(0.1f * s, 0.62f * s), new Vector2(-0.05f * s, 0.2f * s), new Vector2(0.3f * s, 0.12f * s));
                    p.BezierCurveTo(new Vector2(0.42f * s, 0.09f * s), new Vector2(0.5f * s, 0.2f * s), new Vector2(0.5f * s, 0.3f * s));
                    p.BezierCurveTo(new Vector2(0.5f * s, 0.2f * s), new Vector2(0.58f * s, 0.09f * s), new Vector2(0.7f * s, 0.12f * s));
                    p.BezierCurveTo(new Vector2(1.05f * s, 0.2f * s), new Vector2(0.9f * s, 0.62f * s), new Vector2(0.5f * s, 0.92f * s));
                    p.ClosePath();
                    p.Fill();
                };
            }

            public void Place(Vector2 centre) => style.translate = new Translate(centre.x - _s / 2f, centre.y - _s / 2f);
        }
    }
}
