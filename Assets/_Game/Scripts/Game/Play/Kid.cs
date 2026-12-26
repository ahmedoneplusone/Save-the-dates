using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.UI;
using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// The kid at the launch spot, built from the concept's dress-up layers so every look from محل الشكل shows in play.
    /// Code-driven moves: breathing, a ready crouch while aiming, a hop and lean on each kick, a trot when he walks, a cheer and a shock.
    /// Also draws the aim ribbon with its contact ball, the pull band, the last kick's line and the ball-count bubble.
    /// </summary>
    public sealed class KidView
    {
        // The little kid of 1.1 is back (the developer's choice after 1.2's teen): a big head on a small body.
        internal const float KidScale = 0.46f;           // his size in play on the dress-up canvas (0.4 in 1.1; bigger so his face reads)
        const float NeckY = 1.3475f;            // where his head turns, his collar: 539 px above the feet pivot, 400 px a unit
        const float ShoulderX = 0.265f, ShoulderY = 1.285f;   // where his front arm turns (dress-up canvas units from the feet)
        const float PouchRim = 0.615f;          // the pouch picture's pivot (its middle); its rim is PouchLip above that
        const float PouchLip = 0.185f;
        const float FootDX = 21f;               // the ball waits just right of his right shoe (board units from his middle)
        readonly GameRules _r;
        readonly Transform _root, _kid, _body, _arm, _head, _face;
        // where he looks (board point, or none for straight ahead) and the eased face offset and head tilt that show it
        Vector2? _lookAt;
        Vector2 _look;
        readonly Dictionary<string, SpriteRenderer> _parts = new Dictionary<string, SpriteRenderer>();
        readonly WeaponRig _rig;                 // his arms and weapon with a نبّاطة or a bow
        float _footDX = FootDX;                  // where the shots leave from his middle: his right foot, or in front of him
        readonly Transform _bubble;
        readonly TextMesh _count;
        // the aim: a ribbon from the ball to the first contact (a dark edge for contrast on bright skies, a soft warm glow
        // and a white core, all tapering and fading along it), light beads flowing along it toward the target, and a
        // see-through ball where the first ball will touch. It draws out when the aim starts and zips away on the kick.
        readonly LineRenderer _aimEdge, _aimGlow, _aimCore, _lastLine, _pullEdge, _pullBand;
        readonly SpriteRenderer _ring, _ringGlow, _pullRing, _pullKnob;
        readonly List<SpriteRenderer> _beads = new List<SpriteRenderer>();
        readonly Vector3[] _buf = new Vector3[512];
        readonly Gradient _grad = new Gradient();
        readonly GradientColorKey[] _gc2 = new GradientColorKey[2];
        readonly GradientAlphaKey[] _ga3 = new GradientAlphaKey[3], _ga5 = new GradientAlphaKey[5];
        readonly Keyframe[] _wk2 = new Keyframe[2], _wk3 = new Keyframe[3];
        readonly AnimationCurve _wc = new AnimationCurve();
        float _pathLen, _firstLen, _reveal, _ringPop, _fireT = -1f;
        bool _guideOn, _pullOn;
        readonly List<Vec2> _path = new List<Vec2>();
        readonly List<Vec2> _ghostPath = new List<Vec2>();
        bool _ghostOn;
        // ready while he aims: crouched into the kick and leaning over the ball, quivering more the further the pull stretches
        bool _ready;
        float _readyK, _tension;
        float _x, _fromX, _toX, _walkT = 1f, _t;
        float _kickT = 1f, _cheerT = -1f, _shockT = -1f, _shakeT = -1f;
        bool _hidden;
        // the Flash kick: while the stream of balls leaves, his kicking leg (from the knee down) goes far too fast to see.
        // It swings about the knee once for every ball, with fading copies trailing it over a smeared arc of trouser, shoe
        // and sole; little bolts of lightning jump about round it, and he leans back off it, shuddering
        const float KneeX = 0.1775f, KneeY = 0.5625f;   // the knee, up under the thobe (dress-up canvas units from the feet)
        const float LegScale = 1.5f;                    // the blurred leg is drawn half as big again; its foot still meets the ground
        readonly Transform _kickLeg;
        readonly SpriteRenderer[] _legBlur = new SpriteRenderer[7];
        readonly SpriteRenderer[] _bolts = new SpriteRenderer[4];
        readonly SpriteRenderer _legSmear;
        bool _kicking, _kickPose;       // _kickPose: the body is the football pose (one leg, the other drawn by the Flash kick)
        float _flashT = -1f, _flashK, _legPh, _boltT;
        // catching dates: he holds the hem of his thobe up as a pouch and runs under the falling dates
        readonly SpriteRenderer _pouch, _pouchHand;
        readonly List<SpriteRenderer> _pouchDates = new List<SpriteRenderer>();
        float _chaseX = float.NaN, _chaseSpeed, _catchK, _pouchPunch = 1f, _runT;
        bool _catching;
        int _inPouch;
        public const float CatchArm = -30f;       // the thumbs-up arm swings down, then the arm holding the hem takes over
        public const float PouchDX = 0f;          // the pouch's centre, from the body's centre (board units)
        public const float PouchY = 690f;         // its rim, where dates drop in
        bool _hem, _weaponOn;                     // the hem arm is showing; a نبّاطة or bow is in his hands this level
        string _colour = "white";                 // the thobe's colour, for the arm sprites

        public KidView(Transform parent, GameRules r)
        {
            _r = r;
            _root = new GameObject("Kid and aim").transform;
            _root.SetParent(parent, false);
            _kid = new GameObject("Kid").transform;
            _kid.SetParent(_root, false);
            _body = new GameObject("Body").transform;
            _body.SetParent(_kid, false);
            _body.localScale = new Vector3(KidScale, KidScale, 1);
            string[] layers = { "shadow", "body", "scarf", "head_back", "head_base", "hair", "face", "bandaid", "head_front", "agal", "glasses", "arm" };
            // the head turns on the neck and the face slides across it, so he can look at the ball
            _head = new GameObject("Head pivot").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(0, NeckY, 0);
            _face = new GameObject("Face").transform;
            _face.SetParent(_head, false);
            for (int i = 0; i < layers.Length; i++)
            {
                Transform holder = _body;
                bool face = layers[i] == "face" || layers[i] == "glasses" || layers[i] == "bandaid";   // the plaster sits on his cheek
                bool head = face || layers[i].StartsWith("head") || layers[i] == "hair" || layers[i] == "agal";
                if (layers[i] == "arm")
                {
                    _arm = new GameObject("Arm pivot").transform;
                    _arm.SetParent(_body, false);
                    _arm.localPosition = new Vector3(ShoulderX, ShoulderY, 0);   // the front shoulder, in the dress-up canvas (world units at scale 1)
                    holder = _arm;
                }
                else if (head) holder = face ? _face : _head;
                var sr = Art.SpriteObj(layers[i], holder, null, Color.white, 40 + i);
                if (layers[i] == "arm") sr.transform.localPosition = new Vector3(-ShoulderX, -ShoulderY, 0);
                else if (head) sr.transform.localPosition = new Vector3(0, -NeckY, 0);
                _parts[layers[i]] = sr;
            }
            // the back of a غترة or شماغ hangs down his back: behind the body, over the shadow (it used to cover his chest)
            _parts["shadow"].sortingOrder = 39;
            _parts["head_back"].sortingOrder = 40;
            // the lifted hem with the dates in it, drawn on the dress-up canvas like the other layers
            // (dress-up canvas: 400 px per unit, origin at the feet; the pouch's pivot is the middle of its rim, PouchRim up;
            // the dates sit behind its front, under the arm that holds the hem)
            var dateSprite = Sprites.Get("play/coin");
            float[] dx = { -0.15f, 0.13f, -0.05f, 0.21f, 0.03f };
            for (int i = 0; i < 5; i++)
            {
                var d = Art.SpriteObj("Pouch date " + i, _body, dateSprite, Color.white, 45);
                d.transform.localPosition = new Vector3(dx[i] * 1.5f, PouchRim + PouchLip + 0.02f + (i % 2) * 0.025f, 0);
                d.transform.localRotation = Quaternion.Euler(0, 0, (i - 2) * -10f);
                d.transform.localScale = new Vector3(0.6f, 0.6f, 1);
                d.enabled = false;
                _pouchDates.Add(d);
            }
            _pouch = Art.SpriteObj("Pouch", _body, Sprites.Get("shop/parts/thobe_pouch"), Color.white, 46);
            _pouch.transform.localPosition = new Vector3(0, PouchRim, 0);
            // his right hand (in the body layer) holds the left corner of the hem: drawn again over the pouch
            _pouchHand = Art.SpriteObj("Hem hand", _pouch.transform, Art.Disc(), new Color32(232, 171, 128, 255), 53);
            _pouchHand.transform.localPosition = new Vector3(-0.41f, PouchLip - 0.02f, 0);
            _pouchHand.transform.localScale = new Vector3(0.62f, 0.62f, 1);
            _pouch.gameObject.SetActive(false);
            // the Flash kick's leg, in front of the thobe and of the ball at his foot (its picture fades in below the knee, so it seems to come out
            // from under the hem): the smeared arc, the trailing copies, the leg itself, then the lightning
            _kickLeg = new GameObject("Kick leg").transform;
            _kickLeg.SetParent(_body, false);
            _kickLeg.localPosition = new Vector3(KneeX, KneeY, 0);
            _kickLeg.localScale = new Vector3(LegScale, LegScale, 1);
            _legSmear = Art.SpriteObj("Kick smear", _kickLeg, Sprites.Get("shop/parts/kick_smear"), Color.white, 57);
            _legSmear.enabled = false;
            var legSprite = Sprites.Get("shop/parts/kick_leg");
            for (int i = 0; i < _legBlur.Length; i++)
            {
                _legBlur[i] = Art.SpriteObj("Kick leg " + i, _kickLeg, legSprite, Color.white, i == 0 ? 59 : 58);
                _legBlur[i].enabled = false;
            }
            var boltSprite = Sprites.Get("shop/parts/kick_bolt");
            for (int i = 0; i < _bolts.Length; i++)
            {
                _bolts[i] = Art.SpriteObj("Kick bolt " + i, _kickLeg, boltSprite, Color.white, 59);
                _bolts[i].enabled = false;
            }
            // the نبّاطة or bow: his arms, the weapon and the bag he wears (none with the football)
            _rig = new WeaponRig(_root, _kid, _body);

            _bubble = new GameObject("Ball count").transform;
            _bubble.SetParent(_root, false);
            Art.SpriteObj("Bubble", _bubble, Sprites.Get("play/ball_count_bubble"), Color.white, 60);
            _count = Art.Label("Count", _bubble, "", 13f * BoardSpace.Scale, Color.white, 61);

            // the aim ribbon, back to front: the dark edge, the warm glow, the white core (widths in board units at the ball)
            _aimEdge = Line("Aim edge", Art.LineMat(false), 31, 9f);
            _aimGlow = Line("Aim glow", Art.LineMat(true), 32, 24f);
            _aimCore = Line("Aim core", Art.LineMat(false), 33, 5.5f);
            var soft = Art.SoftDisc();
            for (int i = 0; i < 28; i++)
            {
                var b = Art.SpriteObj("Aim bead " + i, _root, soft, Color.white, 34);
                b.gameObject.SetActive(false);
                _beads.Add(b);
            }
            // the see-through ball at the first contact: a warm glow and an outline as big as the ball
            _ringGlow = Art.SpriteObj("Aim contact glow", _root, soft, Color.white, 34);
            _ringGlow.gameObject.SetActive(false);
            _ring = Art.SpriteObj("Aim contact", _root, Art.Ring((float)r.BallRadius + 1.4f, 1.8f), Color.white, 35);
            _ring.gameObject.SetActive(false);
            // the last kick's line: thin and faint, fading out along it
            _lastLine = Line("Last kick", Art.LineMat(false), 30, 2.8f);
            _lastLine.widthCurve = new AnimationCurve(new Keyframe(0f, 1f, -0.6f, -0.6f), new Keyframe(1f, 0.4f, -0.6f, -0.6f));
            var faint = new Color(1f, 0.97f, 0.88f);
            var lastGrad = new Gradient();
            lastGrad.SetKeys(new[] { new GradientColorKey(faint, 0f), new GradientColorKey(faint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.1f), new GradientAlphaKey(0f, 1f) });
            _lastLine.colorGradient = lastGrad;
            // the pull while aiming, like a نبّاطة's rubber: a ring where the finger came down, a band to a knob at the finger
            _pullRing = Art.SpriteObj("Pull start", _root, Sprites.Get("play/aim_ring"), Color.white, 36);
            _pullRing.gameObject.SetActive(false);
            var taper = new AnimationCurve(new Keyframe(0f, 1f, -0.45f, -0.45f), new Keyframe(1f, 0.55f, -0.45f, -0.45f));
            _pullEdge = Line("Pull edge", Art.LineMat(false), 36, 11f);
            _pullEdge.widthCurve = taper;
            _pullBand = Line("Pull band", Art.LineMat(false), 37, 7f);
            _pullBand.widthCurve = taper;
            _pullKnob = Art.SpriteObj("Pull knob", _root, Art.Disc(), Color.white, 38);
            _pullKnob.gameObject.SetActive(false);
            Dress(new Profile());
            Light();
        }

        // ------------------------------------------------------------------ looks

        static readonly Dictionary<string, string> ThobePart = new Dictionary<string, string>
        {
            { "thobe_white", "white" }, { "thobe_sukkari", "sugar" }, { "thobe_grey", "grey" },
            { "thobe_navy", "navy" }, { "thobe_brown", "brown" }, { "thobe_green", "green" },
        };

        // the pouch is the thobe's own cloth: its colour, sampled from each body sprite
        static readonly Dictionary<string, Color32> PouchTint = new Dictionary<string, Color32>
        {
            { "white", new Color32(255, 255, 255, 255) }, { "sugar", new Color32(250, 240, 222, 255) }, { "grey", new Color32(211, 216, 226, 255) },
            { "navy", new Color32(72, 88, 130, 255) }, { "brown", new Color32(163, 125, 94, 255) }, { "green", new Color32(48, 166, 109, 255) },
        };

        public void Dress(Profile p) => Dress(p, p.hero);

        public void Dress(Profile p, Hero who)
        {
            var w = p.Wearing(who);
            Dance = Dances.Current(p);
            Dress(w.thobe, w.head, w.glasses, w.hair);
        }

        // رؤيا (update 1.7): her layers are named roya_* (Tools/roya); the body, arms, faces and kicking leg follow her جلابية
        bool _roya;
        string Pre => _roya ? "roya_" : "";

        public void Dress(string thobe, string head, string glasses, string hair)
        {
            _roya = Looks.IsRoya(thobe);
            if (_roya) { DressRoya(thobe, head, glasses, hair); return; }
            string colour = ThobePart.TryGetValue(thobe ?? "", out var c) ? c : "white";
            _pouchTint = PouchTint.TryGetValue(colour, out var tint) ? (Color)tint : Color.white;
            _colour = colour;
            _rig.SetCloth(_pouchTint, SleeveShade.TryGetValue(colour, out var shade) ? (Color)shade : new Color(0.86f, 0.89f, 0.94f));
            SetBody();
            Set("shadow", "shop/parts/shadow");
            Set("head_base", "shop/parts/head_base");
            Set("face", "shop/parts/face_default");
            _faceShown = "face_default";
            SetLeg();
            string wrap = head == "head_shmagh" || head == "head_shmagh_iqal" ? "shemagh" : head == "head_ghutra" || head == "head_ghutra_iqal" ? "ghutra" : null;
            Set("head_back", wrap != null ? "shop/parts/headwear_" + wrap + "_back" : null);
            Set("head_front", wrap != null ? "shop/parts/headwear_" + wrap + "_front" : head == "head_taqiya" ? "shop/parts/headwear_taqiyah" : null);
            Set("agal", head == "head_shmagh_iqal" || head == "head_ghutra_iqal" ? "shop/parts/headwear_agal" : null);
            string cut = Looks.HairDrawn(head, hair).Replace("hair_", "");
            Set("hair", wrap != null ? "shop/parts/hair_fringe" : "shop/parts/hair_" + cut);
            Set("scarf", null);        // the little kid ties his شماغ round his waist (it is in the body picture)
            Set("bandaid", null);
            string g = glasses == "glasses_round" ? "round" : glasses == "glasses_sun" ? "sun" : glasses == "glasses_color" ? "colour" : glasses == "glasses_stars" ? "stars" : null;
            Set("glasses", g != null ? "shop/parts/glasses_" + g : null);
        }

        void DressRoya(string dress, string head, string glasses, string hair)
        {
            var parts = KidPortrait.RoyaParts(dress, head, glasses, hair);
            string colour = KidPortrait.Colour(dress);
            _colour = colour;
            _pouchTint = RoyaCloth.TryGetValue(colour, out var cloth) ? (Color)cloth : Color.white;
            _rig.SetCloth(_pouchTint, RoyaShade.TryGetValue(colour, out var shade) ? (Color)shade : new Color(0.76f, 0.2f, 0.42f));
            SetBody();
            Set("shadow", "shop/parts/shadow");
            Set("head_base", "shop/parts/head_base");
            Set("face", "shop/parts/roya_face_default");
            _faceShown = "face_default";
            SetLeg();
            Set("head_back", "shop/parts/" + parts[3]);
            Set("hair", parts[5] != null ? "shop/parts/" + parts[5] : null);
            Set("head_front", parts[8] != null ? "shop/parts/" + parts[8] : null);
            Set("agal", null);
            Set("scarf", null);
            Set("bandaid", null);
            Set("glasses", parts[10] != null ? "shop/parts/" + parts[10] : null);
        }

        // her جلابيات: the cloth (the pouch and the sleeves that reach for her tool) and its shade (the sleeves' edge)
        static readonly Dictionary<string, Color32> RoyaCloth = new Dictionary<string, Color32>
        {
            { "pink", new Color32(226, 69, 127, 255) }, { "purple", new Color32(106, 63, 181, 255) }, { "teal", new Color32(23, 163, 152, 255) },
            { "yellow", new Color32(255, 201, 60, 255) }, { "sadu", new Color32(244, 230, 204, 255) }, { "green", new Color32(28, 140, 78, 255) },
        };
        static readonly Dictionary<string, Color32> RoyaShade = new Dictionary<string, Color32>
        {
            { "pink", new Color32(194, 52, 106, 255) }, { "purple", new Color32(85, 48, 154, 255) }, { "teal", new Color32(17, 128, 119, 255) },
            { "yellow", new Color32(239, 174, 31, 255) }, { "sadu", new Color32(179, 38, 46, 255) }, { "green", new Color32(21, 114, 63, 255) },
        };

        // the kicking leg: his grey trouser and red shoe, or her trouser in her جلابية's shade and white shoe
        void SetLeg()
        {
            var s = Sprites.Get(_roya ? "shop/parts/roya_kick_leg_" + _colour : "shop/parts/kick_leg");
            if (s == null) return;
            foreach (var g in _legBlur) g.sprite = s;
        }

        // the edge of the sleeves that reach for a نبّاطة or bow, so they show over his thobe: the thobe's accent on the
        // light ones, its shade on the dark ones (as in the shop's thobe icons)
        static readonly Dictionary<string, Color32> SleeveShade = new Dictionary<string, Color32>
        {
            { "white", new Color32(180, 188, 212, 255) }, { "sugar", new Color32(191, 169, 132, 255) }, { "grey", new Color32(138, 146, 166, 255) },
            { "navy", new Color32(54, 67, 104, 255) }, { "brown", new Color32(132, 97, 72, 255) }, { "green", new Color32(37, 135, 87, 255) },
        };

        // with a نبّاطة or bow his arms are the rig's (the body without its arms), except while he holds his hem up
        bool Armless => _weaponOn && !_hem;

        void SetBody()
        {
            string body = "shop/parts/" + Pre + "body_" + _colour;
            // on both feet, except while the Flash kick draws his kicking leg: the plain body is the football pose, its back
            // leg hidden behind the thobe, so between kicks he stood on one leg (رؤيا always stands on both)
            if (!_roya && !_kickPose && Sprites.Get(body + "_stand") != null && !Armless) body += "_stand";
            Set("body", Armless && Sprites.Get(body + "_armless") != null ? body + "_armless" : body);
            _rig.SetBodySprite(_parts["body"].sprite);
            SetArm();
        }

        // the thumbs-up arm, or the arm that comes down to hold the hem while he catches dates
        void SetArm() => Set("arm", Armless ? null : "shop/parts/" + Pre + "arm_front_" + _colour);

        // his face: the big grin, but while he aims and shoots he concentrates (narrowed eyes under lowered brows, the tip
        // of his tongue out at the corner), and at full stretch he shuts one eye to sight along the shot (Tools/kid/focus_face.py)
        string _faceShown = "face_default";
        void SetFace(string face)
        {
            if (face == _faceShown) return;
            _faceShown = face;
            Set("face", "shop/parts/" + Pre + face);
        }

        void Set(string layer, string sprite)
        {
            var sr = _parts[layer];
            sr.sprite = sprite != null ? Sprites.Get(sprite) : null;
            sr.enabled = sr.sprite != null;
        }

        // ------------------------------------------------------------------ state

        public void Begin(double launchX, Weapon weapon, string weaponId = null, string ammoId = null, Gear gear = Gear.Pebbles)
        {
            _hidden = false;
            _root.gameObject.SetActive(true);
            _rig.Begin(weapon, weaponId, ammoId, gear, KidScale);
            _weaponOn = _rig.On;
            _footDX = _weaponOn ? -4f : FootDX;          // the shots leave from in front of his tummy, a little left of his middle
            _hem = false;
            _kickPose = false;
            SetBody();
            _kickT = 1f; _cheerT = _shockT = _shakeT = -1f;
            _kicking = _kickPose = false; _flashT = -1f; _flashK = 0f; _legPh = 0f; _boltT = 0f;
            foreach (var g in _legBlur) g.enabled = false;
            foreach (var b in _bolts) b.enabled = false;
            _legSmear.enabled = false;
            _ready = false; _readyK = 0f; _tension = 0f;
            _catching = false; _catchK = 0f; _inPouch = 0;
            _look = Vector2.zero;
            _lookAt = null;
            var dateSprite = Sprites.Get(Meta.Seasons.Green(Meta.Seasons.Now) ? "play/date_green" : "play/coin");
            foreach (var d in _pouchDates) d.sprite = dateSprite;
            SnapTo(launchX);
            HideGuide();
            Light();
            _bubble.gameObject.SetActive(!Guest);
        }

        /// <summary>Behind the kid who is playing (the other one, running in to cheer).</summary>
        public void Behind(int by)
        {
            // each part moves back by itself: inside a SortingGroup the head and the hair were not drawn (seen in the cloud pictures)
            foreach (var r in _root.GetComponentsInChildren<Renderer>(true)) r.sortingOrder -= by;
        }

        public void Hide()
        {
            _hidden = true;
            _root.gameObject.SetActive(false);
        }

        public void SetBalls(int n) => _count.text = Ar.Times(n);

        public void WalkTo(double x)
        {
            _fromX = _x;
            _toX = (float)x;
            _walkT = Mathf.Abs(_toX - _fromX) < 0.5f ? 1f : 0f;
        }

        public void SnapTo(double x)
        {
            _x = _fromX = _toX = (float)x;
            _walkT = 1f;
            _chaseX = float.NaN;
            Place(0);
        }

        public void Kick() { _kickT = 0f; }
        /// <summary>A ball has just left his foot (on while more of this kick are still to go): the Flash kick runs while they do.</summary>
        public void SetKicking(bool on)
        {
            _kicking = on;
            _flashT = Mathf.Max(_flashT, 0.14f);
            _legPh = 0.45f;                       // his foot is at the top of its swing as each ball leaves
            if (_weaponOn) _rig.Shot();           // the pouch or string snaps forward
        }
        public void Cheer() { _cheerT = 0f; }

        /// <summary>The win dance to do on Cheer (Dances): 0 the hop, 1 العرضة, 2 السامري, 3 اللفّة, 4 قفزة الكورة.</summary>
        public int Dance;

        void TickDance(float t, ref float lean, ref float sx, ref float sy, ref float arm, ref float hop)
        {
            float env = Mathf.Clamp01(1.6f - t * 0.4f);        // all of them settle down after about four seconds
            switch (Dance)
            {
                case 1:
                    // العرضة: the arm up as if holding the cane high, swaying side to side on the drum, a lift on each beat
                    arm = 26f + Mathf.Sin(t * 5f) * 6f;
                    lean += Mathf.Sin(t * 3.2f) * 7f * env;
                    hop += Mathf.Abs(Mathf.Sin(t * 3.2f)) * 5f * env;
                    sy *= 1f - 0.03f * Mathf.Abs(Mathf.Cos(t * 3.2f)) * env;
                    break;
                case 2:
                {
                    // السامري: knees dip on every clap, rocking forward and back
                    float beat = Mathf.Abs(Mathf.Sin(t * 6f));
                    sy *= 1f - 0.07f * beat * env;
                    sx *= 1f + 0.04f * beat * env;
                    lean += Mathf.Sin(t * 3f) * 5f * env;
                    arm = 6f + 14f * beat;
                    break;
                }
                case 3:
                {
                    // اللفّة: a full turn in the air, then two little hops
                    const float spin = 0.9f;
                    if (t < spin)
                    {
                        float k = t / spin;
                        sx *= Mathf.Cos(k * Mathf.PI * 2f);
                        hop += Mathf.Sin(k * Mathf.PI) * 18f;
                        arm = 24f;
                    }
                    else
                    {
                        hop += Mathf.Abs(Mathf.Sin((t - spin) * 7f)) * 8f * env;
                        arm = 18f + Mathf.Sin(t * 14f) * 8f;
                    }
                    break;
                }
                case 4:
                {
                    // قفزة الكورة: a crouch, one big jump with both arms up, a squashy landing, then a wave
                    if (t < 0.3f) { float k = t / 0.3f; sy *= 1f - 0.12f * k; sx *= 1f + 0.06f * k; arm = 4f; }
                    else if (t < 1f)
                    {
                        float k = (t - 0.3f) / 0.7f;
                        hop += Mathf.Sin(k * Mathf.PI) * 44f;
                        sy *= 1f + 0.07f * Mathf.Sin(k * Mathf.PI);
                        sx *= 1f - 0.04f * Mathf.Sin(k * Mathf.PI);
                        arm = 32f;
                        lean += Mathf.Sin(k * Mathf.PI * 2f) * 4f;
                    }
                    else if (t < 1.2f) { float k = (t - 1f) / 0.2f; float sq = Mathf.Sin(k * Mathf.PI); sy *= 1f - 0.1f * sq; sx *= 1f + 0.06f * sq; arm = 20f; }
                    else { hop += Mathf.Abs(Mathf.Sin((t - 1.2f) * 6f)) * 5f * env; arm = 22f + Mathf.Sin(t * 12f) * 10f; }
                    break;
                }
                default:
                    hop += Mathf.Abs(Mathf.Sin(t * 7f)) * 12f * env;
                    arm = 18f + Mathf.Sin(t * 14f) * 8f;
                    break;
            }
        }
        public void Shock() { _shockT = 0f; }
        public void ShakePalm() { _shakeT = 0f; }
        public void Idle() { _cheerT = _shockT = _exciteT = -1f; }
        public float X => _x;
        /// <summary>The middle of his body (board units), where he stands.</summary>
        public float BodyX => Middle;
        /// <summary>The mouth of the مخباة or جعبة he wears (world), or zero with the football.</summary>
        public Vector3 BagWorld => _rig.BagWorld;
        /// <summary>A حصاة or arrow went back into his bag.</summary>
        public void BagBump() => _rig.Bump();
        /// <summary>From the launch point to where his weapon lets the shots go (board units; zero with the football).</summary>
        public Vector2 ShotOffset(Vec2 launch) =>
            _weaponOn && _rig.Shown ? new Vector2((float)(_rig.ShotOrigin.X - launch.X), (float)(_rig.ShotOrigin.Y - launch.Y)) : Vector2.zero;
        /// <summary>The نبّاطة or bow points this way (the guide does this while he aims; a kick without one, too).</summary>
        public void AimAt(Vec2 start, Vec2 dir) => _rig.Aim(start, dir);

        // ------------------------------------------------------------------ catching dates

        /// <summary>The middle of the thobe pouch (board units), wherever he is.</summary>
        public float PouchX => Middle + PouchDX;
        public bool Catching => _catching;
        public bool Running => !float.IsNaN(_chaseX);

        /// <summary>Run (not walk) toward x at this speed, board units per second.</summary>
        public void Chase(float x, float speed)
        {
            _chaseX = Mathf.Clamp(x, (float)_r.MinLaunchX, (float)_r.MaxLaunchX);
            _chaseSpeed = speed;
            _walkT = 1f;
        }

        public void StopChase() => _chaseX = float.NaN;

        /// <summary>Hold the hem up as a pouch (or let it drop).</summary>
        public void SetCatching(bool on) => _catching = on;

        /// <summary>A date dropped into the pouch: it bounces and fills up a little.</summary>
        public void Caught()
        {
            _inPouch++;
            _pouchPunch = 0f;
        }

        public void EmptyPouch() => _inPouch = 0;

        /// <summary>A combo tier: a hop for tier 1, two big jumps for tier 2, three jumps with a wiggle for tier 3.</summary>
        public void Excite(int tier) { _exciteT = 0f; _exciteTier = Mathf.Clamp(tier, 1, 3); }
        float _exciteT = -1f;
        int _exciteTier;

        // idling (update 1.7): while the player waits on the aim, every few seconds the kid does something small: looks over
        // at the goat and back, bounces on his toes, stretches, sways, or (empty-handed) waves at the goat. Anything else that
        // happens cuts it short.
        enum IdleMove { None, Look, Bounce, Stretch, Sway, Wave }
        IdleMove _idle;
        float _idleWait = 4f, _idleT;
        static readonly System.Random IdleRng = new System.Random();
        public float GoatX = 26f;                 // where the goat is (board x), for a look or a wave her way

        void TickIdle(float dt, bool allowed, ref float bob, ref float lean, ref float sx, ref float sy, ref float arm, ref float hop, ref Vector2 lookWant)
        {
            bool busy = !allowed || _readyK > 0f || _walkT < 1f || !float.IsNaN(_chaseX) || _catchK > 0f || _kickT < 1f
                        || _cheerT >= 0f || _shockT >= 0f || _exciteT >= 0f || _shakeT >= 0f;
            if (busy) { _idle = IdleMove.None; _idleWait = Mathf.Max(_idleWait, 3f); return; }
            if (_idle == IdleMove.None)
            {
                _idleWait -= dt;
                if (_idleWait > 0f) return;
                var moves = _weaponOn ? new[] { IdleMove.Look, IdleMove.Bounce, IdleMove.Stretch, IdleMove.Sway }
                                      : new[] { IdleMove.Look, IdleMove.Bounce, IdleMove.Stretch, IdleMove.Sway, IdleMove.Wave };
                _idle = moves[IdleRng.Next(moves.Length)];
                _idleT = 0f;
            }
            _idleT += dt;
            const float dur = 1.6f;
            float k = Mathf.Clamp01(_idleT / dur), env = Mathf.Sin(k * Mathf.PI);
            switch (_idle)
            {
                case IdleMove.Look:
                    // a glance at the goat, a beat, then up at the dates, then back
                    lookWant = k < 0.5f ? new Vector2(Mathf.Sign(GoatX - _x), -0.35f).normalized : new Vector2(0f, 1f);
                    break;
                case IdleMove.Bounce:
                    hop += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 5f * env;
                    sy *= 1f + 0.03f * Mathf.Sin(k * Mathf.PI * 6f) * env;
                    break;
                case IdleMove.Stretch:
                    sy *= 1f + 0.06f * env;
                    sx *= 1f - 0.03f * env;
                    arm = Mathf.Max(arm, 22f * env);
                    lookWant = new Vector2(0f, 0.8f * env);
                    break;
                case IdleMove.Sway:
                    lean += Mathf.Sin(k * Mathf.PI * 4f) * 6f * env;
                    bob += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4f)) * 2f * env;
                    break;
                case IdleMove.Wave:
                    arm = Mathf.Max(arm, 16f + Mathf.Sin(_idleT * 18f) * 10f) * env;
                    lookWant = new Vector2(Mathf.Sign(GoatX - _x), -0.2f).normalized;
                    break;
            }
            if (_idleT >= dur) { _idle = IdleMove.None; _idleWait = 4f + (float)IdleRng.NextDouble() * 4f; }
        }

        public void Tick(float dt, bool showArrows)
        {
            if (_hidden) return;
            _t += dt;
            float bob = 0f, lean = 0f, sx = 1f, sy = 1f, arm = 0f, hop = 0f;
            Vector2 idleLook = Vector2.zero;
            if (_walkT < 1f)
            {
                _walkT = Mathf.Min(1f, _walkT + dt / Mathf.Max(0.25f, Mathf.Abs(_toX - _fromX) / 260f));
                _x = Mathf.Lerp(_fromX, _toX, Ease.InOutQuad(_walkT));
                hop = Mathf.Abs(Mathf.Sin(_walkT * Mathf.PI * 4f)) * 4f;
                lean = Mathf.Sign(_toX - _fromX) * -4f;
            }
            if (!float.IsNaN(_chaseX))
            {
                // a quick trot: little hops, leaning into the run
                float d = _chaseX - _x, step = _chaseSpeed * dt;
                if (Mathf.Abs(d) <= step) { _x = _chaseX; _chaseX = float.NaN; }
                else
                {
                    _x += Mathf.Sign(d) * step;
                    _runT += dt * (_chaseSpeed / 60f);
                    hop = Mathf.Abs(Mathf.Sin(_runT * Mathf.PI)) * 5f;
                    lean = Mathf.Sign(d) * -7f;
                }
            }
            _catchK = Mathf.MoveTowards(_catchK, _catching ? 1f : 0f, dt * 7f);
            // breathing
            sy *= 1f + 0.012f * Mathf.Sin(_t * 2.4f);
            // ready: he sinks into a crouch over the ball (settling with a little dip), leans over it with his arm out for
            // balance, and quivers as the pull stretches; the kick springs out of it
            _readyK = Mathf.MoveTowards(_readyK, _ready && _kickT >= 1f ? 1f : 0f, dt * (_ready ? 5.5f : 9f));
            if (_readyK > 0f)
            {
                float rk = _ready ? Ease.OutBack(_readyK, 2.2f) : _readyK;
                sy *= 1f - 0.075f * rk;
                sx *= 1f + 0.045f * rk;
                lean += -4.5f * rk + Mathf.Sin(_t * 43f) * 0.9f * _tension * _readyK;
                arm += 11f * rk;
            }
            if (_kickT < 1f)
            {
                _kickT = Mathf.Min(1f, _kickT + dt / 0.32f);
                float k = _kickT;
                lean += k < 0.3f ? Mathf.Lerp(0, 7f, k / 0.3f) : Mathf.Lerp(7f, 0, Ease.OutCubic((k - 0.3f) / 0.7f));
                sy *= k < 0.2f ? Mathf.Lerp(1f, 0.93f, k / 0.2f) : Mathf.Lerp(0.93f, 1f, Ease.OutBack((k - 0.2f) / 0.8f));
                sx *= 2f - sy;
                arm = Mathf.Sin(k * Mathf.PI) * 12f;
            }
            if (_kicking) _flashT = 0.14f; else if (_flashT > 0f) _flashT -= dt;
            bool flash = _flashT > 0f && !_weaponOn;
            _flashK = Mathf.MoveTowards(_flashK, flash ? 1f : 0f, dt * (flash ? 18f : 9f));
            if (_kickPose != _flashK > 0f) { _kickPose = _flashK > 0f; SetBody(); }
            if (_flashK > 0f)
            {
                // one swing a ball: back down, then up and out in under half the gap between two balls, to where the next ball leaves
                _legPh += dt / (float)_r.StreamGap;
                float saw = _legPh - Mathf.Floor(_legPh);
                bool fwd = saw < 0.45f;
                float sw = fwd ? Ease.OutCubic(saw / 0.45f) : 1f - Ease.InOutQuad((saw - 0.45f) / 0.55f);
                float ang = Mathf.Lerp(-20f, 135f, sw);
                for (int i = 0; i < _legBlur.Length; i++)
                {
                    var g = _legBlur[i];
                    g.enabled = true;
                    // the copies trail the leg, each fainter than the one before
                    g.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(ang + (fwd ? -1f : 1f) * i * 15f, -32f, 146f));
                    g.color = new Color(1f, 1f, 1f, (i == 0 ? 1f : 0.5f * Mathf.Pow(0.7f, i - 1)) * _flashK);
                }
                _legSmear.enabled = true;
                _legSmear.color = new Color(1f, 1f, 1f, (0.82f + 0.18f * Mathf.Sin(_t * 71f)) * _flashK);
                _legSmear.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 53f) * 3f);
                // lightning: little bolts jump to new places round the foot's arc many times a second
                _boltT -= dt;
                if (_boltT <= 0f)
                {
                    _boltT = 0.045f;
                    for (int i = 0; i < _bolts.Length; i++)
                    {
                        float a = UnityEngine.Random.Range(-25f, 145f), rad = UnityEngine.Random.Range(0.4f, 0.6f);
                        var bt = _bolts[i].transform;
                        bt.localPosition = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * rad, -Mathf.Cos(a * Mathf.Deg2Rad) * rad, 0);
                        bt.localRotation = Quaternion.Euler(0, 0, a + UnityEngine.Random.Range(-35f, 35f));     // along the arc, more or less
                        float bs = UnityEngine.Random.Range(1f, 1.6f);
                        bt.localScale = new Vector3(bs, UnityEngine.Random.value < 0.5f ? bs : -bs, 1f);
                        _bolts[i].enabled = UnityEngine.Random.value < 0.8f;
                    }
                }
                foreach (var b in _bolts) b.color = new Color(1f, 1f, 1f, _flashK);
                lean += (4.5f + Mathf.Sin(_t * 67f) * 1.1f) * _flashK;      // leaning back off the kicking leg, shuddering
                sy *= 1f + 0.014f * Mathf.Sin(_t * 59f) * _flashK;
                arm = Mathf.Max(arm, (15f + 5f * Mathf.Sin(_t * 38f)) * _flashK);
            }
            else if (_legSmear.enabled)
            {
                foreach (var g in _legBlur) g.enabled = false;
                foreach (var b in _bolts) b.enabled = false;
                _legSmear.enabled = false;
            }
            if (_cheerT >= 0f)
            {
                _cheerT += dt;
                TickDance(_cheerT, ref lean, ref sx, ref sy, ref arm, ref hop);
            }
            if (_shockT >= 0f)
            {
                _shockT += dt;
                lean += Mathf.Sin(_shockT * 40f) * 4f * Mathf.Clamp01(1f - _shockT);
                hop += _shockT < 0.25f ? Mathf.Sin(_shockT / 0.25f * Mathf.PI) * 10f : 0f;
                arm = -10f;
            }
            if (_exciteT >= 0f)
            {
                _exciteT += dt;
                float dur = 0.45f + 0.35f * _exciteTier;
                if (_exciteT > dur) _exciteT = -1f;
                else
                {
                    float k = _exciteT / dur;
                    hop += Mathf.Abs(Mathf.Sin(k * Mathf.PI * _exciteTier)) * (7f + 6f * _exciteTier);
                    arm = Mathf.Max(arm, 12f + 9f * Mathf.Sin(_exciteT * 20f));
                    lean += Mathf.Sin(_exciteT * 16f) * 2.5f * (_exciteTier - 1);
                    float squash = 1f + 0.05f * Mathf.Sin(k * Mathf.PI * _exciteTier * 2f);
                    sy *= squash;
                    sx *= 2f - squash;
                }
            }
            if (_shakeT >= 0f)
            {
                _shakeT += dt;
                lean += Mathf.Sin(_shakeT * 30f) * 6f * Mathf.Clamp01(1f - _shakeT / 0.9f);
                if (_shakeT > 0.9f) _shakeT = -1f;
            }
            // the pouch: in while catching (his left arm comes down to hold the hem), a bounce for every date
            bool hem = _catchK > 0.5f;
            if (hem != _hem)
            {
                _hem = hem;
                SetBody();
            }
            if (_catchK > 0f)
            {
                arm = Mathf.Lerp(arm, CatchArm, Ease.InOutQuad(_catchK));     // his thumbs-up arm comes down to the hem's other end
                if (!_pouch.gameObject.activeSelf) _pouch.gameObject.SetActive(true);
                // waiting for a date is something you can see: knees bent, the hem held out wide, up on his toes under it,
                // and the whole pouch sags and springs (with a little hop) every time one drops in
                _pouchPunch = Mathf.Min(1f, _pouchPunch + dt / 0.3f);
                float drop = Mathf.Sin(_pouchPunch * Mathf.PI) * (1f - _pouchPunch);
                float punch = 1f + 0.26f * drop;
                float k = Ease.OutBack(_catchK, 1.6f) * 1.3f;
                _pouch.transform.localScale = new Vector3(k * (2f - punch), k * punch, 1);
                sy *= 1f - (0.06f + 0.07f * drop) * _catchK;
                sx *= 1f + (0.04f + 0.05f * drop) * _catchK;
                lean += 3f * _catchK;
                if (float.IsNaN(_chaseX)) hop += Mathf.Abs(Mathf.Sin(_t * 8f)) * 2.5f * _catchK;
                hop += 5f * drop;
                _pouch.color = new Color(_pouchTint.r, _pouchTint.g, _pouchTint.b, Mathf.Clamp01(_catchK * 2f));
            }
            else if (_pouch.gameObject.activeSelf) _pouch.gameObject.SetActive(false);
            int heap = _catchK > 0.5f ? Mathf.Min(_pouchDates.Count, (_inPouch + 1) / 2) : 0;
            for (int i = 0; i < _pouchDates.Count; i++) if (_pouchDates[i].enabled != i < heap) _pouchDates[i].enabled = i < heap;
            TickIdle(dt, showArrows, ref bob, ref lean, ref sx, ref sy, ref arm, ref hop, ref idleLook);
            SetFace(_kicking || _flashK > 0.2f ? "face_focus" : _readyK > 0.35f ? (_tension > 0.8f ? "face_focus2" : "face_focus") : "face_default");
            // the look: his face slides toward what he watches (the ball in the air, the aim, the dates) and the head tilts after it
            Vector2 want = Vector2.zero;
            if (_lookAt.HasValue)
            {
                var eyes = new Vector2(Middle, 610f);   // board units
                Vector2 d = _lookAt.Value - eyes;
                d.y = -d.y;                                                      // board y grows downwards
                if (d.sqrMagnitude > 1f) want = d.normalized;
            }
            if (_idle != IdleMove.None && idleLook != Vector2.zero) want = idleLook;
            _look = Vector2.Lerp(_look, want, 1f - Mathf.Exp(-dt * 9f));
            _face.localPosition = new Vector3(_look.x * 0.075f, _look.y * 0.05f, 0);
            _head.localRotation = Quaternion.Euler(0, 0, -_look.x * 6f);
            _body.localScale = new Vector3(KidScale * sx, KidScale * sy, 1);
            _kid.localRotation = Quaternion.Euler(0, 0, lean);
            _arm.localRotation = Quaternion.Euler(0, 0, arm);
            Place(hop + bob);
            if (_weaponOn) _rig.Tick(dt, _ready, _tension, _kicking, (float)_r.StreamGap, Mathf.Clamp01(arm / 18f), !_hem);
            if (_guideOn || _fireT >= 0f) DrawGuide(dt);
        }

        /// <summary>Watch a board point (the flying balls, the aim, the pouch), or look ahead with null.</summary>
        public void LookAt(Vector2? boardPoint) => _lookAt = boardPoint;

        Color _pouchTint = Color.white;

        /// <summary>The other kid, who only runs in to cheer: no ball count, and he may come from outside the frame.</summary>
        public bool Guest;
        float Middle => Guest ? _x - _footDX : Mathf.Clamp(_x - _footDX, 36, 354);

        /// <summary>The light of the hour on the kid (Lit): every part takes its colour, the outer ones its lit edge too.</summary>
        void Light()
        {
            foreach (var sr in _kid.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string n = sr.name;
                bool flat = n == "face" || n == "glasses" || n == "bandaid" || n == "shadow" || n == "Hem hand" || n.StartsWith("Pouch date");
                if (sr.sharedMaterial == Art.Unlit) sr.sharedMaterial = flat ? Lit.Plain : Lit.Edge;
            }
        }

        void Place(float lift)
        {
            // the ball waits at his right foot; near the walls he stays fully on screen
            float body = Middle;
            _kid.localPosition = BoardSpace.ToWorld(body, 722 - lift, -0.2f);
            // the ball count by the ball at his foot; with a نبّاطة or bow on his left, by the مخباة at his hip (clear of the
            // جعبة on his back; on his other side near the wall)
            float bx, by;
            if (!_weaponOn) { bx = Mathf.Clamp(_x + 38, 40, 350); by = 684f; }
            else { bx = body - 46f < 40f ? body + 48f : body - 46f; by = 696f; }
            _bubble.localPosition = BoardSpace.ToWorld(bx, by, -0.35f);
        }

        // ------------------------------------------------------------------ aim guide

        const float Step = 6f;      // the ribbon is resampled every 6 board units, so its taper and fades stay smooth

        LineRenderer Line(string name, Material mat, int order, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = false;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 5;
            lr.numCornerVertices = 4;
            lr.widthMultiplier = width * BoardSpace.Scale;
            lr.sortingOrder = order;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = 0;
            lr.enabled = false;
            return lr;
        }

        /// <summary>World points every Step along a path, from distance a to b (board units), into _buf; returns how many.</summary>
        int Resample(List<Vec2> path, float a, float b, float z)
        {
            int n = 0;
            float run = 0f;
            for (int seg = 0; seg + 1 < path.Count && n < _buf.Length - 1; seg++)
            {
                Vec2 p = path[seg], q = path[seg + 1];
                float len = (float)(q - p).Length;
                if (len < 1e-4f) continue;
                if (run + len < a) { run += len; continue; }
                Vec2 u = (q - p).Normalized;
                float end = Mathf.Min(len, b - run);
                for (float s = Mathf.Max(0f, a - run); s < end && n < _buf.Length - 1; s += Step) _buf[n++] = BoardSpace.ToWorld(p + u * s, z);
                run += len;
                if (run >= b) { _buf[n++] = BoardSpace.ToWorld(p + u * end, z); return n; }
            }
            if (n > 0) _buf[n++] = BoardSpace.ToWorld(path[path.Count - 1], z);
            return n;
        }

        /// <summary>The point at distance s along the aim path, and the way the ball is going there.</summary>
        Vec2 PointAt(float s, out Vec2 dir)
        {
            float run = 0f;
            for (int seg = 0; seg + 1 < _path.Count; seg++)
            {
                Vec2 p = _path[seg], q = _path[seg + 1];
                float len = (float)(q - p).Length;
                if (run + len >= s || seg + 2 >= _path.Count)
                {
                    dir = len > 1e-4f ? (q - p).Normalized : new Vec2(0, -1);
                    return p + dir * Mathf.Clamp(s - run, 0f, len);
                }
                run += len;
            }
            dir = new Vec2(0, -1);
            return _path.Count > 0 ? _path[0] : new Vec2(0, 0);
        }

        /// <summary>
        /// Aim along dir: the ribbon from the ball to the first contact (and on past the next one with the sunglasses),
        /// tapering and fading along it, with light flowing along it toward the see-through ball at the contact.
        /// </summary>
        public void ShowGuide(BallSim sim, Vec2 start, Vec2 dir, int extraBounces)
        {
            sim.TraceGuide(start, dir, extraBounces, _path);
            _rig.Aim(start, dir);
            _pathLen = 0f;
            for (int i = 0; i + 1 < _path.Count; i++) _pathLen += (float)(_path[i + 1] - _path[i]).Length;
            _firstLen = _path.Count >= 2 ? (float)(_path[1] - _path[0]).Length : 0f;
            if (!_guideOn || _fireT >= 0f) { _reveal = 0f; _ringPop = 0f; }    // a new aim draws out from his foot
            _guideOn = true;
            _fireT = -1f;
        }

        public void HideGuide()
        {
            _guideOn = false;
            _fireT = -1f;
            ShowRibbon(false);
        }

        /// <summary>The kick: the ribbon zips away toward the first contact as the balls set off along it.</summary>
        public void FireGuide()
        {
            if (!_guideOn) return;
            _guideOn = false;
            _fireT = 0f;
        }

        void ShowRibbon(bool on)
        {
            _aimEdge.enabled = on;
            _aimGlow.enabled = on;
            _aimCore.enabled = on;
            if (on) return;
            foreach (var b in _beads) if (b.gameObject.activeSelf) b.gameObject.SetActive(false);
            if (_ring.gameObject.activeSelf) _ring.gameObject.SetActive(false);
            if (_ringGlow.gameObject.activeSelf) _ringGlow.gameObject.SetActive(false);
        }

        void DrawGuide(float dt)
        {
            float from = 0f, fade = 1f;
            if (_fireT >= 0f)
            {
                _fireT += dt / 0.16f;
                if (_fireT >= 1f) { _fireT = -1f; ShowRibbon(false); return; }
                from = Ease.OutCubic(_fireT) * _firstLen;      // the tail chases the balls to the first contact
                fade = 1f - _fireT * _fireT;
            }
            else _reveal = Mathf.Min(1f, _reveal + dt / 0.15f);
            float to = Ease.OutCubic(_reveal) * _pathLen;
            int n = to - from > 1f ? Resample(_path, from, to, -0.3f) : 0;
            if (n < 2) { ShowRibbon(false); return; }
            ShowRibbon(true);
            float vis = to - from;
            float f1 = Mathf.Clamp01((_firstLen - from) / vis);   // the first contact, as a fraction of the visible ribbon
            float fin = Mathf.Min(f1 * 0.5f, 14f / vis);          // its first 14 units come out from under the ball
            bool more = f1 < 0.98f;                               // with the sunglasses it carries on past it, dimmer
            if (more)
            {
                float s1 = -0.45f / Mathf.Max(f1, 0.01f), s2 = -0.2f / Mathf.Max(1f - f1, 0.01f);
                _wk3[0] = new Keyframe(0f, 1f, s1, s1);
                _wk3[1] = new Keyframe(f1, 0.55f, s1, s2);
                _wk3[2] = new Keyframe(1f, 0.35f, s2, s2);
                _wc.keys = _wk3;
            }
            else
            {
                _wk2[0] = new Keyframe(0f, 1f, -0.45f, -0.45f);
                _wk2[1] = new Keyframe(1f, 0.55f, -0.45f, -0.45f);
                _wc.keys = _wk2;
            }
            Ribbon(_aimEdge, n, new Color(0.1f, 0.05f, 0.09f), 0.32f, 0.22f, 0.13f, fin, f1, more, fade);
            Ribbon(_aimGlow, n, new Color(1f, 0.84f, 0.48f), 0.42f, 0.24f, 0.1f, fin, f1, more, fade);
            Ribbon(_aimCore, n, Color.white, 0.9f, 0.68f, 0.4f, fin, f1, more, fade);
            Beads(to, fade);
            Contact(to, fade, dt);
        }

        void Ribbon(LineRenderer lr, int n, Color c, float a0, float a1, float a2, float fin, float f1, bool more, float fade)
        {
            lr.positionCount = n;
            lr.SetPositions(_buf);
            lr.widthCurve = _wc;
            _gc2[0] = new GradientColorKey(c, 0f);
            _gc2[1] = new GradientColorKey(c, 1f);
            if (more)
            {
                _ga5[0] = new GradientAlphaKey(0f, 0f);
                _ga5[1] = new GradientAlphaKey(a0 * fade, fin);
                _ga5[2] = new GradientAlphaKey(a1 * fade, f1);
                _ga5[3] = new GradientAlphaKey(a2 * fade, f1 + 0.01f);
                _ga5[4] = new GradientAlphaKey(0f, 1f);
                _grad.SetKeys(_gc2, _ga5);
            }
            else
            {
                _ga3[0] = new GradientAlphaKey(0f, 0f);
                _ga3[1] = new GradientAlphaKey(a0 * fade, fin);
                _ga3[2] = new GradientAlphaKey(a1 * fade, 1f);
                _grad.SetKeys(_gc2, _ga3);
            }
            lr.colorGradient = _grad;
        }

        /// <summary>Soft streaks of light riding the ribbon toward the target, every 52 units, at 170 units a second.</summary>
        void Beads(float to, float fade)
        {
            int k = 0;
            if (_fireT < 0f)
            {
                const float gap = 52f, speed = 170f, start = 12f;
                for (float s = start + Mathf.Repeat(_t * speed, gap); s < to - 6f && k < _beads.Count; s += gap)
                {
                    Vec2 p = PointAt(s, out Vec2 dir);
                    bool first = s <= _firstLen;
                    float a = (first ? 0.95f : 0.4f) * Mathf.Clamp01((s - start) / 28f) * Mathf.Clamp01((to - 6f - s) / 28f) * fade;
                    float w = first ? Mathf.Lerp(1f, 0.6f, s / Mathf.Max(1f, _firstLen)) : 0.45f;
                    var bead = _beads[k++];
                    if (!bead.gameObject.activeSelf) bead.gameObject.SetActive(true);
                    bead.transform.localPosition = BoardSpace.ToWorld(p, -0.31f);
                    Vector2 wd = BoardSpace.DirToWorld(dir);
                    bead.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(wd.y, wd.x) * Mathf.Rad2Deg);
                    bead.transform.localScale = new Vector3(0.74f * w, 0.36f * w, 1);    // a soft streak about 24 x 12 units
                    bead.color = new Color(1f, 0.95f, 0.78f, a);
                }
            }
            for (; k < _beads.Count; k++) if (_beads[k].gameObject.activeSelf) _beads[k].gameObject.SetActive(false);
        }

        /// <summary>The see-through ball at the first contact: it pops in when the ribbon reaches it and breathes gently.</summary>
        void Contact(float to, float fade, float dt)
        {
            bool on = _path.Count >= 2 && to >= _firstLen - 0.5f;
            if (_ring.gameObject.activeSelf != on) { _ring.gameObject.SetActive(on); _ringGlow.gameObject.SetActive(on); }
            if (!on) return;
            _ringPop = Mathf.Min(1f, _ringPop + dt / 0.2f);
            float pop = _fireT >= 0f ? 1f + 0.3f * _fireT : Mathf.Lerp(0.55f, 1f, Ease.OutBack(_ringPop, 2.4f));
            float pulse = 1f + 0.045f * Mathf.Sin(_t * 7f);
            Vector3 at = BoardSpace.ToWorld(_path[1], -0.3f);
            _ring.transform.localPosition = at;
            _ring.transform.localScale = new Vector3(pop * pulse, pop * pulse, 1);
            _ring.color = new Color(1f, 1f, 1f, 0.92f * fade);
            _ringGlow.transform.localPosition = at;
            float g = pop * (1.05f + 0.1f * Mathf.Sin(_t * 7f));
            _ringGlow.transform.localScale = new Vector3(g, g, 1);
            _ringGlow.color = new Color(1f, 0.9f, 0.62f, 0.42f * fade);
        }

        /// <summary>
        /// The pull while aiming, like a نبّاطة's rubber: a ring where the finger came down and a band to a knob at the
        /// finger, thinning and warming as it stretches. Dim while the pull is still too short (or upwards) to be a kick;
        /// once it is one, he stands ready over the ball.
        /// </summary>
        public void ShowPull(Vec2 start, Vec2 finger, bool armed, float tension)
        {
            _pullOn = true;
            _ready = armed;
            _tension = armed ? Mathf.Clamp01(tension) : 0f;
            float a = armed ? 0.9f : 0.4f;
            Color band = armed ? Color.Lerp(new Color(1f, 0.98f, 0.92f), new Color(1f, 0.67f, 0.3f), _tension) : new Color(0.93f, 0.93f, 0.96f);
            if (!_pullRing.gameObject.activeSelf) _pullRing.gameObject.SetActive(true);
            _pullRing.transform.localPosition = BoardSpace.ToWorld(start, -0.3f);
            _pullRing.transform.localScale = new Vector3(0.7f, 0.7f, 1);
            _pullRing.color = new Color(1f, 1f, 1f, a * 0.85f);
            _buf[0] = BoardSpace.ToWorld(start, -0.3f);
            _buf[1] = BoardSpace.ToWorld(finger, -0.3f);
            float w = Mathf.Lerp(7f, 4f, _tension) * BoardSpace.Scale;     // a rubber band thins as it stretches
            PullLine(_pullEdge, new Color(0.1f, 0.05f, 0.09f), a * 0.3f, w * 1.6f);
            PullLine(_pullBand, band, a, w);
            if (!_pullKnob.gameObject.activeSelf) _pullKnob.gameObject.SetActive(true);
            _pullKnob.transform.localPosition = BoardSpace.ToWorld(finger, -0.31f);
            float k = 0.3f + 0.06f * _tension;
            _pullKnob.transform.localScale = new Vector3(k, k, 1);
            _pullKnob.color = new Color(band.r, band.g, band.b, a);
        }

        void PullLine(LineRenderer lr, Color c, float a, float width)
        {
            lr.positionCount = 2;
            lr.SetPositions(_buf);
            lr.widthMultiplier = width;
            _gc2[0] = new GradientColorKey(c, 0f);
            _gc2[1] = new GradientColorKey(c, 1f);
            _ga3[0] = new GradientAlphaKey(a * 0.45f, 0f);
            _ga3[1] = new GradientAlphaKey(a * 0.75f, 0.5f);
            _ga3[2] = new GradientAlphaKey(a, 1f);
            _grad.SetKeys(_gc2, _ga3);
            lr.colorGradient = _grad;
            lr.enabled = true;
        }

        public void HidePull()
        {
            _ready = false;
            if (!_pullOn) return;
            _pullOn = false;
            _pullRing.gameObject.SetActive(false);
            _pullEdge.enabled = false;
            _pullBand.enabled = false;
            _pullKnob.gameObject.SetActive(false);
        }

        /// <summary>The last kick's line, thin and fading, from where the balls wait now: aim the next one from it.</summary>
        public void ShowGhost(BallSim sim, Vec2 start, Vec2 dir)
        {
            // up to 180 units along the path (off a wall if it meets one first), so a shot hugging a wall still shows
            sim.TraceGuide(start, dir, 1, _ghostPath);
            int n = Resample(_ghostPath, 16f, 180f, -0.25f);
            if (n < 2) { HideGhost(); return; }
            _lastLine.positionCount = n;
            _lastLine.SetPositions(_buf);
            if (!_lastLine.enabled) _lastLine.enabled = true;
            _ghostOn = true;
        }

        public void HideGhost()
        {
            if (!_ghostOn) return;
            _lastLine.enabled = false;
            _ghostOn = false;
        }
    }
}
