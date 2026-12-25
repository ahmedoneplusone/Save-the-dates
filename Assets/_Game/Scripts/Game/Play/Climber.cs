using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.UI;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// A harvest-day farmer on one of the two big palms (update 1.6), jointed parts posed every frame. He climbs with the
    /// كَرّ, the palm-fibre rope round the trunk and his lower back with a padded strap where it presses: he leans in and
    /// flicks the rope up the trunk, then walks his feet up under him. He keeps just below the lowest bunches on his side,
    /// so he stays in sight, and nets the bunches on his side: turns to them, throws a net that opens in the air, holds its
    /// cord, tugs it shut round the bunch, lets go and turns back to his palm.
    /// Board units, y down. He is posed as the left farmer, facing his palm; the right one is the same pose mirrored.
    /// The numbers match the parts drawn by Tools/boss/climbers.py (each part turns about its joint; limbs hang down).
    /// </summary>
    public sealed class Climber
    {
        // ---- the rig: points on the upright torso from the hip, and the bones
        static readonly Vector2 Neck = new Vector2(-1.0f, -29.0f), Shoulder = new Vector2(0.8f, -26.2f),
                                Pad = new Vector2(5.4f, -7.2f), HipJoint = new Vector2(-0.4f, -2.0f);
        const float Upper = 15.0f, Fore = 16.5f, Thigh = 19.2f, Shin = 18.4f, Sole = 4.6f;
        const float Reach = 29f;          // his hips from the trunk
        const float RopeUp = 10f;         // the rope meets the trunk this far above his hips
        const float Lean = 26f;           // degrees back from upright, sitting in the rope
        const float Far = 0.8f;           // the far arm and leg, in his own shade

        // ---- the climb: one step of the كَرّ
        public const float Step = 14f, StepTime = 0.56f;
        public const float MinHip = 300f, MaxHip = 610f;

        // ---- a throw (seconds from its start)
        const float TurnTime = 0.16f, Wind = 0.42f, Release = 0.50f, Flight = 0.45f, Land = Release + Flight, Tug = 1.2f, LetGo = 1.32f, End = 1.5f;

        // the trunk's inner edge (left palm, from bg_palms_left_trunk), every 40 units from y 100; the right one mirrors it
        static readonly float[] EdgeX = { 33.3f, 30.0f, 27.0f, 24.0f, 21.3f, 19.0f, 16.7f, 15.0f, 13.3f, 12.0f, 11.0f, 10.3f, 10.0f, 10.0f, 10.0f, 10.0f };

        static float Edge(float y)
        {
            float k = (y - 100f) / 40f;
            if (k <= 0f) return EdgeX[0];
            if (k >= EdgeX.Length - 1) return EdgeX[EdgeX.Length - 1];
            int i = (int)k;
            return Mathf.Lerp(EdgeX[i], EdgeX[i + 1], k - i);
        }

        sealed class Throw
        {
            public Vector2 target;        // board point, in his (left) frame
            public Vector2 tie;           // where the cord ends on the bunch once it is wrapped
            public string netSprite;
            public Action landed;
        }

        struct Pose
        {
            public float hipY, hipIn, lean, ropeY, foot0, foot1, lift0, lift1, turn, headTilt;
            public bool throwing, ball;
            public Vector2 hand;
        }

        readonly bool _mirror;
        readonly Transform _root;
        readonly SpriteRenderer _torso, _head, _armN, _foreN, _armF, _foreF, _thighN, _shinN, _footN, _thighF, _shinF, _footF, _pad, _ball;
        readonly SpriteRenderer _ropeNear, _ropeFar, _ropeWrap;
        readonly SpriteRenderer _net, _netBall, _cord;          // in flight, in front of the dates
        readonly List<Throw> _queue = new List<Throw>();
        Throw _throw;
        float _hip, _goal, _stepT = -1f, _stepDy, _throwT = -1f, _t, _cordFade = -1f;
        float _wander, _restless = 4f;          // now and then he shifts a step or two down the trunk and back
        Vector2 _windFrom, _releaseAt, _lastHand, _cordA, _cordB;
        bool _released, _landed, _tugged, _letGo;
        Color _tint = Color.white;

        public Climber(Transform parent, bool right, string look, float startHip, float goal)
        {
            _mirror = right;
            _root = new GameObject(right ? "Climber R" : "Climber L").transform;
            _root.SetParent(parent, false);
            var group = _root.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = 7;                                  // behind the dates, in front of the fronds and the palm
            string p = "boss/climber_" + look + "_";
            _armF = Part(p + "arm", 0); _foreF = Part(p + "forearm", 1);
            _thighF = Part(p + "thigh", 2); _shinF = Part(p + "shin", 3); _footF = Part(p + "foot", 4);
            _ropeFar = Rope("boss/rope", 5);
            _pad = Part("boss/climb_pad", 6);
            _thighN = Part(p + "thigh", 7);
            _torso = Part(p + "torso", 8);
            _shinN = Part(p + "shin", 9); _footN = Part(p + "foot", 10);
            _ropeNear = Rope("boss/rope", 11); _ropeWrap = Rope("boss/rope", 11);
            _head = Part(p + "head", 12);
            _armN = Part(p + "arm", 13); _foreN = Part(p + "forearm", 14);
            _ball = Part("boss/net_ball", 15);
            _ball.enabled = false;
            _net = Art.SpriteObj("Net in flight", parent, null, Color.white, 30);
            _netBall = Art.SpriteObj("Net bundle in flight", parent, Sprites.Get("boss/net_ball"), Color.white, 31);
            _cord = Art.SpriteObj("Net cord", parent, Sprites.Get("boss/cord"), Color.white, 29);
            _cord.drawMode = SpriteDrawMode.Tiled;
            _cord.tileMode = SpriteTileMode.Continuous;
            _net.enabled = _netBall.enabled = _cord.enabled = false;
            _hip = startHip;
            _goal = Mathf.Clamp(goal, MinHip, MaxHip);
            Apply(Idle());
        }

        SpriteRenderer Part(string sprite, int order) => Art.SpriteObj(sprite, _root, Sprites.Get(sprite), Color.white, order);

        SpriteRenderer Rope(string sprite, int order)
        {
            var sr = Part(sprite, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            return sr;
        }

        public void Destroy()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            foreach (var sr in new[] { _net, _netBall, _cord }) if (sr != null) Object.Destroy(sr.gameObject);
        }

        /// <summary>The time of day's light on him (night, dusk); his far arm and leg a shade darker.</summary>
        public void Tint(Color c)
        {
            _tint = c;
            foreach (var sr in new[] { _torso, _head, _armN, _foreN, _thighN, _shinN, _footN, _pad, _ball, _ropeNear, _ropeFar, _ropeWrap }) sr.color = c;
            var far = new Color(c.r * Far, c.g * Far, c.b * Far, c.a);
            foreach (var sr in new[] { _armF, _foreF, _thighF, _shinF, _footF }) sr.color = far;
            _ropeFar.color = far;
            _cord.color = _net.color = _netBall.color = c;
        }

        /// <summary>Climb to keep his hips at this height (he gets there a step at a time).</summary>
        public void ClimbTo(float hipY) => _goal = Mathf.Clamp(hipY, MinHip, MaxHip);

        public bool Busy => _throw != null || _queue.Count > 0;

        /// <summary>
        /// Net a bunch: target is its centre, tie where the net is drawn shut (board units), netSprite the net of its
        /// shape; landed runs when the net lands on it (the bunch then wraps itself up).
        /// </summary>
        public void Net(Vector2 target, Vector2 tie, string netSprite, Action landed)
        {
            _queue.Add(new Throw { target = Frame(target), tie = Frame(tie), netSprite = netSprite, landed = landed });
        }

        Vector2 Frame(Vector2 board) => _mirror ? new Vector2(390f - board.x, board.y) : board;

        // ------------------------------------------------------------------ frame

        public void Tick(float dt)
        {
            _t += dt;
            Pose pose;
            if (_throw != null)
            {
                _throwT += dt * (1f + 0.25f * Mathf.Min(2, _queue.Count));     // brisker with more nets to go
                pose = ThrowPose();
            }
            else if (_stepT >= 0f)
            {
                _stepT += dt;
                if (_stepT >= StepTime) { _hip += _stepDy; _stepT = -1f; pose = Idle(); }
                else pose = StepPose(_stepT / StepTime);
            }
            else
            {
                if (_queue.Count > 0) { StartThrow(0f); pose = ThrowPose(); }
                else
                {
                    float d = Mathf.Clamp(_goal + _wander, MinHip, MaxHip) - _hip;
                    if (Mathf.Abs(d) > 1.5f) { _stepDy = Mathf.Clamp(d, -Step, Step); _stepT = 0f; pose = StepPose(0f); }
                    else
                    {
                        pose = Idle();
                        _restless -= dt;
                        if (_restless <= 0f)
                        {
                            _restless = UnityEngine.Random.Range(5f, 9f);
                            _wander = _wander != 0f ? 0f : Step * UnityEngine.Random.Range(1, 3);    // down and back: never up behind the bunches
                        }
                    }
                }
            }
            Apply(pose);
            TickFlight(dt);
        }

        void StartThrow(float t)
        {
            _throw = _queue[0];
            _queue.RemoveAt(0);
            _throwT = t;
            _released = _landed = _tugged = _letGo = false;
            _windFrom = _lastHand;
        }

        // ------------------------------------------------------------------ poses

        Pose Base()
        {
            return new Pose { hipY = _hip, lean = Lean, ropeY = _hip - RopeUp, foot0 = _hip + 15f, foot1 = _hip + 19f, turn = 1f };
        }

        Pose Idle()
        {
            var p = Base();
            p.lean = Lean + 1.4f * Mathf.Sin(_t * 1.9f);                // breathing
            p.headTilt = 3f * Mathf.Sin(_t * 0.7f) - 1.5f;              // looking about
            return p;
        }

        static float Win(float u, float a, float b) => Mathf.Clamp01((u - a) / (b - a));
        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
        static float Bump(float u, float a, float b) { float k = Win(u, a, b); return k > 0f && k < 1f ? Mathf.Sin(Mathf.PI * k) : 0f; }

        /// <summary>One كَرّ step, u from 0 to 1: lean in and flick the rope up (down) the trunk, then walk the feet after it.</summary>
        Pose StepPose(float u)
        {
            var p = Base();
            float dy = _stepDy;
            p.ropeY = _hip - RopeUp + dy * Smooth(Win(u, 0f, 0.32f));
            p.hipIn = 4f * Bump(u, 0f, 0.42f);
            p.lean = Lean - 10f * Bump(u, 0f, 0.42f);
            p.hipY = _hip + dy * Smooth(Win(u, 0.28f, 1f));
            float a = Win(u, 0.30f, 0.62f), b = Win(u, 0.60f, 0.94f);
            p.foot0 = _hip + 15f + dy * Smooth(a);
            p.foot1 = _hip + 19f + dy * Smooth(b);
            p.lift0 = a > 0f && a < 1f ? Mathf.Sin(Mathf.PI * a) : 0f;
            p.lift1 = b > 0f && b < 1f ? Mathf.Sin(Mathf.PI * b) : 0f;
            p.headTilt = -5f * Bump(u, 0f, 0.42f);
            return p;
        }

        Pose ThrowPose()
        {
            float t = _throwT;
            bool more = _queue.Count > 0;
            var p = Base();
            p.lean = Lean;
            if (t < TurnTime) p.turn = 1f - 2f * Smooth(t / TurnTime);
            else if (t < End - 0.16f || more) p.turn = -1f;
            else p.turn = -1f + 2f * Smooth((t - (End - 0.16f)) / 0.16f);
            var sh = ShoulderAt(p);
            var aim = (_throw.target - sh).normalized;
            var back = sh + new Vector2(-7f, -14f);                   // wound up behind his head
            var reach = sh + aim * 26f;
            var pull = sh + new Vector2(-2f, 12f);                     // the cord tugged in to his side
            if (t >= TurnTime && t < Wind)
            {
                float k = Smooth(Win(t, TurnTime, Wind));
                p.throwing = true; p.ball = true;
                p.hand = Vector2.Lerp(_windFrom, back, k);
                p.lean = Lean + 4f;
            }
            else if (t >= Wind && t < Release + 0.04f)
            {
                p.throwing = true; p.ball = t < Release;
                p.hand = Vector2.Lerp(back, reach, Smooth(Win(t, Wind, Release)));
            }
            else if (t >= Release + 0.04f && t < Land)
            {
                p.throwing = true; p.hand = reach;
            }
            else if (t >= Land && t < Tug)
            {
                float k = Smooth(Win(t, Land + 0.04f, Tug));
                p.throwing = true; p.hand = Vector2.Lerp(reach, pull, k);
                p.lean = Lean + 6f * k;
            }
            else if (t >= Tug && (t < End - 0.16f || more))
            {
                p.throwing = true; p.hand = pull; p.lean = Lean + 6f;
            }
            p.headTilt = t >= TurnTime && t < End - 0.16f ? -8f : 0f;
            // the net leaves his hand, flies, lands; he tugs it shut, lets go of the cord
            if (!_released && t >= Release) { _released = true; _releaseAt = reach; Fly(); Sound.I?.Play("net_throw", 0.7f, UnityEngine.Random.Range(0.95f, 1.08f)); }
            if (_released && !_landed && t >= Land) { _landed = true; _net.enabled = _netBall.enabled = false; _throw.landed?.Invoke(); }
            if (_landed && !_tugged && t >= Land + 0.06f) { _tugged = true; Sound.I?.Play("hit_net", 0.45f, 0.8f); }
            if (_landed && !_letGo && t >= LetGo) { _letGo = true; _cordFade = 0f; }
            if (t >= LetGo && more) { StartThrow(TurnTime); _windFrom = pull; }
            else if (t >= End) { _throw = null; _throwT = -1f; }
            return p;
        }

        Vector2 ShoulderAt(in Pose p)
        {
            float s = p.turn;
            float lean = Mathf.Lerp(-p.lean * 0.4f, p.lean, (s + 1f) / 2f);
            var H = new Vector2(Edge(p.hipY) + Reach - p.hipIn, p.hipY);
            return H + Rot(new Vector2(Shoulder.x * s, Shoulder.y), lean);
        }

        // ------------------------------------------------------------------ the net in the air

        void Fly()
        {
            _net.sprite = Sprites.Get(_throw.netSprite);
            _net.enabled = _netBall.enabled = _cord.enabled = true;
            _cordFade = -1f;
            _cord.color = _tint;
        }

        void TickFlight(float dt)
        {
            if (_throw != null && _released && !_landed)
            {
                float k = Mathf.Clamp01((_throwT - Release) / Flight);
                var at = Vector2.Lerp(_releaseAt, _throw.target, k) + new Vector2(0f, -Mathf.Sin(Mathf.PI * k) * 46f);
                // a bundle that opens out in the air into the net that comes down over the bunch
                float open = Smooth(Win(k, 0.3f, 0.85f));
                PlaceFree(_netBall, at, k * 300f, 1f + 0.5f * open, 1f - open);
                PlaceFree(_net, at, (1f - k) * 50f, 0.3f + 1.0f * open, open, 0.6f + 0.4f * open);
                _cordA = _lastHand; _cordB = at;
                Cord(_cordA, _cordB);
            }
            else if (_throw != null && _landed && !_letGo)
            {
                _cordA = _lastHand; _cordB = _throw.tie;                 // taut from his hand to the knot while he tugs
                Cord(_cordA, _cordB);
            }
            if (_cordFade >= 0f)
            {
                // let go: his end drops and the cord fades
                _cordFade += dt / 0.2f;
                Cord(_cordA + new Vector2(0f, 14f * _cordFade), _cordB);
                var c = _tint; c.a *= Mathf.Clamp01(1f - _cordFade); _cord.color = c;
                if (_cordFade >= 1f) { _cord.enabled = false; _cordFade = -1f; _cord.color = _tint; }
            }
        }

        void PlaceFree(SpriteRenderer sr, Vector2 b, float spin, float scale, float alpha, float squash = 1f)
        {
            var w = Frame(b);
            sr.transform.localPosition = BoardSpace.ToWorld(w.x, w.y, -0.6f);
            sr.transform.localRotation = Quaternion.Euler(0, 0, _mirror ? spin : -spin);
            sr.transform.localScale = new Vector3(scale, scale * squash, 1f);
            var c = _tint; c.a *= alpha; sr.color = c;
        }

        void Cord(Vector2 a, Vector2 b)
        {
            a = Frame(a); b = Frame(b);
            var d = b - a;
            float len = d.magnitude;
            _cord.transform.localPosition = BoardSpace.ToWorld((a.x + b.x) / 2f, (a.y + b.y) / 2f, -0.6f);
            _cord.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            _cord.size = new Vector2(len * BoardSpace.Scale, 1.1f * BoardSpace.Scale);
        }

        // ------------------------------------------------------------------ posing the parts

        /// <summary>Turns a y-down vector clockwise, as seen, by deg.</summary>
        static Vector2 Rot(Vector2 v, float deg)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>The clockwise angle that turns a part hanging straight down from a to point at b.</summary>
        static float BoneAngle(Vector2 a, Vector2 b) => Mathf.Atan2(-(b.x - a.x), b.y - a.y) * Mathf.Rad2Deg;

        /// <summary>Two bones from root towards target; bend +1 puts the middle joint below the line (elbows), -1 above (knees).</summary>
        static void Ik(Vector2 root, Vector2 target, float l1, float l2, int bend, out Vector2 mid, out Vector2 end)
        {
            var dv = target - root;
            float dist = dv.magnitude;
            float d = Mathf.Clamp(dist, Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.01f);
            float a = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f));
            float phi = Mathf.Atan2(dv.y, dv.x);
            var c1 = root + l1 * new Vector2(Mathf.Cos(phi + a), Mathf.Sin(phi + a));
            var c2 = root + l1 * new Vector2(Mathf.Cos(phi - a), Mathf.Sin(phi - a));
            mid = (c1.y > c2.y) == (bend > 0) ? c1 : c2;
            end = dist > 0.001f ? root + dv / dist * d : target;
        }

        void Apply(in Pose p)
        {
            float s = p.turn;
            float lean = Mathf.Lerp(-p.lean * 0.4f, p.lean, (s + 1f) / 2f);   // facing the dates he sits up, leaning back on the rope
            var H = new Vector2(Edge(p.hipY) + Reach - p.hipIn, p.hipY);
            Vector2 T(Vector2 v) => H + Rot(new Vector2(v.x * s, v.y), lean);

            Place(_torso, H, lean, s);
            Place(_head, T(Neck), lean * 0.45f + p.headTilt, s);
            var sh = T(Shoulder);
            // the كَرّ: the strap round his lower back (it turns with him), the rope from it round the trunk
            var pad = T(Pad);
            var R = new Vector2(Edge(p.ropeY), p.ropeY);
            Rope(_ropeFar, pad + new Vector2(0f, -1.4f), R + new Vector2(0.4f, -1.6f), 2.4f);
            Rope(_ropeNear, pad, R, 2.4f);
            Rope(_ropeWrap, R, R + new Vector2(-14f, -2f), 2.4f);
            Place(_pad, pad + Rot(new Vector2(1.6f * s, 0f), lean), lean + 90f, s);
            // hands on the rope between his back and the trunk, or the near one throwing
            var gripN = Vector2.Lerp(pad, R, 0.56f);
            var gripF = Vector2.Lerp(pad, R, 0.64f) + new Vector2(0f, -1.4f);
            Arm(_armN, _foreN, sh, p.throwing ? p.hand : gripN, s, out var handN);
            Arm(_armF, _foreF, sh, s > 0f ? gripF : sh + new Vector2(8f * s, 10f), s, out _);
            _lastHand = handN;
            _ball.enabled = p.ball;
            if (p.ball) Place(_ball, handN, 0f, 1f);
            // legs: from his hips to his feet flat on the trunk
            var hj = H + Rot(HipJoint, p.lean);
            Leg(_thighN, _shinN, _footN, hj, p.foot0, p.lift0);
            Leg(_thighF, _shinF, _footF, hj, p.foot1, p.lift1);
        }

        void Arm(SpriteRenderer upper, SpriteRenderer fore, Vector2 sh, Vector2 target, float s, out Vector2 hand)
        {
            Ik(sh, target, Upper, Fore, 1, out var elbow, out hand);
            Place(upper, sh, BoneAngle(sh, elbow), s);
            Place(fore, elbow, BoneAngle(elbow, hand), s);
        }

        void Leg(SpriteRenderer thigh, SpriteRenderer shin, SpriteRenderer foot, Vector2 hj, float fy, float lift)
        {
            var ankle = new Vector2(Edge(fy) + Sole + lift * 4.5f, fy);
            Ik(hj, ankle, Thigh, Shin, -1, out var knee, out ankle);
            Place(thigh, hj, BoneAngle(hj, knee), 1f);
            Place(shin, knee, BoneAngle(knee, ankle), 1f);
            float tilt = Mathf.Atan((Edge(fy - 5f) - Edge(fy + 5f)) / 10f) * Mathf.Rad2Deg;     // the sole along the leaning trunk
            Place(foot, ankle, 90f + tilt - lift * 25f, 1f);
        }

        void Place(SpriteRenderer sr, Vector2 b, float clockwise, float sx)
        {
            float x = _mirror ? 390f - b.x : b.x;
            sr.transform.localPosition = BoardSpace.ToWorld(x, b.y, 0.2f);
            sr.transform.localRotation = Quaternion.Euler(0, 0, _mirror ? clockwise : -clockwise);
            sr.transform.localScale = new Vector3(_mirror ? -sx : sx, 1f, 1f);
        }

        void Rope(SpriteRenderer sr, Vector2 a, Vector2 b, float thick)
        {
            a = Frame(a); b = Frame(b);
            var d = b - a;
            sr.transform.localPosition = BoardSpace.ToWorld((a.x + b.x) / 2f, (a.y + b.y) / 2f, 0.2f);
            sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one;
            sr.size = new Vector2(d.magnitude * BoardSpace.Scale, thick * BoardSpace.Scale);
        }
    }
}
