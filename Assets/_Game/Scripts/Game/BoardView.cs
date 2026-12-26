using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>
    /// Draws the board pieces and plays their reactions: white flash, a nudge away from the ball,
    /// a small wobble and the number popping (values from the 120 fps plan, "Ball and hit feel"),
    /// plus the special pieces' own beats: nets, shields, bursts, doors, spins, sprouts and pickups.
    /// Placeholder art; each piece reads its state from the core every frame and animates the changes.
    /// </summary>
    public sealed class BoardView
    {
        readonly Transform _root;
        readonly Dictionary<int, PieceView> _views = new Dictionary<int, PieceView>();
        readonly Dictionary<int, int> _doorPairs = new Dictionary<int, int>();
        readonly List<Effect> _effects = new List<Effect>();
        GameRules _rules;
        Gear _gear;
        string _frame;
        // what the bunches sit in, by the region's art set (Regions): mud brick in نجد, palm weave in الأحساء (the farm and the
        // oasis), a date crate's wood in القصيم, sandstone in العلا
        static readonly string[] Frames = { null, "brick", "palm", "crate", "palm", "stone" };

        public BoardView(Transform parent)
        {
            _root = new GameObject("Board").transform;
            _root.SetParent(parent, false);
        }

        public void Build(Board board, Gear gear, int world = 0)
        {
            _frame = world > 0 ? Frames[Regions.Look(world)] : null;
            foreach (var v in _views.Values) Object.Destroy(v.Root);
            _views.Clear();
            foreach (var e in _effects) Object.Destroy(e.Go);
            _effects.Clear();
            _doorPairs.Clear();
            _rules = board.Rules;
            _gear = gear;
            foreach (var b in board.Blocks) Create(b, false);
        }

        void Create(Block b, bool grow)
        {
            int pair = -1;
            if (b.Kind == PieceKind.Door)
            {
                int key = Mathf.Min(b.Id, b.Link < 0 ? b.Id : b.Link);
                if (!_doorPairs.TryGetValue(key, out pair)) { pair = _doorPairs.Count; _doorPairs[key] = pair; }
            }
            _views[b.Id] = new PieceView(b, _root, _rules, _gear, pair, grow, _frame);
        }

        PieceView Get(int id) => _views.TryGetValue(id, out var v) ? v : null;

        public void OnHit(int blockId, int hpAfter, Vec2 ballPos) => Get(blockId)?.OnHit(hpAfter, ballPos);
        public void OnBreak(int blockId) => Get(blockId)?.OnBreak();

        /// <summary>A bunch cracks open: its two halves fly apart, turning, over a quick ring. Bigger for a golden one.</summary>
        void Crack(PieceView v)
        {
            if (v.Picture == null) return;
            _effects.Add(Effect.Crack(_root, v.Root.transform.localPosition, v.Picture, v.Gold));
        }
        public void OnShield(int blockId, Vec2 ballPos) => Get(blockId)?.OnShield(ballPos);
        public void OnNetHit(int blockId, int netAfter, Vec2 ballPos) => Get(blockId)?.OnNetHit(netAfter, ballPos);
        public void OnNetTorn(int blockId) => Get(blockId)?.OnNetTorn();
        public void OnSpin(int blockId) => Get(blockId)?.OnSpin();
        public void OnStick(int blockId, Vec2 ballPos) => Get(blockId)?.OnStick(ballPos);

        public void OnTeleport(int inDoor, int outDoor)
        {
            Get(inDoor)?.OnDoor();
            Get(outDoor)?.OnDoor();
        }

        public void OnCollect(int blockId)
        {
            var v = Get(blockId);
            if (v == null) return;
            v.OnCollect();
            if (v.Kind == PieceKind.Football) _effects.Add(Effect.Float(_root, v.Root.transform.localPosition, "+١", Art.Hex("#3C3D55")));
            if (v.Kind == PieceKind.Coffee && !v.FloatedThisTurn)
            {
                v.FloatedThisTurn = true;                     // one "x2" per cup per turn, however many balls go through
                _effects.Add(Effect.Float(_root, v.Root.transform.localPosition, "٢×", Art.Hex("#8A5A2B")));
            }
        }

        public void OnExplode(int blockId, Vec2 centre)
        {
            _effects.Add(Effect.Burst(_root, BoardSpace.ToWorld(centre, -0.5f)));
            Get(blockId)?.OnBreak();
        }

        /// <summary>
        /// Between turns: every piece glides to its new cell, sprouts grow in. The netted blocks wait for the farmers' nets
        /// (Scenery.ThrowNets calls NetLands as each one comes down).
        /// </summary>
        public void OnRowsMoved(TurnLoop loop)
        {
            foreach (var b in loop.Grown) Create(b, true);
            foreach (var v in _views.Values) { v.MoveToModel(); v.FloatedThisTurn = false; }
            foreach (var b in loop.Netted) Get(b.Id)?.OnNetted(true);
        }

        /// <summary>Nets thrown before the first turn (a boss level whose harvest starts at once).</summary>
        public void ShowNets(IEnumerable<Block> netted)
        {
            foreach (var b in netted) Get(b.Id)?.OnNetted(false);
        }

        /// <summary>A farmer's net came down on this bunch: it wraps itself round it and is tied shut.</summary>
        public void NetLands(int blockId) => Get(blockId)?.NetLands();

        /// <summary>The net of a block's shape, as it flies from a farmer's hand.</summary>
        public static string NetSprite(Block b) => "boss/net_" + PieceView.ShapeName(b.Shape);

        /// <summary>Where a net is drawn shut on a bunch, at the top of the net over its hanger cap (board units, y down).</summary>
        public static Vector2 NetTie(Block b) => new Vector2((float)b.Centre.X + PieceView.StemX(b.Shape), (float)b.Centre.Y - PieceView.TieUp);

        /// <summary>The goat bit this bunch off its string: it shrinks away (and comes back if the level is revived).</summary>
        public void Bite(int blockId) => Get(blockId)?.Bite();

        /// <summary>The golden goat ate these: keep them until her bite (Bite) takes them.</summary>
        public void Hold(int blockId) => Get(blockId)?.Hold();

        /// <summary>The revive: bunches the goat bit off pop back in.</summary>
        public void Unbite() { foreach (var v in _views.Values) v.Unbite(); }

        /// <summary>While an item waits for its target, the dates it can hit pulse.</summary>
        public void ShowTargeting(Item? item)
        {
            foreach (var v in _views.Values) v.Pulse(item != null && v.IsSolid);
        }

        /// <summary>هزّ النخلة moved these blocks: they tumble to their new cells.</summary>
        public void OnShuffled(List<Block> moved)
        {
            foreach (var b in moved) Get(b.Id)?.Shuffled();
        }

        /// <summary>A short shake of the whole board (firecrackers, the watermelon, the slipper).</summary>
        public static bool LessMotion;      // the settings switch: no shake, no freeze frame
        public void Shake(float strength) { if (LessMotion) return; _shakeT = 0f; _shakeAmp = strength; }
        float _shakeT = 1f, _shakeAmp;

        public void Tick(float dt)
        {
            if (_shakeT < 1f)
            {
                _shakeT = Mathf.Min(1f, _shakeT + dt / 0.3f);
                float a = _shakeAmp * 4f * BoardSpace.Scale * (1f - _shakeT);
                _root.localPosition = new Vector3(Mathf.Sin(_shakeT * 70f) * a, Mathf.Cos(_shakeT * 53f) * a, 0);
            }
            else _root.localPosition = Vector3.zero;
            foreach (var v in _views.Values)
            {
                v.Tick(dt);
                if (v.TakeCrack()) Crack(v);
            }
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (_effects[i].Tick(dt)) continue;
                Object.Destroy(_effects[i].Go);
                _effects.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ one piece

        sealed class PieceView
        {
            public readonly GameObject Root;
            public PieceKind Kind => _b.Kind;
            public bool FloatedThisTurn;
            public bool Gold => _b.Gold;
            /// <summary>The bunch's own picture (null for the special pieces, which shrink away).</summary>
            public Sprite Picture { get; private set; }
            bool _crack;
            public bool TakeCrack() { bool c = _crack; _crack = false; return c; }
            readonly Block _b;
            readonly GameRules _r;
            readonly Transform _body;
            readonly SpriteRenderer _flash;
            readonly TextMesh _label;
            readonly Transform _labelT;
            readonly Transform _spinner;        // pinwheel blades (or the extra ball, turning slowly)
            readonly SpriteRenderer _halo;      // the extra ball's warm glow
            readonly Transform _ring;           // and its gold ring
            readonly Transform _spark;          // firecracker fuse, golden-date sparkle
            readonly float _sparkBase;
            SpriteRenderer _shield;             // lizard guard ring (and نجد boss guard, made when first needed)
            readonly GameObject _net;
            readonly SpriteRenderer _netSprite, _netTie;
            public const float TieUp = 29f;      // the knot of a net, above the cell centre (the top of the net)
            readonly TextMesh _netLabel;
            readonly Transform _netBadge;
            Vector3 _from, _to;
            float _moveT = 1f, _popT = 1f, _flashT = 1f, _nudgeT = 1f, _breakT = -1f, _growT = 1f;
            float _netInT = 1f, _netOutT = -1f, _netPopT = 1f, _netWait = -1f, _shieldOutT = -1f, _spinBoost, _t;
            Vector2 _nudgeDir;
            bool _visible, _netShown;
            int _shownHp = -1, _shownNet = -1;

            static readonly Dictionary<BlockShape, Vector2> Badge = new Dictionary<BlockShape, Vector2>
            {
                { BlockShape.Square, new Vector2(23, 24) }, { BlockShape.Circle, new Vector2(23, 24) }, { BlockShape.Hex, new Vector2(23, 24) },
                { BlockShape.TriTL, new Vector2(15, 16) }, { BlockShape.TriTR, new Vector2(31, 16) },
                { BlockShape.TriBL, new Vector2(15, 31) }, { BlockShape.TriBR, new Vector2(31, 31) },
            };

            static Vector3 U(float x, float y, float z = 0f) => new Vector3(x * BoardSpace.Scale, -y * BoardSpace.Scale, z);   // cell-centre offsets, y down

            /// <summary>The concept's six date kinds: strength picks the kind, golden dates are always gold.</summary>
            static string TierName(Block b)
            {
                if (b.Gold) return "gold";
                switch (b.Tier)
                {
                    case Tier.Honey: return "honey";
                    case Tier.Apricot: return "apricot";
                    case Tier.Ruby: return "ruby";
                    case Tier.Cocoa: return "cocoa";
                    default: return "ajwa";
                }
            }

            public static string ShapeName(BlockShape s)
            {
                switch (s)
                {
                    case BlockShape.Circle: return "circle";
                    case BlockShape.Hex: return "hex";
                    case BlockShape.TriTL: return "tri-tl";
                    case BlockShape.TriTR: return "tri-tr";
                    case BlockShape.TriBL: return "tri-bl";
                    case BlockShape.TriBR: return "tri-br";
                    default: return "square";
                }
            }

            /// <summary>Where the hanger cap sits on top of each shape (the string ties on there).</summary>
            public static float StemX(BlockShape s) => s == BlockShape.TriBL ? -21f : s == BlockShape.TriBR ? 21f : 0f;

            public bool IsSolid => _b.Solid && _b.Alive;
            public void Pulse(bool on) { _pulse = on; if (!on) _body.localScale = Vector3.one; }
            bool _pulse;

            public void Shuffled() { _shuffleT = 0f; MoveToModel(); }
            float _shuffleT = 1f;

            public PieceView(Block b, Transform parent, GameRules r, Gear gear, int doorPair, bool grow, string frame)
            {
                _b = b;
                _r = r;
                Root = new GameObject(b.Kind + " " + b.Id);
                Root.transform.SetParent(parent, false);
                _body = new GameObject("Body").transform;
                _body.SetParent(Root.transform, false);

                if (b.Solid)
                {
                    var (fill, dark) = Art.PieceColors(b);
                    Sprite shape = Art.BlockSprite(b.Shape);
                    if (b.Kind == PieceKind.Lizard)
                    {
                        _shield = Art.SpriteObj("Guard", Root.transform, Art.Ring(29, 3.2f), Art.Hex("#9BE36B"), 9);
                        _shield.gameObject.SetActive(b.ShieldUp);
                    }
                    string conceptPath = b.Kind == PieceKind.Date ? "blocks/full/" + TierName(b) + "_" + ShapeName(b.Shape)
                                       : b.Kind == PieceKind.Basket ? "map/date_basket" : null;
                    Sprite concept = conceptPath != null ? UI.Sprites.Get(conceptPath) : null;
                    if (concept != null)
                    {
                        // the concept's date block (or wicker basket), hanging on a short string from its frond
                        var stem = Art.SpriteObj("Stem", Root.transform, UI.Sprites.Get("blocks/stem_short"), Color.white, 9);
                        stem.transform.localPosition = U(StemX(b.Shape), -23f);
                        var dates = Art.SpriteObj("Dates", _body, concept, Color.white, 11);
                        if (b.Kind == PieceKind.Date) Picture = concept;
                        var holder = b.Kind == PieceKind.Date && frame != null ? UI.Sprites.Get("blocks/frame/" + frame + "_" + ShapeName(b.Shape)) : null;
                        if (holder != null)
                        {
                            Art.SpriteObj("Frame", _body, holder, Color.white, 10);
                            dates.transform.localScale = new Vector3(0.88f, 0.88f, 1);
                        }
                        _thins = b.Kind == PieceKind.Date && b.Hp >= 3;
                        _startHp = b.Hp;
                        if (b.Kind == PieceKind.Basket) dates.transform.localScale = new Vector3(1.32f, 1.32f, 1);
                        _flash = Art.SpriteObj("Flash", _body, shape, new Color(1, 1, 1, 0), 13);     // a white silhouette of the cell
                        if (b.Gold) Decorate(b, dark, out _spark, out _sparkBase);
                    }
                    else
                    {
                        // special pieces keep their own flat look: a darker copy underneath, the fill nudged up 2 units
                        Art.SpriteObj("Shade", _body, shape, dark, 10);
                        var top = Art.SpriteObj("Fill", _body, shape, fill, 11);
                        top.transform.localPosition = U(0, -2);
                        top.transform.localScale = new Vector3(0.94f, 0.94f, 1);
                        Decorate(b, dark, out _spark, out _sparkBase);
                        _flash = Art.SpriteObj("Flash", _body, shape, new Color(1, 1, 1, 0), 13);
                    }
                    // the number on a dark plate, white Eastern Arabic digits as in the concept
                    Vector2 bp = Badge[b.Shape];
                    float bs = b.Shape >= BlockShape.TriTL ? 0.84f : 1f;
                    var badgeOffset = U(bp.x - 23, bp.y - 23);
                    var plate = Art.SpriteObj("Plate", _body, Art.Pill(30, 19), Art.Hex("#2E2340"), 16);
                    plate.transform.localPosition = badgeOffset;
                    plate.transform.localScale = new Vector3(bs, bs, 1);
                    plate.color = new Color(0.18f, 0.137f, 0.25f, 0.88f);
                    _label = Art.Label("Number", _body, UI.Ar.Digits(b.Hp), 11.5f * bs * BoardSpace.Scale, Color.white, 17);
                    _labelT = _label.transform;
                    _labelT.localPosition = badgeOffset + U(0, 1.2f);
                    _shownHp = b.Hp;
                    // the harvest net, hidden until the farmers throw it
                    _net = new GameObject("Net");
                    _net.transform.SetParent(Root.transform, false);
                    var netArt = UI.Sprites.Get("boss/net_" + ShapeName(b.Shape));
                    _netSprite = Art.SpriteObj("Cords", _net.transform, netArt != null ? netArt : Art.Net(b.Shape), netArt != null ? Color.white : Art.Hex("#B8874E"), 14);
                    _netBadge = new GameObject("NetBadge").transform;
                    _netBadge.SetParent(_net.transform, false);
                    _netBadge.localPosition = U(-14, -21);
                    var nb = UI.Sprites.Get("boss/net_badge");
                    if (nb != null) Art.SpriteObj("Rope", _netBadge, nb, Color.white, 19).transform.localScale = new Vector3(0.85f, 0.85f, 1);
                    else Art.SpriteObj("Rope", _netBadge, Art.Pill(24, 15), Art.Hex("#C9A26B"), 19);
                    _netLabel = Art.Label("NetNumber", _netBadge, "", 10f * BoardSpace.Scale, Art.Hex("#5A3E1B"), 20);
                    _netLabel.transform.localPosition = U(0, -1.5f);
                    // the knot it is drawn shut with, its cords gathered up from the net
                    var tie = UI.Sprites.Get("boss/net_tie");
                    if (tie != null)
                    {
                        _netTie = Art.SpriteObj("Tie", _net.transform, tie, Color.white, 15);
                        _netTie.transform.localPosition = U(StemX(b.Shape), -TieUp);
                    }
                    _net.SetActive(false);
                }
                else
                {
                    switch (b.Kind)
                    {
                        case PieceKind.Football:
                        {
                            // an extra ball must read at a glance against sky, sand and palms: a warm glow, a gold ring
                            // on a deep plum disc, the ball (or pebbles) on top and a green «+١» badge
                            _halo = Art.SpriteObj("Glow", _body, Art.SoftDisc(), new Color(1f, 0.86f, 0.3f, 0.7f), 18);
                            _halo.transform.localScale = new Vector3(1.25f, 1.25f, 1);
                            var disc = Art.SpriteObj("Backing", _body, Art.Disc(), Art.Hex("#4B2D63"), 19);
                            disc.transform.localScale = new Vector3(0.84f, 0.84f, 1);
                            _ring = Art.SpriteObj("Ring", _body, Art.Ring(15.5f, 2.6f), Art.Hex("#FFC93C"), 20).transform;
                            if (gear == Gear.Pebbles)
                            {
                                // levels 1–3: a small pile of حصى (+1 pebble)
                                var pile = UI.Sprites.Get("gear/pebble_pile");
                                var p = Art.SpriteObj("Pebbles", _body, pile != null ? pile : Art.Pebble(), Color.white, 21);
                                float k = pile != null ? 22f / UI.Sprites.Size(pile).x : 0.36f;
                                p.transform.localScale = new Vector3(k, k, 1);
                                // the pile's pivot is under it, on its shadow: put the middle of the picture on the disc's centre
                                // (at the pivot it sat high and to one side: the developer's phone test of 1.4.0)
                                p.transform.localPosition = pile != null ? -(pile.bounds.center * k) : U(0, 1);
                            }
                            else
                            {
                                var conceptBall = UI.Sprites.Get("play/ball");
                                var ball = Art.SpriteObj("Ball", _body, conceptBall != null ? conceptBall : Art.Ball(), Color.white, 21);
                                float k = conceptBall != null ? 22f / UI.Sprites.Size(conceptBall).x : 0.94f;
                                ball.transform.localScale = new Vector3(k, k, 1);
                                _spinner = ball.transform;
                            }
                            var tagPlate = Art.SpriteObj("Tag", _body, Art.Pill(20, 13), Art.Hex("#24B47E"), 25);
                            tagPlate.transform.localPosition = U(12, -12);
                            var tagText = Art.Label("TagText", _body, "+١", 8.5f * BoardSpace.Scale, Color.white, 26);
                            tagText.transform.localPosition = U(12, -11.4f);
                            break;
                        }
                        case PieceKind.Coffee:
                        {
                            // the same language as the extra ball, in coffee's own colours: a warm glow, a gold ring on a deep
                            // green disc behind the white cup, and a red «×٢» tag
                            _halo = Art.SpriteObj("Glow", _body, Art.SoftDisc(), new Color(1f, 0.86f, 0.3f, 0.7f), 18);
                            _halo.transform.localScale = new Vector3(1.25f, 1.25f, 1);
                            var back = Art.SpriteObj("Backing", _body, Art.Disc(), Art.Hex("#14614F"), 19);
                            back.transform.localScale = new Vector3(0.84f, 0.84f, 1);
                            _ring = Art.SpriteObj("Ring", _body, Art.Ring(15.5f, 2.6f), Art.Hex("#FFC93C"), 20).transform;
                            var cup = Art.SpriteObj("Cup", _body, Art.Cup(), Color.white, 21);
                            cup.transform.localPosition = U(0, 1);
                            var coffee = Art.SpriteObj("Coffee", _body, Art.CupCoffee(), Art.Hex("#C8913A"), 22);
                            coffee.transform.localPosition = U(0, 1);
                            var redPlate = Art.SpriteObj("Tag", _body, Art.Pill(20, 13), Art.Hex("#E8384F"), 25);
                            redPlate.transform.localPosition = U(12, -12);
                            var redText = Art.Label("TagText", _body, "×٢", 8.5f * BoardSpace.Scale, Color.white, 26);
                            redText.transform.localPosition = U(12, -11.4f);
                            break;
                        }
                        case PieceKind.Door:
                        {
                            Color c = Art.DoorColor(doorPair);
                            Art.SpriteObj("Frame", _body, Art.Arch(), Color.Lerp(c, Color.black, 0.35f), 20).transform.localScale = new Vector3(1.08f, 1.06f, 1);
                            Art.SpriteObj("Door", _body, Art.Arch(), c, 21);
                            Art.SpriteObj("Panel", _body, Art.ArchInset(), Color.Lerp(c, Color.black, 0.22f), 22);
                            var knob = Art.SpriteObj("Knob", _body, Art.Disc(), Art.Hex("#FFE7A3"), 23);
                            knob.transform.localPosition = U(5, 9);
                            knob.transform.localScale = new Vector3(0.09f, 0.09f, 1);
                            break;
                        }
                        case PieceKind.Pinwheel:
                        {
                            Art.SpriteObj("Stick", _body, Art.Pill(3, 20), Art.Hex("#8A5A2B"), 20).transform.localPosition = U(0, 10);
                            _spinner = new GameObject("Blades").transform;
                            _spinner.SetParent(_body, false);
                            string[] colours = { "#E8384F", "#FFC93C", "#2A9D8F", "#4C8DF6" };
                            for (int i = 0; i < 4; i++)
                            {
                                var blade = Art.SpriteObj("Blade", _spinner, Art.Blade(), Art.Hex(colours[i]), 21);
                                blade.transform.localRotation = Quaternion.Euler(0, 0, -90f * i);
                                blade.transform.localScale = new Vector3(0.85f, 0.85f, 1);
                            }
                            var hub = Art.SpriteObj("Hub", _spinner, Art.Disc(), Color.white, 22);
                            hub.transform.localScale = new Vector3(0.14f, 0.14f, 1);
                            break;
                        }
                    }
                    _flash = Art.SpriteObj("Flash", _body, Art.Disc(), new Color(1, 1, 1, 0), 24);
                    _flash.transform.localScale = new Vector3(0.8f, 0.8f, 1);
                }

                _to = _from = TargetPosition();
                Root.transform.localPosition = _to;
                SetVisible(_b.Row >= 0 && _b.Alive);
                if (grow) { _growT = 0f; Root.transform.localScale = Vector3.zero; }
            }

            /// <summary>Small shapes that tell the special pieces apart at a glance.</summary>
            void Decorate(Block b, Color dark, out Transform spark, out float sparkBase)
            {
                spark = null;
                sparkBase = 1f;
                if (b.Gold)
                {
                    // تمرة ذهبية: a white twinkle on the corner so golden dates never pass for honey blocks
                    var star = new GameObject("Sparkle").transform;
                    star.SetParent(_body, false);
                    star.localPosition = U(14, -15);
                    for (int i = 0; i < 2; i++)
                    {
                        var ray = Art.SpriteObj("Ray", star, Art.Pill(12, 3), Color.white, 12);
                        ray.transform.localRotation = Quaternion.Euler(0, 0, 90f * i);
                    }
                    var glint = Art.SpriteObj("Glint", _body, Art.Pill(6, 2.5f), new Color(1, 1, 1, 0.85f), 12);
                    glint.transform.localPosition = U(-12, -12);
                    glint.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                    spark = star;
                    sparkBase = 1f;
                }
                switch (b.Kind)
                {
                    case PieceKind.Firecracker:
                    {
                        var fuse = Art.SpriteObj("Fuse", _body, Art.Pill(3, 11), Art.Hex("#3C3D55"), 12);
                        fuse.transform.localPosition = U(13, -20);
                        fuse.transform.localRotation = Quaternion.Euler(0, 0, -35f);
                        var s = Art.SpriteObj("Spark", _body, Art.Disc(), Art.Hex("#FFD84A"), 12);
                        s.transform.localPosition = U(17, -25);
                        s.transform.localScale = new Vector3(0.2f, 0.2f, 1);
                        spark = s.transform;
                        sparkBase = 0.2f;
                        foreach (float y in new[] { -9f, 9f })
                        {
                            var band = Art.SpriteObj("Band", _body, Art.Pill(34, 3), Art.Hex("#FFE7A3"), 12);
                            band.transform.localPosition = U(0, y);
                        }
                        break;
                    }
                    case PieceKind.Basket:
                        foreach (float x in new[] { -10f, 10f })
                        {
                            var rope = Art.SpriteObj("Rope", _body, Art.Pill(2, 12), Art.Hex("#8A5A2B"), 9);
                            rope.transform.localPosition = U(x, -24);
                        }
                        foreach (float y in new[] { -6f, 6f })
                        {
                            var weave = Art.SpriteObj("Weave", _body, Art.Pill(30, 2.5f), dark, 12);
                            weave.transform.localPosition = U(0, y);
                        }
                        break;
                    case PieceKind.Offshoot:
                        foreach (float side in new[] { -1f, 1f })
                        {
                            var leaf = Art.SpriteObj("Leaf", _body, Art.Pill(14, 6), Art.Hex("#3E8E41"), 12);
                            leaf.transform.localPosition = U(side * 6, -19);
                            leaf.transform.localRotation = Quaternion.Euler(0, 0, side * 35f);
                        }
                        break;
                    case PieceKind.Rock:
                        foreach (var (x, y, k) in new[] { (-12f, -11f, 0.14f), (11f, -13f, 0.1f), (13f, 11f, 0.13f), (-11f, 12f, 0.09f) })
                        {
                            var dot = Art.SpriteObj("Speck", _body, Art.Disc(), dark, 12);
                            dot.transform.localPosition = U(x, y);
                            dot.transform.localScale = new Vector3(k, k, 1);
                        }
                        break;
                    case PieceKind.Lizard:
                        foreach (float x in new[] { -6f, 6f })
                        {
                            var eye = Art.SpriteObj("Eye", _body, Art.Disc(), Art.Hex("#3C3D55"), 12);
                            eye.transform.localPosition = U(x, -13);
                            eye.transform.localScale = new Vector3(0.1f, 0.1f, 1);
                        }
                        foreach (var (x, y, k) in new[] { (14f, 12f, 0.2f), (19f, 16f, 0.15f), (22f, 21f, 0.1f) })
                        {
                            var tail = Art.SpriteObj("Tail", _body, Art.Disc(), dark, 12);
                            tail.transform.localPosition = U(x, y);
                            tail.transform.localScale = new Vector3(k, k, 1);
                        }
                        break;
                    case PieceKind.Honeycomb:
                        foreach (var (x, y) in new[] { (-9f, -9f), (9f, -9f), (0f, 10f), (-10f, 9f), (10f, 9f) })
                        {
                            var cell = Art.SpriteObj("Cell", _body, Art.BlockSprite(BlockShape.Hex), dark, 12);
                            cell.transform.localPosition = U(x, y);
                            cell.transform.localScale = new Vector3(0.24f, 0.24f, 1);
                        }
                        break;
                }
            }

            Vector3 TargetPosition() => BoardSpace.ToWorld(_r.ColX(_b.Col) + 23, _r.RowY(_b.Row) + 23);

            void SetVisible(bool v)
            {
                _visible = v;
                Root.SetActive(v);
            }

            public void MoveToModel()
            {
                if (!_b.Alive) return;
                _from = Root.transform.localPosition;
                if (!_visible && _b.Row >= 0)
                {
                    // a waiting row slides in from above the top bar
                    _from = BoardSpace.ToWorld(_r.ColX(_b.Col) + 23, _r.RowY(_b.Row - 1) + 23);
                    SetVisible(true);
                }
                _to = TargetPosition();
                _moveT = 0f;
            }

            void Nudge(Vec2 ballPos, float flash)
            {
                _flashT = 0f;
                _flashPeak = flash;
                _nudgeT = 0f;
                Vector2 away = (Vector2)(Root.transform.position - BoardSpace.ToWorld(ballPos));
                _nudgeDir = away.sqrMagnitude > 1e-8f ? away.normalized : Vector2.up;
            }

            float _flashPeak = 0.45f;

            // a bunch thins out as it is hit (update 1.7): it shrinks a little toward its last hits and drops a date at each
            // third of its number gone, so a strong bunch shows it is giving way before it breaks
            bool _thins;
            int _startHp, _dropped;
            float _thinK = 1f;
            readonly List<(SpriteRenderer sr, Vector3 v, float t)> _drops = new List<(SpriteRenderer, Vector3, float)>();

            void Thin(int hpAfter)
            {
                if (!_thins || hpAfter <= 0) return;
                if (hpAfter > _startHp) _startHp = hpAfter;                 // grown (فسيلة) or shuffled: the new top
                float gone = 1f - hpAfter / (float)_startHp;
                int due = Mathf.FloorToInt(gone * 3f);
                while (_dropped < due && _dropped < 2)
                {
                    _dropped++;
                    var s = UI.Sprites.Get("play/coin");
                    if (s == null) break;
                    var sr = Art.SpriteObj("Falling date", Root.transform.parent, s, Color.white, 14);
                    float k = 9f / Mathf.Max(1f, UI.Sprites.Size(s).x);
                    sr.transform.localScale = new Vector3(k, k, 1);
                    float side = (_b.Id + _dropped) % 2 == 0 ? 1f : -1f;
                    sr.transform.localPosition = Root.transform.localPosition + U(side * 10f, 12f, -0.05f);
                    _drops.Add((sr, new Vector3(side * 40f, 60f, 0f) * BoardSpace.Scale, 0f));
                }
            }

            void TickDrops(float dt)
            {
                for (int i = _drops.Count - 1; i >= 0; i--)
                {
                    var (sr, v, t) = _drops[i];
                    t += dt;
                    v += new Vector3(0, -900f * BoardSpace.Scale * dt, 0);     // board units fall down the screen
                    sr.transform.localPosition += v * dt;
                    sr.transform.localRotation = Quaternion.Euler(0, 0, t * 400f * Mathf.Sign(v.x + 0.0001f));
                    sr.color = new Color(1, 1, 1, Mathf.Clamp01(1.2f - t * 1.6f));
                    if (t > 0.75f) { UnityEngine.Object.Destroy(sr.gameObject); _drops.RemoveAt(i); continue; }
                    _drops[i] = (sr, v, t);
                }
            }

            public void OnHit(int hpAfter, Vec2 ballPos)
            {
                Thin(hpAfter);
                if (_label != null && hpAfter > 0) { _label.text = UI.Ar.Digits(hpAfter); _shownHp = hpAfter; }
                _popT = 0f;
                Nudge(ballPos, 0.45f);
            }

            public void OnBreak() { if (_breakT < 0f) _breakT = 0f; }

            bool _bitten, _held;
            public void Bite() { _bitten = true; _held = false; OnBreak(); }

            /// <summary>Eaten by the golden goat: stay in sight until her bite reaches it.</summary>
            public void Hold() => _held = true;

            public void Unbite()
            {
                if (!_bitten) return;
                _bitten = false;
                _breakT = -1f;
                Root.SetActive(_visible && _b.Alive);
                _growT = 0f;
            }

            public void OnCollect()
            {
                if (_b.Kind == PieceKind.Football) { OnBreak(); return; }
                _flashT = 0f;
                _flashPeak = 0.6f;
                _popT = 0f;
            }

            public void OnShield(Vec2 ballPos)
            {
                Nudge(ballPos, 0.2f);
                if (_shield != null) _shieldOutT = 0f;
            }

            public void OnNetHit(int netAfter, Vec2 ballPos)
            {
                Nudge(ballPos, 0.2f);
                _netPopT = 0f;
                if (_netLabel != null && netAfter > 0) { _netLabel.text = UI.Ar.Digits(netAfter); _shownNet = netAfter; }
            }

            public void OnNetTorn() { if (_netShown) _netOutT = 0f; }

            /// <summary>Netted: shown at once, or (pending) when a farmer's thrown net lands on it (NetLands).</summary>
            public void OnNetted(bool pending)
            {
                if (_net == null) return;
                _netOutT = -1f;
                _shownNet = -1;
                if (pending)
                {
                    _netWait = 0f;
                    _net.SetActive(false);
                    _netShown = false;
                    return;
                }
                _netWait = -1f;
                _net.SetActive(true);
                _netShown = true;
                _netInT = 0f;
            }

            public void NetLands()
            {
                if (_net == null || _netWait < 0f) return;
                _netWait = -1f;
                if (!_b.Alive || !_b.Netted) return;            // broken, or torn already, before the net came down
                _net.SetActive(true);
                _netShown = true;
                _netInT = 0f;
            }

            public void OnSpin() => _spinBoost = 1440f;

            public void OnDoor()
            {
                _flashT = 0f;
                _flashPeak = 0.7f;
                _nudgeT = 0f;
                _nudgeDir = Vector2.up;
            }

            public void OnStick(Vec2 ballPos) => Nudge(ballPos, 0.3f);

            public void Tick(float dt)
            {
                if (_drops.Count > 0) TickDrops(dt);                 // the dates it dropped keep falling after it breaks
                if (!Root.activeSelf) return;
                _t += dt;
                // anything the core removed (broken, collected, used up, eaten by the goat) shrinks away
                if (!_b.Alive && _breakT < 0f && !_held) _breakT = 0f;
                // the number follows the core (explosions take numbers down too)
                if (_label != null && _b.Alive && _shownHp != _b.Hp && _b.Hp > 0) { _label.text = UI.Ar.Digits(_b.Hp); _shownHp = _b.Hp; }
                // glide to the row
                if (_moveT < 1f)
                {
                    _moveT = Mathf.Min(1f, _moveT + dt / 0.35f);
                    Root.transform.localPosition = Vector3.LerpUnclamped(_from, _to, Ease.OutBack(_moveT, 1.4f));
                }
                if (_growT < 1f)
                {
                    _growT = Mathf.Min(1f, _growT + dt / 0.3f);
                    float g = Mathf.Max(0f, Ease.OutBack(_growT, 2f));
                    Root.transform.localScale = new Vector3(g, g, 1);
                }
                // nudge and wobble: damped springs, 0.34 s
                Vector3 offset = Vector3.zero;
                float wob = 1f;
                if (_nudgeT < 1f)
                {
                    _nudgeT = Mathf.Min(1f, _nudgeT + dt / 0.34f);
                    float t = _nudgeT * 0.34f;
                    offset = (Vector3)(_nudgeDir * (3.2f * BoardSpace.Scale * Mathf.Exp(-16f * t) * Mathf.Cos(30f * t)));
                    wob = 1f + 0.07f * Mathf.Exp(-14f * t) * Mathf.Cos(28f * t);
                }
                // pickups bob gently so they read as loose, not as blocks
                if (_b.PassThrough && _b.Kind != PieceKind.Door) offset += new Vector3(0, Mathf.Sin(_t * 3f + _b.Id) * 1.6f * BoardSpace.Scale, 0);
                _body.localPosition = offset;
                if (_pulse) wob *= 1f + 0.06f * Mathf.Sin(_t * 9f);            // waiting for the slipper or the watermelon
                float squeeze = _netShown && _netInT < 1f ? Mathf.Sin(Mathf.PI * _netInT) : 0f;    // a net drawn tight round it
                if (_thins && _b.Alive)
                {
                    float want = 1f - 0.16f * Mathf.Clamp01(1f - _b.Hp / (float)Mathf.Max(1, _startHp));
                    _thinK = Mathf.MoveTowards(_thinK, want, dt * 0.8f);
                    wob *= _thinK;
                }
                _body.localScale = new Vector3(wob * (1f - 0.07f * squeeze), wob * (1f + 0.04f * squeeze), 1);
                if (_shuffleT < 1f)
                {
                    // هزّ النخلة: every date tumbles to its new cell
                    _shuffleT = Mathf.Min(1f, _shuffleT + dt / 0.35f);
                    _body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_shuffleT * Mathf.PI) * 40f * ((_b.Id & 1) == 0 ? 1f : -1f));
                }
                // white flash
                if (_flashT < 1f)
                {
                    _flashT = Mathf.Min(1f, _flashT + dt / 0.07f);
                    _flash.color = new Color(1, 1, 1, _flashPeak * (1f - Ease.OutQuad(_flashT)));
                }
                // number pop: 1.45x back to 1 with a small overshoot in 0.2 s
                if (_popT < 1f && _labelT != null)
                {
                    _popT = Mathf.Min(1f, _popT + dt / 0.2f);
                    float k = Mathf.LerpUnclamped(1.45f, 1f, Ease.OutBack(_popT));
                    _labelT.localScale = new Vector3(k, k, 1);
                }
                TickPieceExtras(dt);
                // break: swell then shrink away
                if (_breakT >= 0f)
                {
                    float before = _breakT;
                    _breakT += dt;
                    if (Picture != null && !_bitten)
                    {
                        // a bunch gives: squashed flat, stretched up, then it cracks in two (BoardView.Crack draws the halves)
                        const float Squash = 0.04f, Open = 0.09f;
                        float q = _breakT < Squash ? _breakT / Squash : 1f - (_breakT - Squash) / (Open - Squash);
                        bool flat = _breakT < Squash;
                        Root.transform.localScale = flat ? new Vector3(1f + 0.2f * q, 1f - 0.2f * q, 1f) : new Vector3(0.88f + 0.32f * q, 1.18f - 0.38f * q, 1f);
                        if (before < Open && _breakT >= Open) { _crack = true; Root.SetActive(false); }
                        return;
                    }
                    float k = _breakT < 0.06f ? Mathf.Lerp(1f, 1.28f, _breakT / 0.06f) : Mathf.Lerp(1.28f, 0f, (_breakT - 0.06f) / 0.14f);
                    Root.transform.localScale = new Vector3(k, k, 1);
                    if (_breakT >= 0.2f) Root.SetActive(false);
                }
            }

            void TickPieceExtras(float dt)
            {
                if (_halo != null)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(_t * 4f + _b.Id);
                    _halo.color = new Color(1f, 0.86f, 0.3f, 0.5f + 0.4f * k);
                    float hs = 1.1f + 0.22f * k;
                    _halo.transform.localScale = new Vector3(hs, hs, 1);
                    float rs = 1f + 0.07f * k;
                    _ring.localScale = new Vector3(rs, rs, 1);
                }
                if (_spinner != null)
                {
                    _spinBoost = Mathf.Max(0f, _spinBoost - 2400f * dt);
                    _spinner.localRotation = Quaternion.Euler(0, 0, _spinner.localEulerAngles.z - (70f + _spinBoost) * dt);
                }
                if (_spark != null)
                {
                    float s = _b.Gold ? _sparkBase * (0.75f + 0.35f * Mathf.Abs(Mathf.Sin(_t * 3.2f + _b.Id)))
                                      : _sparkBase * (0.8f + 0.3f * Mathf.Abs(Mathf.Sin(_t * 17f)));
                    _spark.localScale = new Vector3(s, s, 1);
                }
                if (_shield == null && _b.Alive && _b.Guarded && _b.ShieldUp)
                {
                    // نجد's boss: a mud-coloured guard ring on the column the towers watch this turn
                    _shield = Art.SpriteObj("Guard", Root.transform, Art.Ring(29, 3.2f), Art.Hex("#D9954A"), 9);
                    _shield.gameObject.SetActive(false);
                }
                if (_shield != null)
                {
                    if (_shieldOutT >= 0f)
                    {
                        _shieldOutT += dt / 0.25f;
                        float k = 1f + 0.35f * _shieldOutT;
                        _shield.transform.localScale = new Vector3(k, k, 1);
                        _shield.color = new Color(_shield.color.r, _shield.color.g, _shield.color.b, Mathf.Clamp01(1f - _shieldOutT));
                        if (_shieldOutT >= 1f) { _shieldOutT = -1f; _shield.gameObject.SetActive(false); }
                    }
                    else if (!_b.ShieldUp && _b.Guarded == false && _shield.gameObject.activeSelf && _b.Kind != PieceKind.Lizard)
                        _shieldOutT = 0f;                                  // the towers moved on to another column
                    else if (_b.ShieldUp && !_shield.gameObject.activeSelf)
                    {
                        _shield.gameObject.SetActive(true);
                        _shield.transform.localScale = Vector3.one;
                        _shield.color = new Color(_shield.color.r, _shield.color.g, _shield.color.b, 1f);
                    }
                    else if (_shield.gameObject.activeSelf)
                    {
                        float k = 1f + 0.03f * Mathf.Sin(_t * 5f);
                        _shield.transform.localScale = new Vector3(k, k, 1);
                    }
                }
                if (_netWait >= 0f)
                {
                    _netWait += dt;
                    if (_netWait > 8f) NetLands();                              // in case no farmer got to it
                }
                if (_net != null && _netShown)
                {
                    if (_shownNet != _b.NetHp && _b.NetHp > 0) { _netLabel.text = UI.Ar.Digits(_b.NetHp); _shownNet = _b.NetHp; }
                    if (!_b.Netted && _netOutT < 0f) _netOutT = 0f;
                    if (_netInT < 1f)
                    {
                        // it comes down loose over the bunch and is drawn tight round it; the knot closes it, the badge pops in
                        _netInT = Mathf.Min(1f, _netInT + dt / 0.34f);
                        float k = _netInT;
                        float s = Mathf.LerpUnclamped(1.3f, 1f, Ease.OutBack(k, 2f));
                        _net.transform.localScale = new Vector3(s, s, 1f);
                        _net.transform.localPosition = Vector3.zero;
                        _netSprite.color = new Color(_netSprite.color.r, _netSprite.color.g, _netSprite.color.b, Mathf.Clamp01(k * 8f));
                        if (_netTie != null)
                        {
                            float tk = Mathf.Clamp01((k - 0.55f) / 0.45f);
                            float ts = tk <= 0f ? 0f : Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(tk, 3f));
                            _netTie.transform.localScale = new Vector3(ts, ts, 1f);
                            _netTie.color = Color.white;
                        }
                        _netBadge.localScale = k < 1f ? Vector3.zero : Vector3.one;
                        if (k >= 1f) _netPopT = 0f;
                    }
                    if (_netPopT < 1f)
                    {
                        _netPopT = Mathf.Min(1f, _netPopT + dt / 0.2f);
                        float k = Mathf.LerpUnclamped(1.35f, 1f, Ease.OutBack(_netPopT));
                        _netBadge.localScale = new Vector3(k, k, 1);
                    }
                    if (_netOutT >= 0f)
                    {
                        // torn: it falls and fades
                        _netOutT = Mathf.Min(1f, _netOutT + dt / 0.4f);
                        _net.transform.localPosition = U(0, 30f * _netOutT * _netOutT);
                        _netSprite.color = new Color(_netSprite.color.r, _netSprite.color.g, _netSprite.color.b, 1f - _netOutT);
                        if (_netTie != null) _netTie.color = new Color(1f, 1f, 1f, 1f - _netOutT);
                        if (_netOutT >= 1f) { _net.SetActive(false); _netShown = false; }
                    }
                }
            }
        }

        // ------------------------------------------------------------------ short-lived effects

        sealed class Effect
        {
            public GameObject Go;
            float _t, _life;
            System.Action<float> _update;

            public bool Tick(float dt)
            {
                _t += dt;
                float u = Mathf.Clamp01(_t / _life);
                _update(u);
                return _t < _life;
            }

            /// <summary>A label that floats up and fades: "+1" for a loose football, "x2" for a coffee cup.</summary>
            public static Effect Float(Transform parent, Vector3 at, string text, Color ink)
            {
                var go = new GameObject("Float " + text);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at;
                var label = Art.Label("Text", go.transform, text, 14f * BoardSpace.Scale, ink, 60);
                var e = new Effect { Go = go, _life = 0.7f };
                e._update = u =>
                {
                    go.transform.localPosition = at + new Vector3(0, 26f * BoardSpace.Scale * Ease.OutCubic(u), -0.6f);
                    label.color = new Color(ink.r, ink.g, ink.b, 1f - u * u);
                };
                return e;
            }

            static readonly Dictionary<Sprite, Sprite[]> Halves = new Dictionary<Sprite, Sprite[]>();

            /// <summary>A picture cut down its middle: the left half and the right half, each turning about its own centre.</summary>
            static Sprite[] HalvesOf(Sprite s)
            {
                if (Halves.TryGetValue(s, out var got) && got[0] != null) return got;
                Rect r = s.rect;
                float w = r.width / 2f;
                var mid = new Vector2(0.5f, 0.5f);
                got = new[]
                {
                    Sprite.Create(s.texture, new Rect(r.x, r.y, w, r.height), mid, s.pixelsPerUnit, 0, SpriteMeshType.FullRect),
                    Sprite.Create(s.texture, new Rect(r.x + w, r.y, w, r.height), mid, s.pixelsPerUnit, 0, SpriteMeshType.FullRect),
                };
                Halves[s] = got;
                return got;
            }

            /// <summary>A bunch cracked open: the halves fly out and up, turn and fall; a ring opens behind them.</summary>
            public static Effect Crack(Transform parent, Vector3 at, Sprite picture, bool gold)
            {
                var go = new GameObject("Crack");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at + new Vector3(0, 0, -0.3f);
                float big = gold ? 1.45f : 1f;
                var ring = Art.SpriteObj("Ring", go.transform, Art.Ring(24, gold ? 5 : 3.5f), gold ? Art.Hex("#FFD84A") : Color.white, 27);
                SpriteRenderer glow = null;
                if (gold) glow = Art.SpriteObj("Glow", go.transform, Art.SoftDisc(), Art.Hex("#FFE58A"), 26);
                var pair = HalvesOf(picture);
                var half = new SpriteRenderer[2];
                for (int i = 0; i < 2; i++) half[i] = Art.SpriteObj("Half", go.transform, pair[i], Color.white, 28);
                float quarter = pair[0].bounds.size.x / 2f;
                var e = new Effect { Go = go, _life = gold ? 0.55f : 0.4f };
                e._update = u =>
                {
                    float rk = Mathf.Lerp(0.55f, 1.55f * big, Ease.OutCubic(u));
                    ring.transform.localScale = new Vector3(rk, rk, 1);
                    ring.color = new Color(ring.color.r, ring.color.g, ring.color.b, 0.9f * (1f - u) * (1f - u));
                    if (glow != null)
                    {
                        float gk = Mathf.Lerp(1.6f, 3.4f, Ease.OutCubic(u));
                        glow.transform.localScale = new Vector3(gk, gk, 1);
                        glow.color = new Color(1f, 0.9f, 0.54f, 0.85f * (1f - u));
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float side = i == 0 ? -1f : 1f;
                        float x = quarter + 26f * big * BoardSpace.Scale * Ease.OutQuad(u);
                        float y = (30f * big * u - 62f * u * u) * BoardSpace.Scale;
                        half[i].transform.localPosition = new Vector3(side * x, y, 0);
                        half[i].transform.localRotation = Quaternion.Euler(0, 0, side * -75f * u);
                        float s = Mathf.Lerp(1.04f, 0.72f, u);
                        half[i].transform.localScale = new Vector3(s, s, 1);
                        half[i].color = new Color(1f, 1f, 1f, u < 0.55f ? 1f : (1f - u) / 0.45f);
                    }
                };
                e._update(0f);
                return e;
            }

            /// <summary>The firecracker's burst: an orange ring that grows past the neighbours and fades.</summary>
            public static Effect Burst(Transform parent, Vector3 at)
            {
                var go = new GameObject("Burst");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at;
                var ring = Art.SpriteObj("Ring", go.transform, Art.Ring(30, 7), Art.Hex("#FF9B45"), 58);
                var core = Art.SpriteObj("Core", go.transform, Art.Disc(), Art.Hex("#FFE7A3"), 59);
                var e = new Effect { Go = go, _life = 0.32f };
                e._update = u =>
                {
                    float k = Mathf.Lerp(0.5f, 2.6f, Ease.OutCubic(u));
                    ring.transform.localScale = new Vector3(k, k, 1);
                    ring.color = new Color(ring.color.r, ring.color.g, ring.color.b, 1f - u);
                    float c = Mathf.Lerp(1.1f, 0.2f, u);
                    core.transform.localScale = new Vector3(c, c, 1);
                    core.color = new Color(core.color.r, core.color.g, core.color.b, 0.9f * (1f - u));
                };
                return e;
            }
        }
    }
}
