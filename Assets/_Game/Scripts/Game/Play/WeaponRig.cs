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
        readonly SpriteRenderer _handR, _handL, _piece, _nocked, _patch, _worn, _chest;
        readonly SpriteMask _mask;
        readonly Vector3[] _pts = new Vector3[3];
        WeaponLooks.Kit _kit;
        WeaponLooks.Ammo _ammo;
        bool _on, _shown;
        float _aimK, _side, _sideK, _t, _since = 9f, _hold, _bumpT = 1f, _wornScale = 1f;
        int _elbowR, _elbowL;
        Vec2 _p;
        Vector2 _d = Vector2.up;
        bool _hasAim;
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
            _cloth = cloth;
            _shade = shade;
            Light();
        }

        Color _cloth = Color.white, _shade = Color.white;

        /// <summary>The hour's light (Lit) on his arms, his hands and what he holds: they are drawn apart from his body.</summary>
        public void Light()
        {
            Color l = Lit.Now;
            _sleeveR.startColor = _sleeveR.endColor = _sleeveL.startColor = _sleeveL.endColor = _cloth * l;
            _edgeR.startColor = _edgeR.endColor = _edgeL.startColor = _edgeL.endColor = _shade * l;
            if (_on) _line.startColor = _line.endColor = _kit.line * l;
            foreach (var sr in new[] { _handL, _handR, _piece, _patch, _nocked }) sr.sharedMaterial = Lit.Plain;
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
            _piece.sprite = Sprites.Get(_kit.piece);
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
            _line.enabled = on;
            _mask.enabled = _chest.enabled = _shadowR.enabled = _shadowL.enabled = on;
            _glow.enabled = on && _on && _kit.glow;
            _patch.enabled = on && _on && !_kit.bow;
            if (!on) _nocked.enabled = false;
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
            _t = 0f;
            _since = 0f;
            _hold = 0.35f;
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
            else
            {
                // the fork: upright in his fist at rest, its bands hanging slack between the prongs; in the aim it stands
                // across the shot line with the gap between its prongs on it, and the pouch is drawn back to his jaw
                Vector3 tips = anchor + d * (26f * S);
                float forkRot = Mathf.Atan2(perp.y, perp.x) * Mathf.Rad2Deg - 90f;
                grip = Vector3.Lerp(restR, tips - perp * (18.4f * ForkScale * S), k);
                rot = Mathf.LerpAngle(lean - 12f + raise * 20f, forkRot, k);
                Place(_piece.transform, grip, rot);
                Vector3 tipA = grip + Turn(rot, _kit.tipA * ForkScale), tipB = grip + Turn(rot, _kit.tipB * ForkScale);
                Vector3 up2 = Quaternion.Euler(0, 0, rot) * Vector3.up;
                Vector3 slack = (tipA + tipB) * 0.5f - up2 * (7f * S);
                Vector3 q = Vector3.Lerp(slack, anchor, draw);
                _pts[0] = tipA; _pts[1] = q; _pts[2] = tipB;
                _line.positionCount = 3;
                _line.SetPositions(_pts);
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
            Vector3 pullHand = loaded ? pull : anchor - d * (9f * follow * S);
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
