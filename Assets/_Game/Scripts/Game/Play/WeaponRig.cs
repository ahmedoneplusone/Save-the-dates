using Alhaq.Core;
using Alhaq.Game.UI;
using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// The kid's arms and weapon when he shoots with a نبّاطة or a bow (WeaponLooks has how each one looks): his body
    /// without its arms (Tools/weapons/armless.py), two arms that bend at the elbow to reach the weapon (sleeves in the
    /// thobe's cloth edged with its shade, round hands like the one on his hip), the fork with its bands or the bow with its
    /// string, the حصاة or arrow on it, and the مخباة at his hip or the جعبة on his back that the shots go back into.
    ///
    /// At rest he holds the weapon at his side in his right hand, the left on his hip (and up with a cheer). While he aims,
    /// the weapon comes up in front of him toward the aim in the hand on that side, and the other hand pulls the pouch or
    /// the string back, further as the pull stretches; each shot lets go with a snap and, while the stream lasts, he pulls
    /// again for the next one. Everything is placed in the kid's root space (board units through BoardSpace).
    /// </summary>
    public sealed class WeaponRig
    {
        const float S = BoardSpace.Scale;
        // his shoulders on the dress-up canvas (400 px a unit from his feet), and the arm: upper and fore, board units
        static readonly Vector2 ShoulderR = new Vector2(0.265f, 1.285f), ShoulderL = new Vector2(-0.2475f, 1.26f);
        const float ArmRest = 14f, ArmAim = 23f, SleeveW = 8.4f, EdgeW = 10.4f, HandD = 9.4f;   // board units a bone
        const float Canvas = 46f, AnchorY = 64f;     // board units a dress-up canvas unit in play; his jaw, above his feet
        // at rest (board units from his feet): the weapon in his right hand at his side, the left hand on his hip;
        // a cheer lifts the weapon up and out
        static readonly Vector2 RestR = new Vector2(21f, 34f), RestL = new Vector2(-17f, 35f), Raised = new Vector2(33f, 70f);
        const float ForkScale = 1.05f, BowScale = 1.3f, NockedRock = 1f, ArrowScale = 1.15f, ArrowHalf = 15.75f * ArrowScale;
        const float Z = -0.25f;
        // the مخباة hangs from the شماغ at his waist on the left; the جعبة is slung on his back, its mouth over his right shoulder
        static readonly Vector2 PouchAt = new Vector2(-0.285f, 0.585f), QuiverAt = new Vector2(0.5f, 1.12f);
        const float PouchScale = 0.9f, QuiverScale = 0.85f, QuiverTilt = -32f;
        static readonly Color Skin = new Color32(233, 172, 130, 255), Leather = new Color32(92, 58, 40, 255);
        // the shade on his chest while he aims and the soft shadow under each arm (only on his thobe)
        static readonly Color Shade = new Color(0.1f, 0.1f, 0.22f, 0.34f), ArmShadow = new Color(0.1f, 0.1f, 0.22f, 0.3f);

        readonly Transform _root, _kid, _body;
        readonly LineRenderer _edgeR, _edgeL, _sleeveR, _sleeveL, _line, _glow, _shadowR, _shadowL;
        readonly SpriteRenderer _handR, _handL, _piece, _nocked, _patch, _worn, _chest, _wound;
        readonly SpriteMask _mask;
        readonly Vector3[] _pts = new Vector3[3];
        WeaponLooks.Kit _kit;
        WeaponLooks.Ammo _ammo;
        bool _on, _shown;
        float _flapT = 1f;                   // المهفّة's flap after each shot (0 to 1)
        float _aimK, _side, _sideK, _t, _since = 9f, _hold, _bumpT = 1f, _wornScale = 1f;
        int _elbowR, _elbowL;
        Vec2 _p;
        Vector2 _d = Vector2.up;
        bool _hasAim;
        // الخذروف: how far the string is wound round the top in her hand (0 just thrown, 1 wound), and the string's points
        float _windK = 1f;
        readonly Vector3[] _str = new Vector3[StrPoints];
        const int StrPoints = 12;
        const float TopInHand = 1.6f;       // the top drawn a little big in her hand, so its wound string reads
        static readonly Vector2 StringEnd = new Vector2(43f, 24.5f);   // where the string leaves the wound top (sprite pixels from its middle)

        /// <summary>A نبّاطة or a bow this level (not the football).</summary>
        public bool On => _on;
        public bool Bow => _on && _kit.bow;
        /// <summary>His arms and weapon are showing (not while he holds his hem up to catch dates).</summary>
        public bool Shown => _on && _shown;

        public WeaponRig(Transform root, Transform kid, Transform body)
        {
            _root = root;
            _kid = kid;
            _body = body;
            var taper = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.86f));
            // his arms are the same cloth as his thobe: so they stand out over it, his chest goes into shade while he aims
            // and each arm casts a soft shadow, both kept inside his body's outline by a mask of the body picture
            var mg = new GameObject("Body mask");
            mg.transform.SetParent(body, false);
            _mask = mg.AddComponent<SpriteMask>();
            _mask.isCustomRangeActive = true;
            _mask.backSortingOrder = 41;          // it masks order 42 only: the shade and the shadows
            _mask.frontSortingOrder = 42;
            _chest = Art.SpriteObj("Chest shade", body, Art.SoftDisc(), Shade, 42);
            _chest.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _chest.transform.localPosition = new Vector3(-0.03f, 1.0f, 0f);
            _chest.transform.localScale = new Vector3(3.4f, 2.7f, 1f);           // about 50 x 40 board units (the disc is 32)
            _shadowR = Line("Arm shadow R", 42, 13f, true, taper);
            _shadowL = Line("Arm shadow L", 42, 13f, true, taper);
            _shadowR.maskInteraction = _shadowL.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _shadowR.startColor = _shadowR.endColor = _shadowL.startColor = _shadowL.endColor = ArmShadow;
            _edgeR = Line("Sleeve edge R", 51, EdgeW, false, taper);
            _edgeL = Line("Sleeve edge L", 51, EdgeW, false, taper);
            _sleeveR = Line("Sleeve R", 52, SleeveW, false, taper);
            _sleeveL = Line("Sleeve L", 52, SleeveW, false, taper);
            _piece = Art.SpriteObj("Weapon", root, null, Color.white, 53);
            _glow = Line("Bands glow", 53, 6f, true, null);
            _line = Line("Bands", 54, 2.2f, false, null);
            _patch = Art.SpriteObj("Sling pouch", root, Art.Pill(9f, 3f), Leather, 54);
            _nocked = Art.SpriteObj("Nocked", root, null, Color.white, 55);
            _wound = Art.SpriteObj("Wound string", _nocked.transform, null, Color.white, 54);
            _wound.enabled = false;
            _handL = Art.SpriteObj("Hand L", root, Art.Disc(), Skin, 56);
            _handR = Art.SpriteObj("Hand R", root, Art.Disc(), Skin, 57);
            _handL.transform.localScale = _handR.transform.localScale = new Vector3(HandD / 32f, HandD / 32f, 1f);   // the disc is 32 units across
            _worn = Art.SpriteObj("Worn bag", body, null, Color.white, 42);
            _worn.enabled = false;
            Show(false);
        }

        LineRenderer Line(string name, int order, float width, bool soft, AnimationCurve curve)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Art.LineMat(soft);
            lr.useWorldSpace = false;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 6;
            lr.numCornerVertices = 6;
            lr.widthMultiplier = width * S;
            if (curve != null) lr.widthCurve = curve;
            lr.sortingOrder = order;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = 0;
            lr.enabled = false;
            return lr;
        }

        /// <summary>The thobe's cloth for the sleeves and its shade for their edge.</summary>
        public void SetCloth(Color cloth, Color shade)
        {
            _sleeveR.startColor = _sleeveR.endColor = _sleeveL.startColor = _sleeveL.endColor = cloth;
            _edgeR.startColor = _edgeR.endColor = _edgeL.startColor = _edgeL.endColor = shade;
        }

        /// <summary>A new level: the نبّاطة or the bow (its look from السلاح) and the حصى style (the special shots keep their own looks).</summary>
        public void Begin(Weapon weapon, string weaponId, string ammoId, Gear gear, float kidScale)
        {
            _on = weapon != Weapon.Ball;
            _aimK = _sideK = _side = _t = _hold = 0f;
            _since = 9f;
            _bumpT = 1f;
            _hasAim = false;
            _elbowR = _elbowL = 0;
            if (!_on) { Show(false); _worn.enabled = false; return; }
            _kit = WeaponLooks.Get(weaponId);
            _ammo = WeaponLooks.AmmoFor(_kit.id, gear, ammoId);
            _piece.sprite = _kit.piece != null && !_kit.top ? Sprites.Get(_kit.piece) : null;   // the top is held, not a fork
            _flapT = 1f;
            float ps = _kit.bow ? BowScale : ForkScale;
            _piece.transform.localScale = new Vector3(ps, ps, 1f);
            _nocked.sprite = Sprites.Get(WeaponLooks.ShotSprite(_ammo, _kit));
            _nocked.transform.localScale = Vector3.one * (_kit.bow ? ArrowScale : NockedRock);
            _line.startColor = _line.endColor = _kit.line;
            _line.widthMultiplier = (_kit.bow ? Mathf.Max(1.4f, _kit.lineWidth) : _kit.lineWidth) * S;
            // the weapon, its string or bands and the shot on it go in front of him (they are kept clear of his eyes)
            _piece.sortingOrder = 53;
            _line.sortingOrder = 54;
            _nocked.sortingOrder = 55;
            _windK = 1f;
            _wound.sprite = _kit.top ? Sprites.Get("ammo/top_wound") : null;
            _wound.enabled = false;
            if (_kit.top)
            {
                // the top, its wound string, then the loose string to her finger, all under her hands (56, 57)
                _nocked.sortingOrder = 53;
                _wound.sortingOrder = 54;
                _line.sortingOrder = 55;
                _line.positionCount = 0;
            }
            var g = _kit.line;
            g.a = 0.55f;
            _glow.startColor = _glow.endColor = g;
            // the bag he wears: the مخباة in front at his hip, the جعبة behind him
            _worn.sprite = Sprites.Get(_kit.worn);
            _worn.enabled = _worn.sprite != null;
            var wt = _worn.transform;
            if (_kit.bow)
            {
                _worn.sortingOrder = 39;
                wt.localPosition = new Vector3(QuiverAt.x, QuiverAt.y, 0f);
                wt.localRotation = Quaternion.Euler(0, 0, QuiverTilt);
                _wornScale = QuiverScale / kidScale;
            }
            else
            {
                _worn.sortingOrder = 42;
                wt.localPosition = new Vector3(PouchAt.x, PouchAt.y, 0f);
                wt.localRotation = Quaternion.Euler(0, 0, 4f);
                _wornScale = PouchScale / kidScale;
            }
            wt.localScale = new Vector3(_wornScale, _wornScale, 1f);
            Show(true);
        }

        public void Show(bool on)
        {
            _shown = on;
            _edgeR.enabled = _edgeL.enabled = _sleeveR.enabled = _sleeveL.enabled = on;
            _handR.enabled = _handL.enabled = on;
            _piece.enabled = on && _piece.sprite != null;
            _line.enabled = on && !(_on && _kit.fan);
            _mask.enabled = _chest.enabled = _shadowR.enabled = _shadowL.enabled = on;
            _glow.enabled = on && _on && _kit.glow;
            _patch.enabled = on && _on && !_kit.bow && !_kit.NoBands;
            if (!on) _nocked.enabled = _wound.enabled = false;
        }

        /// <summary>His body's picture (with or without its arms): the shade and the arm shadows stay inside it.</summary>
        public void SetBodySprite(Sprite s) => _mask.sprite = s;

        /// <summary>The aim (from the guide): where the shots leave and which way.</summary>
        public void Aim(Vec2 launch, Vec2 dir)
        {
            _p = launch;
            Vector2 d = BoardSpace.DirToWorld(dir);
            if (d.sqrMagnitude > 1e-8f) _d = d.normalized;
            _hasAim = true;
        }

        /// <summary>A shot left: the pouch or string snaps forward.</summary>
        public void Shot()
        {
            _flapT = 0f;
            _t = 0f;
            _since = 0f;
            _hold = 0.35f;
            _windK = 0f;
        }

        /// <summary>A حصاة or an arrow went into his bag: it bumps.</summary>
        public void Bump() => _bumpT = 0f;

        /// <summary>The mouth of his bag (world): where the حصى drop in and the arrows fly back to.</summary>
        public Vector3 BagWorld
        {
            get
            {
                if (!_on || !_worn.enabled) return Vector3.zero;
                var wt = _worn.transform;
                return wt.TransformPoint(new Vector3(0f, _kit.bow ? 0.2f : -0.03f, 0f));
            }
        }

        /// <summary>
        /// Once a frame after his body moved. aiming: the pull is armed; tension: how far it stretches (0 to 1); streaming:
        /// more shots of this turn are still to leave (gap seconds apart); raise: a cheer lifts the weapon (0 to 1);
        /// visible: not while he catches dates in his hem.
        /// </summary>
        public void Tick(float dt, bool aiming, float tension, bool streaming, float gap, float raise, bool visible)
        {
            if (!_on) return;
            // his bag bumps when a shot drops in (it stays on him while he catches dates)
            if (_bumpT < 1f)
            {
                _bumpT = Mathf.Min(1f, _bumpT + dt / 0.22f);
                float b = 1f + 0.16f * Mathf.Sin(_bumpT * Mathf.PI) * (1f - _bumpT * 0.5f);
                _worn.transform.localScale = new Vector3(_wornScale * (2f - b), _wornScale * b, 1f);
            }
            if (visible != _shown) Show(visible);
            if (!_shown) return;
            _since += dt;
            if (_hold > 0f) _hold -= dt;
            bool up = _hasAim && (aiming || streaming || _hold > 0f);
            _aimK = Mathf.MoveTowards(_aimK, up ? 1f : 0f, dt * (up ? 7f : 4f));
            float k = Ease.InOutQuad(_aimK);
            // the weapon goes in the hand on the side he aims to (not flickering when he aims straight up)
            if (up) { if (_d.x < -0.15f) _side = 1f; else if (_d.x > 0.15f) _side = 0f; }
            else if (_aimK <= 0f) _side = 0f;
            _sideK = Mathf.MoveTowards(_sideK, _side, dt * 7f);
            float sk = Ease.InOutQuad(_sideK);
            bool rightSide = sk < 0.5f;
            float side = 1f - 2f * sk;                                         // +1: the weapon in his right hand
            // the pull: the finger's stretch while he aims; between shots of a stream he pulls again (snapped at each shot)
            float want = aiming ? Mathf.Max(0.15f, tension) : streaming ? 0.75f : 0f;
            float rate = aiming ? 10f : streaming ? 0.9f / Mathf.Max(gap * 0.7f, 0.04f) : 6f;
            _t = Mathf.MoveTowards(_t, want, dt * rate);
            bool loaded = aiming || streaming && _since > gap * 0.45f;
            float draw = k * (loaded ? 0.45f + 0.55f * _t : 0f);              // 1: the string or pouch at his jaw
            // after each shot his pulling hand flies back past his jaw (the follow-through) and comes back for the next
            float follow = loaded ? 0f : _since < 0.06f ? _since / 0.06f : Mathf.Max(0f, 1f - (_since - 0.06f) / 0.3f);

            Vector3 restR = KidPoint(Vector2.Lerp(RestR, Raised, raise)), restL = KidPoint(RestL);
            float lean = _kid.localEulerAngles.z;
            Vector3 d = new Vector3(_d.x, _d.y, 0f);
            float aimAngle = Mathf.Atan2(_d.y, _d.x) * Mathf.Rad2Deg;
            // as in the references: the weapon arm stretches toward the target and the other hand pulls back to an anchor
            // at his jaw, the shot line running from the anchor through the weapon. He faces us and his eyes are big, so
            // the anchor slides out along his jaw the steeper he aims, to keep that line (and the weapon) clear of his eyes
            float ax = Mathf.Max(6f, 21f - 13f * Mathf.Abs(_d.x) / Mathf.Max(_d.y, 0.05f));
            Vector3 anchor = BodyPoint(new Vector2(side * ax / Canvas, AnchorY / Canvas));
            Vector3 perp = rightSide ? new Vector3(-_d.y, _d.x, 0f) : new Vector3(_d.y, -_d.x, 0f);   // across the shot, upward
            Vector3 grip, pull;
            Vector3? topGuide = null;
            float rot;
            if (_kit.bow)
            {
                // the bow: upright in his fist at rest; in the aim, held out on the shot line, a little further the
                // steeper he aims so its limbs pass over his eyes (its target side is its left)
                float reachOut = Mathf.Lerp(28f, 33f, Mathf.InverseLerp(0.8f, 1f, _d.y));
                grip = Vector3.Lerp(restR, anchor + d * (reachOut * S), k);
                rot = Mathf.LerpAngle(lean - 4f + raise * 25f, aimAngle - 180f, k);
                Place(_piece.transform, grip, rot);
                Vector3 tipA = grip + Turn(rot, _kit.tipA * BowScale), tipB = grip + Turn(rot, _kit.tipB * BowScale);
                Vector3 back = Quaternion.Euler(0, 0, rot) * Vector3.right;      // away from the target
                Vector3 n0 = (tipA + tipB) * 0.5f;
                pull = Vector3.Lerp(n0, anchor, draw);
                tipA.z = tipB.z = pull.z = Z - 0.001f;                            // the string over the limbs
                if ((pull - n0).sqrMagnitude > 0.3f * S * 0.3f * S)
                {
                    _pts[0] = tipA; _pts[1] = pull; _pts[2] = tipB;
                    _line.positionCount = 3;
                }
                else
                {
                    _pts[0] = tipA; _pts[1] = tipB;
                    _line.positionCount = 2;
                }
                _line.SetPositions(_pts);
                // the arrow on the string, pointing at the target
                bool nock = loaded && k > 0.6f;
                _nocked.enabled = nock;
                if (nock) Place(_nocked.transform, pull - back * (ArrowHalf * S), rot + 180f, Z - 0.002f);
                ShotOrigin = BoardSpace.ToBoard(anchor + d * (15.75f * S));      // a flying arrow's middle as it leaves the string
            }
            else if (_kit.top)
            {
                TopThrow(dt, k, sk, rightSide, loaded, streaming, draw, restR, restL, anchor, d, perp, aimAngle, lean, out grip, out pull, out topGuide);
                rot = 0f;
            }
            else
            {
                // the fork: upright in his fist at rest, its bands hanging slack between the prongs; in the aim it stands
                // across the shot line with the gap between its prongs on it, and the pouch is drawn back to his jaw
                Vector3 tips = anchor + d * (26f * S);
                float forkRot = Mathf.Atan2(perp.y, perp.x) * Mathf.Rad2Deg - 90f;
                grip = Vector3.Lerp(restR, tips - perp * (18.4f * ForkScale * S), k);
                rot = Mathf.LerpAngle(lean - 12f + raise * 20f, forkRot, k);
                if (_kit.fan && _flapT < 1f)
                {
                    // the fan swings forward through the shot and springs back: the gust that sends it
                    _flapT = Mathf.Min(1f, _flapT + Time.deltaTime / 0.28f);
                    rot += (rightSide ? -1f : 1f) * 38f * Mathf.Sin(_flapT * Mathf.PI) * (1f - 0.4f * _flapT);
                }
                Place(_piece.transform, grip, rot);
                Vector3 tipA = grip + Turn(rot, _kit.tipA * ForkScale), tipB = grip + Turn(rot, _kit.tipB * ForkScale);
                Vector3 up2 = Quaternion.Euler(0, 0, rot) * Vector3.up;
                Vector3 slack = (tipA + tipB) * 0.5f - up2 * (7f * S);
                Vector3 q = Vector3.Lerp(slack, anchor, draw);
                _pts[0] = tipA; _pts[1] = q; _pts[2] = tipB;
                if (_kit.NoBands)
                {
                    // no bands: she holds the حصاة in her pulling hand, drawn back to her jaw, until the flap or the spin-release
                    _line.positionCount = 0;
                    if (_kit.top) q = Vector3.Lerp(grip, anchor, draw);
                }
                else
                {
                    _line.positionCount = 3;
                    _line.SetPositions(_pts);
                }
                if (_glow.enabled) { _glow.positionCount = 3; _glow.SetPositions(_pts); }
                Place(_patch.transform, q, Mathf.Atan2(_d.y, _d.x) * Mathf.Rad2Deg * k + rot * (1f - k), Z - 0.001f);
                bool nock = loaded && k > 0.6f;
                _nocked.enabled = nock;
                if (nock) Place(_nocked.transform, q, _ammo.id == "rocket" ? aimAngle : 0f, Z - 0.002f);
                pull = q;
                ShotOrigin = BoardSpace.ToBoard(anchor);
            }
            // the hands: the weapon in the hand on the aim side; the other holds the pouch or string at his jaw, flies back
            // with each shot, or rests (the left on his hip)
            Vector3 pullHand = topGuide ?? (loaded ? pull : anchor - d * (9f * follow * S));
            Vector3 targetR = Vector3.Lerp(grip, Vector3.Lerp(restR, pullHand, k), sk);
            Vector3 targetL = Vector3.Lerp(Vector3.Lerp(restL, pullHand, k), grip, sk);
            _handR.sortingOrder = rightSide ? 57 : 56;
            _handL.sortingOrder = rightSide ? 56 : 57;
            // the elbows: out to his sides at rest; the weapon arm's out and a little down, the pulling arm's behind the
            // shot line (as an archer's draw elbow follows the arrow)
            Vector3 weaponHintR = new Vector3(1f, -0.4f, 0f), weaponHintL = new Vector3(-1f, -0.4f, 0f);
            Vector3 pullHintR = -d + new Vector3(0.6f, 0f, 0f), pullHintL = -d + new Vector3(-0.6f, 0f, 0f);
            Vector3 hintR = Vector3.Lerp(new Vector3(1f, -0.6f, 0f), Vector3.Lerp(weaponHintR, pullHintR, sk), k);
            Vector3 hintL = Vector3.Lerp(new Vector3(-1f, -0.6f, 0f), Vector3.Lerp(pullHintL, weaponHintL, sk), k);
            float arm = Mathf.Lerp(ArmRest, ArmAim, k);                        // his arms reach further while he aims
            Arm(_edgeR, _sleeveR, _shadowR, _handR, BodyPoint(ShoulderR), targetR, ref _elbowR, hintR, arm);
            Arm(_edgeL, _sleeveL, _shadowL, _handL, BodyPoint(ShoulderL), targetL, ref _elbowL, hintL, arm);
            var sc = Shade;
            sc.a *= k;
            _chest.color = sc;
        }

        /// <summary>
        /// الخذروف, thrown by its string (no fork, no pouch): the hand on the aim side holds the top, wound with its
        /// string, the string's end round her finger. Loading cocks it back past her jaw, further the more the pull
        /// stretches (trembling a little at full stretch), while her other hand reaches out to line the throw up. The throw
        /// whips her hand out along the aim; the string unspools after the top, springs back and hangs from her finger.
        /// In a stream she winds the next one, her free hand circling it as the coils come back.
        /// </summary>
        void TopThrow(float dt, float k, float sk, bool rightSide, bool loaded, bool streaming, float draw, Vector3 restR, Vector3 restL,
                      Vector3 anchor, Vector3 d, Vector3 perp, float aimAngle, float lean, out Vector3 grip, out Vector3 hand, out Vector3? guide)
        {
            _piece.enabled = false;
            _patch.enabled = false;
            bool holding = loaded || _since > (streaming ? 0.3f : 0.42f);       // a new top is in her hand
            if (holding) _windK = Mathf.MoveTowards(_windK, 1f, dt / (streaming ? 0.22f : 0.3f));
            // the throwing hand: cocked back along the shot line (and a touch outward), or whipped out past the anchor
            float cock = loaded ? draw : holding ? 0.45f * k : 0f;
            // cocked at her shoulder (below her chin, clear of her face), drawn further back and out as the pull stretches
            Vector3 outward = new Vector3(rightSide ? 1f : -1f, 0f, 0f);
            Vector3 cocked = anchor - d * ((11f + 15f * cock) * S) + outward * ((3f + 9f * cock) * S);
            if (cock > 0.85f) cocked += perp * (Mathf.Sin(Time.time * 58f) * 0.55f * S * (cock - 0.85f) / 0.15f);
            Vector3 thrown = anchor + d * (20f * S) + outward * (18f * S);   // the follow-through passes beside her head, not over her face
            float whip = holding ? 0f : _since < 0.07f ? Ease.OutQuad(_since / 0.07f) : Mathf.Max(0f, 1f - Ease.InOutQuad((_since - 0.07f) / 0.35f));
            Vector3 aimHand = Vector3.Lerp(cocked, thrown, whip);
            grip = Vector3.Lerp(restR, aimHand, k);
            hand = grip;
            // the top in her fingers, its tip in her palm, leaning a little with her wrist
            float topRot = Mathf.LerpAngle(lean - 6f, aimAngle - 90f, 0.3f * k) + (rightSide ? -1f : 1f) * 14f * cock;
            Vector3 topUp = Quaternion.Euler(0, 0, topRot) * Vector3.up;
            Vector3 topAt = grip + topUp * (8.5f * TopInHand * S);
            _nocked.enabled = holding;
            _wound.enabled = holding && _wound.sprite != null;
            if (holding)
            {
                Place(_nocked.transform, topAt, topRot, Z - 0.002f);
                // winding: the coils come back as she winds (a little squeeze as each turn goes on)
                var wc = Color.white; wc.a = Mathf.Clamp01(_windK * 1.4f - 0.15f);
                _wound.color = wc;
                _wound.transform.localPosition = new Vector3(0f, 0f, -0.0005f);
                float pulse = _windK < 1f ? 1f + 0.05f * Mathf.Sin(_windK * Mathf.PI * 6f) : 1f;
                _nocked.transform.localScale = new Vector3(TopInHand * pulse, TopInHand, 1f);
            }
            // her other hand: raised beside her head on its own side, leaning toward the target, while she aims (reaching
            // across, it covered her face); circling the top while she winds it
            Vector3 guideShoulder = BodyPoint(rightSide ? ShoulderL : ShoulderR);
            Vector3 lineUp = guideShoulder + (-outward * 25f + Vector3.up * 11f + d * 7f) * S;
            Vector3 g = lineUp;
            if (holding && _windK < 1f)
            {
                float a = _windK * Mathf.PI * 6f;
                g = topAt + (Quaternion.Euler(0, 0, topRot) * new Vector3(Mathf.Cos(a) * 11f * S, (2f + Mathf.Sin(a) * 4f) * S, 0f));
            }
            guide = g;                                                         // Tick eases it in from her rest pose
            // the string: from her finger to the wound top; or flying out after the thrown top and springing back;
            // or, the top gone and the next not in her hand yet, hanging slack from her finger
            Vector3 finger = grip + topUp * (2.5f * S);
            float ppu = _nocked.sprite != null ? _nocked.sprite.pixelsPerUnit : 600f;
            if (holding)
            {
                Vector3 end = topAt + Quaternion.Euler(0, 0, topRot) * new Vector3(StringEnd.x / ppu * TopInHand, StringEnd.y / ppu * TopInHand, 0f);
                for (int i = 0; i < StrPoints; i++)
                {
                    float u = i / (float)(StrPoints - 1);
                    Vector3 p = Vector3.Lerp(finger, end, u);
                    p.y -= Mathf.Sin(u * Mathf.PI) * 2.2f * S;                   // a little slack
                    _str[i] = p;
                }
            }
            else
            {
                float t = _since;
                // out: the string pays out after the top (as long as the hand-to-top flight), then springs back with a whip
                float len = t < 0.09f ? 46f * Ease.OutQuad(t / 0.09f) : Mathf.Lerp(46f, 11f, Ease.OutQuad(Mathf.Clamp01((t - 0.09f) / 0.24f)));
                float wave = t < 0.09f ? 3f : 7f * Mathf.Max(0f, 1f - (t - 0.09f) / 0.3f);
                float sag = Mathf.Clamp01((t - 0.12f) / 0.25f);              // back at her hand, it falls and hangs
                Vector3 outDir = Vector3.Slerp(d, Vector3.down, sag * 0.85f).normalized;
                Vector3 side2 = new Vector3(-outDir.y, outDir.x, 0f);
                for (int i = 0; i < StrPoints; i++)
                {
                    float u = i / (float)(StrPoints - 1);
                    Vector3 p = finger + outDir * (len * u * S);
                    p += side2 * (Mathf.Sin(u * Mathf.PI * 2.2f - t * 38f) * wave * u * (1f - 0.35f * u) * S);
                    p.x += Mathf.Sin(Time.time * 3.1f + u * 2f) * 1.2f * u * sag * S;    // it sways a little as it hangs
                    _str[i] = p;
                }
            }
            for (int i = 0; i < StrPoints; i++) _str[i].z = Z - 0.001f;
            _line.startColor = _line.endColor = _kit.line;
            _line.widthMultiplier = _kit.lineWidth * S;
            _line.positionCount = StrPoints;
            _line.SetPositions(_str);
            ShotOrigin = BoardSpace.ToBoard(anchor + d * (13f * S) + outward * (16f * S));   // where the top leaves her hand, beside her head
        }

        /// <summary>Where a shot leaves his weapon (board units): the pouch at his jaw, or an arrow's middle on the string.
        /// The shots are drawn from here and ease onto their real path (which starts at the launch point, at his tummy).</summary>
        public Vec2 ShotOrigin { get; private set; }

        /// <summary>A two-bone arm from the shoulder to the target (each bone this long), the elbow bent toward hint.</summary>
        void Arm(LineRenderer edge, LineRenderer fill, LineRenderer shadow, SpriteRenderer hand, Vector3 shoulder, Vector3 target, ref int elbow, Vector3 hint, float bone)
        {
            Vector3 st = target - shoulder;
            st.z = 0f;
            float a = bone * S, b = bone * S;
            float dist = Mathf.Clamp(st.magnitude, 0.0005f, (a + b) * 0.999f);
            Vector3 dir = st.sqrMagnitude > 1e-10f ? st.normalized : Vector3.down;
            float cos = (a * a + dist * dist - b * b) / (2f * a * dist);
            float alpha = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 e1 = shoulder + Quaternion.Euler(0, 0, alpha) * dir * a;
            Vector3 e2 = shoulder + Quaternion.Euler(0, 0, -alpha) * dir * a;
            float s1 = Vector3.Dot(e1 - shoulder, hint), s2 = Vector3.Dot(e2 - shoulder, hint);
            if (elbow == 0) elbow = s1 >= s2 ? 1 : -1;
            else if (elbow > 0 && s2 > s1 + 2f * S) elbow = -1;
            else if (elbow < 0 && s1 > s2 + 2f * S) elbow = 1;
            Vector3 e = elbow > 0 ? e1 : e2;
            Vector3 at = shoulder + dir * dist;                                  // the target, or as near as the arm reaches
            Vector3 cuff = at - (at - e).normalized * (2.6f * S);                // the sleeve ends under the hand
            shoulder.z = e.z = cuff.z = at.z = Z;
            _pts[0] = shoulder; _pts[1] = e; _pts[2] = cuff;
            edge.positionCount = fill.positionCount = 3;
            edge.SetPositions(_pts);
            fill.SetPositions(_pts);
            // its shadow falls a little down and to the right, onto his thobe
            var off = new Vector3(1.4f * S, -2f * S, 0f);
            _pts[0] += off; _pts[1] += off; _pts[2] = at + off;
            shadow.positionCount = 3;
            shadow.SetPositions(_pts);
            hand.transform.localPosition = at;
        }

        Vector3 KidPoint(Vector2 board)
        {
            var p = _root.InverseTransformPoint(_kid.TransformPoint(new Vector3(board.x * S, board.y * S, 0f)));
            p.z = Z;
            return p;
        }

        Vector3 BodyPoint(Vector2 canvas)
        {
            var p = _root.InverseTransformPoint(_body.TransformPoint(new Vector3(canvas.x, canvas.y, 0f)));
            p.z = Z;
            return p;
        }

        static Vector3 Turn(float deg, Vector2 board) => Quaternion.Euler(0, 0, deg) * new Vector3(board.x * S, board.y * S, 0f);

        static void Place(Transform t, Vector3 at, float deg, float z = Z)
        {
            at.z = z;
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, 0, deg);
        }
    }
}
