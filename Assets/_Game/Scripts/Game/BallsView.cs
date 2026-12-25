using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Play;
using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>
    /// The shots in flight, whatever the kid shoots: footballs (kicked), حصى from the نبّاطة, or arrows from a bow.
    /// Positions are interpolated between 240 Hz steps, with squash along the contact normal, follow-through stretch
    /// along the new path, cruise stretch, spin and a short trail; حصى and arrows also shed their style's particles
    /// (WeaponLooks, TrailFx). Looks only: the simulation is the same for all three.
    ///
    /// After the shot: footballs roll to where the first one came down and join the one ball there, which the next kick
    /// leaves from. حصى roll there too, but hop into the مخباة at his hip once he is close (he drifts over while they
    /// fly). Arrows stick in the ground where they land and fly back into the جعبة on his back when the turn is over.
    /// </summary>
    public sealed class BallsView
    {
        public enum Shot { Ball, Rock, Arrow, Top }   // Top: the خذروف's spinning top — rock physics, its own sprite

        readonly Transform _root;
        readonly List<BallView> _balls = new List<BallView>();
        readonly TrailFx _fx;
        Gear _gear = Gear.Football;
        Shot _shot = Shot.Ball;
        WeaponLooks.Ammo _ammo;
        WeaponLooks.Ammo _ballTrail;          // footballs: the skin's trail (the ember and rocket balls: their own)

        /// <summary>The developer's pick (update 1.2): every ball drawn 35% bigger than before (its physics radius,
        /// GameRules.BallRadius, grew with it from 7 to 9.45), with a 0.10 s comet trail 85% as wide as the ball.</summary>
        public const float Size = 1.35f, TrailSeconds = 0.10f, TrailWidth = 0.85f;

        /// <summary>The football's look from محل الشكل (looks only, never strength): its picture and its id (for its trail).</summary>
        public static string FootballSkin = "play/ball", FootballLook = Looks.DefaultBall;

        public static string SkinSprite(string lookId)
        {
            switch (lookId)
            {
                case "ball_blue": return "gear/skin_ball_blue";
                case "ball_yellow": return "gear/skin_ball_yellow";
                case "ball_green": return "gear/skin_ball_green";
                case "ball_black": return "gear/skin_ball_black";
                default: return "play/ball";
            }
        }

        /// <summary>What is flying: footballs, حصى or arrows.</summary>
        public Shot Mode => _shot;

        // where a حصاة drops in and the arrows fly back to (world points), and the kid's x (board units): set by the
        // session from the kid every frame
        public Vector3 PouchWorld, QuiverWorld;
        public float KidX = float.NaN;
        /// <summary>A حصاة dropped into the مخباة or an arrow into the جعبة (the kid's bag gives a little bump).</summary>
        public event Action Pocketed;
        const float PickupReach = 34f;       // board units: this close, the حصى hop from the ground into his مخباة
        /// <summary>Where the kid's weapon lets a shot go, less the launch point (board units): with a نبّاطة or bow it is
        /// at his jaw, not at the launch point, so each shot is drawn leaving from there and eases onto its real path.</summary>
        public Vector2 LaunchOffset;
        const float OffsetEase = 0.14f;      // seconds
        // One ball at his foot: the waiting balls sit behind each other, so they show as a single ball. A kick sends them
        // out of it one by one (_wait stays at his foot until the last has left); as each ball lands it rolls along the
        // ground to where the first one came down and joins the one ball there (_home), which is the next kick's ball.
        // With the نبّاطة, _home is the little heap of حصى on the ground until he picks it up; with a bow, neither is used.
        readonly BallView _home, _wait;
        int _toLaunch;                       // balls of this kick still at his foot
        /// <summary>Balls of this kick are still leaving his foot (or the نبّاطة, or the bow).</summary>
        public bool Launching => _toLaunch > 0;
        float _homeX = float.NaN;            // where this kick's balls gather (board units): the first landing, inside the launch range
        const float RollSpeed = 520f;        // board units a second along the ground

        public BallsView(Transform parent)
        {
            _root = new GameObject("Balls").transform;
            _root.SetParent(parent, false);
            _fx = new TrailFx(_root);
            _home = new BallView(this, 0, "One ball (home)");
            _wait = new BallView(this, 0, "One ball (at his foot)");
        }

        public void Prepare(int count)
        {
            while (_balls.Count < count) _balls.Add(new BallView(this, _balls.Count));
            for (int i = 0; i < _balls.Count; i++)
            {
                _balls[i].Reset(i < count);
                _balls[i].SetLook();
            }
            _toLaunch = count;
            _homeX = float.NaN;
            _fx.Clear();
            if (count == 0) { _home.Hide(); _wait.Hide(); }
        }

        /// <summary>
        /// The look of every shot. Footballs: the skin from السلاح with its trail (the ember and rocket balls their own). The
        /// نبّاطة: حصى in the chosen style; a bow: arrows in that style. The ember and the rocket keep their own looks with
        /// any weapon; the twin keeps the chosen look and trail.
        /// </summary>
        public void SetGear(Gear gear, Weapon weapon = Weapon.Ball, string weaponId = null, string ammoId = null)
        {
            _gear = gear;
            if (weapon == Weapon.Ball && gear != Gear.Pebbles)
            {
                _shot = Shot.Ball;
                _ammo = null;
                _ballTrail = gear != Gear.Twin && Progress.IsSpecial(gear) ? WeaponLooks.Special(gear, false) : WeaponLooks.BallTrail(FootballLook);
            }
            else
            {
                bool bow = Looks.IsBow(weaponId);
                _shot = bow ? Shot.Arrow : WeaponLooks.Get(weaponId).top ? Shot.Top : Shot.Rock;
                _ammo = WeaponLooks.AmmoFor(weaponId, gear, ammoId);
                _ballTrail = null;
            }
            foreach (var b in _balls) b.SetLook();
            _home.SetLook();
            _wait.SetLook();
        }

        /// <summary>A ball went through a Najdi door: no trail across the board.</summary>
        public void OnTeleport(in SimEvent e)
        {
            if (e.Ball >= 0 && e.Ball < _balls.Count) _balls[e.Ball].OnTeleport();
        }

        public void OnBounce(in SimEvent e)
        {
            if (e.Ball < _balls.Count) _balls[e.Ball].OnContact(e.Time, e.Normal, e.Dir);
        }

        public void OnLaunch(in SimEvent e)
        {
            if (e.Ball < _balls.Count) _balls[e.Ball].OnLaunch(e.Time, e.Dir);
            // the one ball stays at his foot while balls leave it, and goes with the last of them
            if (_shot == Shot.Ball && e.Ball == 0 && _home.Shown)
            {
                _wait.SetLook();
                _wait.Ready(_home.X);
                _home.Hide();
            }
            _toLaunch--;
            if (_shot != Shot.Ball || _toLaunch <= 0) _wait.Hide();
            else _wait.Punch(-0.1f);
        }

        public void OnLand(in SimEvent e)
        {
            if (e.Ball >= 0 && e.Ball < _balls.Count) _balls[e.Ball].OnLand(e.Time);
        }

        /// <summary>A sweet of حفنة القرقيعان crumbled on a block: it is gone.</summary>
        public void OnCrumble(in SimEvent e)
        {
            if (e.Ball >= 0 && e.Ball < _balls.Count) _balls[e.Ball].Crumble();
        }

        /// <summary>كورة التوأم split: the new ball gets a view of its own, already in flight.</summary>
        public void OnSplit(in SimEvent e)
        {
            if (e.Ball < 0) return;
            while (_balls.Count <= e.Ball) _balls.Add(new BallView(this, _balls.Count));
            var b = _balls[e.Ball];
            b.Reset(true);
            b.SetLook();
            b.OnLaunch(e.Time, e.Dir);
        }

        /// <summary>Draw every ball; alpha = fraction of the current 240 Hz step already elapsed.</summary>
        public void Render(BallSim sim, float alpha, float dt)
        {
            double renderTime = sim.Time - sim.R.Dt + alpha * sim.R.Dt;
            if (float.IsNaN(_homeX) && !double.IsNaN(sim.FirstLandX))
                _homeX = Mathf.Clamp((float)sim.FirstLandX, (float)sim.R.MinLaunchX, (float)sim.R.MaxLaunchX);
            for (int i = 0; i < sim.Count && i < _balls.Count; i++)
                if (_balls[i].Render(sim.Ball(i), alpha, renderTime, dt, _homeX)) Joined();
            TickShared(dt);
        }

        /// <summary>A ball rolled into the one ball (or a حصاة onto the heap): it shows (from the first to arrive) and bumps.</summary>
        void Joined()
        {
            if (!_home.Shown)
            {
                _home.SetLook();
                _home.Ready(_homeX);
            }
            _home.Punch(0.16f);
        }

        /// <summary>Between turns: any ball still out rolls in to join the one ball where the next shot starts (twins go).
        /// حصى still out hop into his مخباة; the arrows fly back into the جعبة, one after another.</summary>
        public void Gather(double launchX, int count, bool instant = false)
        {
            float x = (float)launchX;
            bool rollingIn = false;
            int flying = 0, out_ = 0;
            foreach (var b in _balls) if (b.Shown && !b.Hopping) out_++;
            float step = Mathf.Min(0.035f, 0.6f / Mathf.Max(1, out_));     // all of them home within about a second
            for (int i = 0; i < _balls.Count; i++)
            {
                if (i >= count && _shot == Shot.Ball) { _balls[i].Reset(false); continue; }
                if (_shot == Shot.Ball) _balls[i].Gather(x, instant);
                else if (instant) _balls[i].Reset(false);
                else if (_balls[i].Shown) _balls[i].FlyHome(_shot == Shot.Arrow ? 0.05f + step * flying++ : 0.02f * flying++);
                rollingIn |= _balls[i].Shown;
            }
            _wait.Hide();
            _toLaunch = 0;
            _homeX = x;
            if (_shot != Shot.Ball)
            {
                if (_home.Shown && !instant) _home.FlyHome(0f);
                else _home.Hide();
                if (instant) _fx.Clear();
                return;
            }
            if (_home.Shown && !instant) _home.SlideTo(x);
            else if (instant || !rollingIn)
            {
                _home.SetLook();
                _home.Ready(x);
            }
            // otherwise nothing has rolled in yet (the balls were called back in the air): the one ball shows when the first arrives
        }

        public void TickIdle(float dt)
        {
            foreach (var b in _balls) if (b.TickIdle(dt)) Joined();
            TickShared(dt);
        }

        void TickShared(float dt)
        {
            _home.TickPile(dt);
            _wait.TickPile(dt);
            // the heap of حصى on the ground hops into his مخباة as soon as he is close to it
            if ((_shot == Shot.Rock || _shot == Shot.Top) && _home.Shown && !_home.Hopping && Near(_home.X)) _home.FlyHome(0f);
            _fx.Tick(dt);
        }

        bool Near(float x) => !float.IsNaN(KidX) && Mathf.Abs(KidX - x) < PickupReach;

        /// <summary>Where a shot flies to when it goes back in his bag, in the balls' own space (his feet, without a bag).</summary>
        Vector3 BagLocal(bool arrow)
        {
            Vector3 w = arrow ? QuiverWorld : PouchWorld;
            if (w == Vector3.zero) return BoardSpace.ToWorld(float.IsNaN(KidX) ? BoardSpace.CenterX : KidX, 690, -0.1f);
            return _root.InverseTransformPoint(w);
        }

        /// <summary>Before the first kick, the one ball waits at the kid's foot (the حصى and arrows wait in his bags).</summary>
        public void Ready(double launchX)
        {
            _wait.Hide();
            if (_shot != Shot.Ball) { _home.Hide(); return; }
            _home.SetLook();
            _home.Ready((float)launchX);
        }

        void OnPocketed() => Pocketed?.Invoke();

        // ------------------------------------------------------------------ the rainbow streak

        static Material _rainbow;
        /// <summary>A streak with the seven colours across it (a texture of bands across V, soft at its edges).</summary>
        static Material Rainbow()
        {
            if (_rainbow != null) return _rainbow;
            string[] cols = { "#B04CD8", "#5B5BD6", "#3FA9F5", "#3DBE6C", "#FFD447", "#FF8A3D", "#E8384F" };
            const int w = 4, h = 70;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "rainbow", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                Color c = Art.Hex(cols[Mathf.Min(6, j * 7 / h)]);
                float v = Mathf.Abs((j + 0.5f) / h * 2f - 1f);
                c.a = Mathf.Clamp01((1f - v) / 0.12f);
                for (int i = 0; i < w; i++) px[j * w + i] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            _rainbow = new Material(Art.Unlit) { name = "Alhaq Rainbow (runtime)", mainTexture = tex };
            return _rainbow;
        }

        // ------------------------------------------------------------------ one shot

        sealed class BallView
        {
            const float Window = 0.11f;                // follow-through after a contact
            const float SpinDegPerSecond = 720f;
            readonly BallsView _owner;
            readonly GameObject _go;
            readonly Transform _squash, _spin;
            readonly TrailRenderer _trail;
            readonly SpriteRenderer _sprite;
            static readonly Color CoffeeTint = new Color(1f, 0.83f, 0.5f);
            double _contactTime = -10, _launchTime = -10, _landTime = -10;
            float _normalAngle;      // world degrees
            float _spinDeg;
            bool _landed;
            Vector3 _gatherFrom, _gatherTo;
            float _gatherT = 1f;
            bool _merged, _rolling;      // it has joined the one ball (hidden); it is rolling along the ground to it
            float _rollX;                // where it is on the ground while it rolls (board units)
            float _punchT = 1f, _punchK; // the one ball's bump when a ball joins or leaves it
            bool _oriented;              // arrows (and the rocket حصاة) point where they go instead of spinning
            float _stuckAngle = float.NaN;   // an arrow's angle where it stuck in the ground (world degrees)
            float _flightAngle = -60f;       // its angle in flight, the frame before it came down
            float _emit1, _emit2;        // board units flown since the last particle of each kind
            Vector2 _lastBoard;
            bool _hasLast;
            // the hop into the مخباة or the flight back to the جعبة
            bool _hop;
            float _hopT, _hopDelay, _hopDur;
            Vector2 _offset;                 // from the kid's weapon to the launch point, eased away after the shot
            Vector3 _hopFrom;
            float _hopAngle0;
            // the خذروف stays upright and shows its spin with two rings of wind sweeping round its waist (not a turning sprite)
            LineRenderer[] _swirl;
            bool _swirlOn;
            float _topPhase;
            bool IsTop => _owner._shot == Shot.Top;

            public BallView(BallsView owner, int index, string name = null)
            {
                _owner = owner;
                _go = new GameObject(name ?? "Ball " + index);
                _go.transform.SetParent(owner._root, false);
                _squash = new GameObject("Squash").transform;
                _squash.SetParent(_go.transform, false);
                _spin = new GameObject("Spin").transform;
                _spin.SetParent(_squash, false);
                _sprite = Art.SpriteObj("Sprite", _spin, Art.Ball(), Color.white, 56);
                _sprite.transform.localScale = new Vector3(7.5f / 12f * Size, 7.5f / 12f * Size, 1);   // 24-unit sprite drawn at radius 7.5 x Size
                // a short comet trail (the developer's pick: 0.10 s), as wide as most of the ball, fading to nothing
                _trail = _go.AddComponent<TrailRenderer>();
                _trail.time = TrailSeconds;
                _trail.minVertexDistance = 0.01f;
                _trail.widthCurve = new AnimationCurve(new Keyframe(0, 1f), new Keyframe(1, 0f));
                _trail.widthMultiplier = 16f * Size * BoardSpace.Scale * TrailWidth;
                _trail.startColor = new Color(1, 1, 1, 0.6f);
                _trail.endColor = new Color(1, 1, 1, 0f);
                _trail.sharedMaterial = Art.Unlit;
                _trail.sortingOrder = 55;
                _trail.emitting = false;
            }

            public void Reset(bool used)
            {
                _go.SetActive(false);
                _contactTime = _launchTime = _landTime = -10;
                _landed = false;
                _gatherT = 1f;
                _merged = _rolling = false;
                _hop = false;
                _hasLast = false;
                _stuckAngle = float.NaN;
                _offset = Vector2.zero;
                _emit1 = _emit2 = 0f;
                _trail.Clear();
                _trail.emitting = false;
                _used = used;
            }

            // ---- the one ball (BallsView._home and _wait)
            public bool Shown => _go.activeSelf;
            public bool Hopping => _hop;
            public float X => _go.transform.localPosition.x / BoardSpace.Scale + BoardSpace.CenterX;

            public void Hide()
            {
                _go.SetActive(false);
                _gatherT = _punchT = 1f;
                _hop = false;
            }

            /// <summary>A quick bump: bigger by k and back (a ball joined), or smaller with a negative k.</summary>
            public void Punch(float k)
            {
                _punchT = 0f;
                _punchK = k;
            }

            /// <summary>Roll along the ground to x (the next kick starts somewhere else than where the balls gathered).</summary>
            public void SlideTo(float x)
            {
                if (Mathf.Abs(x - X) < 0.5f) return;
                _gatherFrom = _go.transform.localPosition;
                _gatherTo = BoardSpace.ToWorld(x, 706, -0.1f);
                _gatherT = 0f;
            }

            public void TickPile(float dt)
            {
                if (!_go.activeSelf) return;
                if (_hop) { TickHop(dt); return; }
                if (_gatherT < 1f)
                {
                    _gatherT = Mathf.Min(1f, _gatherT + dt / 0.3f);
                    float k = Ease.OutCubic(_gatherT);
                    _go.transform.localPosition = Vector3.Lerp(_gatherFrom, _gatherTo, k);
                    float roll = (_gatherTo.x - _gatherFrom.x) / (7.5f * Size * BoardSpace.Scale) * Mathf.Rad2Deg;
                    _spin.localRotation = Quaternion.Euler(0, 0, _spinDeg - roll * k);
                    if (_gatherT >= 1f) _spinDeg -= roll;
                    if (IsTop) TopPose(dt, 0f, 1f, 1f, 0.8f);
                }
                if (_punchT < 1f)
                {
                    _punchT = Mathf.Min(1f, _punchT + dt / 0.2f);
                    float s = 1f + _punchK * Mathf.Sin(_punchT * Mathf.PI);
                    _squash.localRotation = Quaternion.identity;
                    _squash.localScale = new Vector3(s, s, 1);
                }
            }

            bool _used;

            public void SetLook()
            {
                var shot = _owner._shot;
                var ammo = _owner._ammo;
                if (shot == Shot.Ball || ammo == null)
                {
                    var gear = _owner._gear;
                    bool pebble = gear == Gear.Pebbles;
                    // concept art for each ball, about 16 units across before Size (the physics radius is 9.45)
                    string path; float across;
                    switch (gear)
                    {
                        case Gear.Pebbles: path = "gear/pebble_1"; across = 14f; break;
                        case Gear.Twin: path = FootballSkin; across = 16f; break;        // the twin keeps the chosen skin
                        case Gear.Ember: path = "gear/ember_ball"; across = 26f; break;
                        case Gear.Rocket: path = "gear/rocket_ball"; across = 24f; break;
                        case Gear.Candy: path = "gear/candy_ball"; across = 15f; break;
                        case Gear.Henna: path = "gear/henna_ball"; across = 18f; break;
                        case Gear.Incense: path = "gear/incense_ball"; across = 20f; break;
                        case Gear.Top: path = "gear/top_ball"; across = 20f; break;
                        default: path = FootballSkin; across = 16f; break;
                    }
                    across *= Size;
                    var bt = _owner._ballTrail;
                    _trail.widthMultiplier = across * BoardSpace.Scale * (bt != null ? bt.trailWidth : TrailWidth);
                    _trail.sharedMaterial = Art.Unlit;
                    _trail.startColor = bt != null ? bt.trailA : new Color(1, 1, 1, 0.6f);
                    _trail.endColor = bt != null ? bt.trailB : new Color(1, 1, 1, 0f);
                    _trail.time = bt != null ? TrailSeconds * 1.3f : TrailSeconds;
                    var s = UI.Sprites.Get(path);
                    if (s != null)
                    {
                        _sprite.sprite = s;
                        float k = across / UI.Sprites.Size(s).x;
                        _sprite.transform.localScale = new Vector3(k, k, 1);
                    }
                    else
                    {
                        _sprite.sprite = pebble ? Art.Pebble() : Art.Ball();
                        float k = (pebble ? 6.5f / 11f : 7.5f / 12f) * Size;
                        _sprite.transform.localScale = new Vector3(k, k, 1);
                    }
                    _oriented = false;
                    Swirl(false);
                    return;
                }
                // حصى and arrows are drawn at their size in board units (the stone 19 across at Size, the arrow 31.5 long)
                bool arrow = shot == Shot.Arrow;
                var sprite = UI.Sprites.Get(arrow ? ammo.arrow : shot == Shot.Top ? ammo.top : ammo.rock) ?? (arrow ? null : Art.Pebble());
                _sprite.sprite = sprite;
                float scale = arrow ? 1f : Size;
                _sprite.transform.localScale = new Vector3(scale, scale, 1);
                _oriented = (arrow || ammo.id == "rocket") && shot != Shot.Top;
                Swirl(shot == Shot.Top);
                float width = arrow ? 7f : shot == Shot.Top ? 8f * Size : 14f * Size;   // the top's wind rings carry its motion; a slimmer streak
                _trail.widthMultiplier = width * BoardSpace.Scale * ammo.trailWidth;
                _trail.sharedMaterial = ammo.rainbow ? Rainbow() : Art.Unlit;
                _trail.startColor = ammo.trailA;
                _trail.endColor = ammo.trailB;
                _trail.time = ammo.rainbow ? 0.22f : TrailSeconds * 1.3f;
            }

            public void OnTeleport()
            {
                _trail.Clear();
                _hasLast = false;
                _contactTime = -10;
            }

            public void OnLaunch(double t, Vec2 dir)
            {
                _launchTime = t;
                _offset = _owner._shot == Shot.Ball ? Vector2.zero : _owner.LaunchOffset;
                _normalAngle = Mathf.Atan2(BoardSpace.DirToWorld(dir).y, BoardSpace.DirToWorld(dir).x) * Mathf.Rad2Deg;
            }

            public void OnContact(double t, Vec2 normal, Vec2 newDir)
            {
                _contactTime = t;
                Vector2 n = BoardSpace.DirToWorld(normal);
                _normalAngle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
            }

            public void Crumble()
            {
                _merged = true;
                _trail.emitting = false;
                _go.SetActive(false);
            }

            public void OnLand(double t)
            {
                _landTime = t;
                _landed = true;
                _normalAngle = 90f;
            }

            /// <summary>Draws the ball; true on the frame it rolls into the one ball (it hides from then on).</summary>
            public bool Render(BallState s, float alpha, double now, float dt, float homeX)
            {
                if (_hop) { TickHop(dt); return false; }
                if (!_used || !s.Launched || _merged)
                {
                    if (_go.activeSelf) _go.SetActive(false);
                    return false;
                }
                var shot = _owner._shot;
                bool fresh = !_go.activeSelf;      // just kicked: it is placed first and shown after (see below)
                _sprite.color = s.Coffee ? CoffeeTint : Color.white;
                Vec2 p = s.Landed && _landed ? s.Pos : new Vec2(s.PrevPos.X + (s.Pos.X - s.PrevPos.X) * alpha, s.PrevPos.Y + (s.Pos.Y - s.PrevPos.Y) * alpha);
                double sinceLaunch = now - _launchTime;
                if (!s.Landed && _offset != Vector2.zero && sinceLaunch >= 0 && sinceLaunch < OffsetEase)
                {
                    // it leaves his weapon and slides onto its path
                    float u = 1f - Ease.OutQuad((float)(sinceLaunch / OffsetEase));
                    p = new Vec2(p.X + _offset.x * u, p.Y + _offset.y * u);
                }
                double sinceLand = now - _landTime;
                // landed: after its squash it rolls along the ground to where the first ball came down and joins the one ball;
                // an arrow stays stuck where it came down
                if (s.Landed && _landed && sinceLand > 0.13 && !float.IsNaN(homeX) && shot != Shot.Arrow)
                {
                    if (!_rolling) { _rolling = true; _rollX = (float)p.X; }
                    float d = homeX - _rollX, step = RollSpeed * dt;
                    if (Mathf.Abs(d) <= step)
                    {
                        if ((shot == Shot.Rock || shot == Shot.Top) && _owner.Near(homeX))
                        {
                            // he is right there: the حصاة hops straight into his مخباة
                            _go.transform.localPosition = BoardSpace.ToWorld(homeX, p.Y, -0.1f);
                            FlyHome(0f);
                            return false;
                        }
                        _merged = true;
                        _go.SetActive(false);
                        return true;
                    }
                    _rollX += Mathf.Sign(d) * step;
                    _spinDeg -= Mathf.Sign(d) * step / (7.5f * Size) * Mathf.Rad2Deg;      // it rolls without slipping
                    p = new Vec2(_rollX, p.Y);
                }
                Vector2 v = BoardSpace.DirToWorld(s.Dir);
                float velAngle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                if (!s.Landed) _flightAngle = velAngle;
                if (shot == Shot.Arrow && s.Landed && _landed)
                {
                    // stuck in the ground: tilted the way it flew in, its head buried, a little shiver as it hits
                    if (float.IsNaN(_stuckAngle)) _stuckAngle = StuckAngle(_flightAngle);
                    float shiver = sinceLand < 0.35 ? Mathf.Sin((float)sinceLand * 70f) * 7f * (1f - (float)sinceLand / 0.35f) : 0f;
                    float a = (_stuckAngle + shiver) * Mathf.Deg2Rad;
                    p = new Vec2(p.X - Mathf.Cos(a) * 9f, 714f + Mathf.Sin(a) * 9f);
                    _go.transform.localPosition = BoardSpace.ToWorld(p, -0.1f);
                    if (fresh) { _go.SetActive(true); _trail.Clear(); }
                    _squash.localRotation = Quaternion.Euler(0, 0, _stuckAngle + shiver);
                    _squash.localScale = Vector3.one;
                    _spin.localRotation = Quaternion.identity;
                    _trail.emitting = false;
                    return false;
                }
                _go.transform.localPosition = BoardSpace.ToWorld(p, -0.1f);
                if (fresh)
                {
                    // shown once it is in place, and the trail cleared after the move: cleared before it, the trail drew
                    // a streak from wherever this ball was last (the middle of the board, for a ball not used yet)
                    _go.SetActive(true);
                    _trail.Clear();
                    _hasLast = false;
                }
                _trail.emitting = !s.Landed;
                if (!s.Landed) Shed(new Vector2((float)p.X, (float)p.Y), new Vector2((float)s.Dir.X, (float)s.Dir.Y));
                float axis, along, across;
                double since = now - _contactTime;
                double sinceKick = now - _launchTime;
                if (_oriented && !s.Landed)
                {
                    // an arrow points where it goes; a bounce just turns it
                    _squash.localRotation = Quaternion.Euler(0, 0, velAngle);
                    float k = since >= 0 && since < Window ? 1f - 0.12f * Mathf.Sin((float)(since / Window) * Mathf.PI) : 1f;
                    _squash.localScale = new Vector3(k, 1f, 1);
                    _spin.localRotation = Quaternion.identity;
                    return false;
                }
                if (s.Landed)
                {
                    float u = Mathf.Clamp01((float)(sinceLand / 0.13));
                    axis = 90f;
                    along = u < 0.45f ? Mathf.Lerp(0.6f, 1.14f, Ease.OutQuad(u / 0.45f)) : Mathf.Lerp(1.14f, 1f, Ease.InOutQuad((u - 0.45f) / 0.55f));
                    across = u < 0.45f ? Mathf.Lerp(1.42f, 0.9f, Ease.OutQuad(u / 0.45f)) : Mathf.Lerp(0.9f, 1f, Ease.InOutQuad((u - 0.45f) / 0.55f));
                }
                else if (since >= 0 && since < Window)
                {
                    float u = (float)(since / Window);
                    if (u < 0.4f)
                    {
                        float k = Ease.OutQuad(u / 0.4f);
                        axis = _normalAngle;
                        along = Mathf.Lerp(0.66f, 1.18f, k);
                        across = Mathf.Lerp(1.3f, 0.86f, k);
                    }
                    else
                    {
                        float k = Ease.InOutQuad((u - 0.4f) / 0.6f);
                        axis = Mathf.LerpAngle(_normalAngle, NearestHalfTurn(_normalAngle, velAngle), k);
                        along = Mathf.Lerp(1.18f, 1.08f, k);
                        across = Mathf.Lerp(0.86f, 0.93f, k);
                    }
                }
                else if (sinceKick >= 0 && sinceKick < 0.13)
                {
                    // pressed against the foot (or the نبّاطة's pouch), then shot out stretched
                    float u = (float)(sinceKick / 0.13);
                    axis = velAngle;
                    if (u < 0.35f) { float k = Ease.OutQuad(u / 0.35f); along = Mathf.Lerp(0.78f, 1.34f, k); across = Mathf.Lerp(1.22f, 0.78f, k); }
                    else { float k = Ease.InOutQuad((u - 0.35f) / 0.65f); along = Mathf.Lerp(1.34f, 1.08f, k); across = Mathf.Lerp(0.78f, 0.93f, k); }
                }
                else
                {
                    axis = velAngle;
                    along = 1.08f;
                    across = 0.93f;
                }
                if (shot == Shot.Top)
                {
                    // upright, leaning a little into where it goes, a wobble after each hit, a squash as it lands
                    float lean = s.Landed ? Mathf.Sin(_topPhase * 0.45f) * 4f : -9f * Mathf.Clamp(v.x, -1f, 1f);
                    if (since >= 0 && since < 0.4)
                    {
                        float w = 1f - (float)(since / 0.4);
                        lean += 15f * Mathf.Sin((float)since * 40f) * w * w * (Mathf.Cos(_normalAngle * Mathf.Deg2Rad) >= 0f ? 1f : -1f);
                    }
                    float sx = 1f, sy = 1f;
                    if (s.Landed && sinceLand < 0.16)
                    {
                        float u = (float)(sinceLand / 0.16);
                        float q = Mathf.Sin(u * Mathf.PI) * (1f - u * 0.4f);
                        sx = 1f + 0.16f * q; sy = 1f - 0.18f * q;
                    }
                    else if (sinceKick >= 0 && sinceKick < 0.13)
                    {
                        float q = Mathf.Sin((float)(sinceKick / 0.13) * Mathf.PI);
                        sx = 1f - 0.1f * q; sy = 1f + 0.12f * q;
                    }
                    TopPose(dt, lean, sx, sy, 1f);
                    return false;
                }
                _squash.localRotation = Quaternion.Euler(0, 0, axis);
                _squash.localScale = new Vector3(along, across, 1);
                if (!s.Landed) _spinDeg -= SpinDegPerSecond * dt * Mathf.Sign(v.x == 0 ? 1 : v.x);
                _spin.localRotation = Quaternion.Euler(0, 0, _spinDeg - axis);
                return false;
            }

            /// <summary>The style's particles, one every so many board units of flight (from just behind the shot).</summary>
            void Shed(Vector2 at, Vector2 dir)
            {
                var ammo = _owner._shot == Shot.Ball ? _owner._ballTrail : _owner._ammo;
                if (ammo == null) return;
                if (!_hasLast) { _lastBoard = at; _hasLast = true; return; }
                float d = (at - _lastBoard).magnitude;
                _lastBoard = at;
                if (d > 60f) return;                              // a door or a reset, not flight
                Vector2 back = at - dir * (_owner._shot == Shot.Arrow ? 14f : _owner._shot == Shot.Ball ? 10f : 8f);
                Emit(ref _emit1, ammo.p1, d, back, dir);
                Emit(ref _emit2, ammo.p2, d, back, dir);
            }

            void Emit(ref float acc, in WeaponLooks.Particles p, float d, Vector2 at, Vector2 dir)
            {
                if (p.kind == WeaponLooks.Emit.None || p.every <= 0f) return;
                acc += d;
                int guard = 0;
                while (acc >= p.every && guard++ < 4)
                {
                    acc -= p.every;
                    _owner._fx.Emit(p, at - dir * acc, dir);          // where it crossed the mark, a little behind
                }
            }

            /// <summary>
            /// To the bag: a حصاة hops in an arc into the مخباة at his hip; an arrow pulls out of the ground and flies back
            /// into the جعبة on his back (after a little delay, so they come one after another). The kid may be walking:
            /// the flight follows the bag.
            /// </summary>
            public void FlyHome(float delay)
            {
                if (!_go.activeSelf || _hop) return;
                _hop = true;
                _hopT = 0f;
                _hopDelay = delay;
                _hopFrom = _go.transform.localPosition;
                _hopAngle0 = _squash.localEulerAngles.z;
                _hopDur = _owner._shot == Shot.Arrow ? 0.4f : 0.3f;
                _trail.emitting = false;
                _rolling = false;
            }

            void TickHop(float dt)
            {
                if (_hopDelay > 0f) { _hopDelay -= dt; return; }
                _hopT = Mathf.Min(1f, _hopT + dt / _hopDur);
                bool arrow = _owner._shot == Shot.Arrow;
                Vector3 to = _owner.BagLocal(arrow);
                to.z = _hopFrom.z;
                float k = arrow ? Ease.InOutQuad(_hopT) : Ease.OutQuad(_hopT);
                Vector3 pos = Vector3.Lerp(_hopFrom, to, k);
                float lift = (arrow ? 70f : 34f) * BoardSpace.Scale * 4f * k * (1f - k);
                pos.y += lift;
                Vector3 prev = _go.transform.localPosition;
                _go.transform.localPosition = pos;
                if (arrow)
                {
                    // it turns to fly tail first into the جعبة, its head up at the end
                    Vector3 vel = pos - prev;
                    float a = vel.sqrMagnitude > 1e-10f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : _hopAngle0;
                    float end = 90f;
                    _squash.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(a, end, Mathf.Clamp01((_hopT - 0.55f) / 0.45f)));
                    _squash.localScale = Vector3.one * Mathf.Lerp(1f, 0.75f, _hopT);
                }
                else if (IsTop)
                {
                    float sc = Mathf.Lerp(1f, 0.55f, k);
                    TopPose(dt, 0f, sc, sc, 1f - _hopT * 0.6f);
                }
                else
                {
                    _spinDeg -= 900f * dt;
                    _spin.localRotation = Quaternion.Euler(0, 0, _spinDeg);
                    _squash.localRotation = Quaternion.identity;
                    _squash.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
                }
                if (_hopT >= 1f)
                {
                    _hop = false;
                    _merged = true;
                    _go.SetActive(false);
                    _owner.OnPocketed();
                }
            }

            float _gatherTime = 0.45f;

            /// <summary>The turn is over and this ball is still out (it had not finished rolling in, or the balls were
            /// called back in the air): it goes to the one ball at x and joins it.</summary>
            public void Gather(float targetX, bool instant)
            {
                if (!_go.activeSelf) return;
                if (instant)
                {
                    _merged = true;
                    _go.SetActive(false);
                    return;
                }
                _trail.emitting = false;
                _gatherFrom = _go.transform.localPosition;
                _gatherTo = BoardSpace.ToWorld(targetX, 706, -0.1f);
                _gatherTime = Mathf.Clamp(Vector3.Distance(_gatherFrom, _gatherTo) / (RollSpeed * BoardSpace.Scale), 0.1f, 0.45f);
                _gatherT = 0f;
            }

            /// <summary>The one ball, waiting on the ground at x.</summary>
            public void Ready(float x)
            {
                _used = true;
                _go.SetActive(true);
                _trail.Clear();
                _trail.emitting = false;
                _hop = false;
                _go.transform.localPosition = BoardSpace.ToWorld(x, 706, -0.1f);
                _squash.localRotation = Quaternion.identity;
                _squash.localScale = Vector3.one;
                _gatherT = _punchT = 1f;
            }

            /// <summary>Between turns: a ball still out goes to the one ball; true on the frame it joins (it hides).</summary>
            public bool TickIdle(float dt)
            {
                if (_hop) { TickHop(dt); return false; }
                if (_gatherT >= 1f || !_go.activeSelf) return false;
                _gatherT = Mathf.Min(1f, _gatherT + dt / _gatherTime);
                float k = Ease.InOutQuad(_gatherT);
                float roll = (_gatherTo.x - _gatherFrom.x) / (7.5f * Size * BoardSpace.Scale) * Mathf.Rad2Deg;
                _spin.localRotation = Quaternion.Euler(0, 0, _spinDeg - roll * k - 90f);
                _go.transform.localPosition = Vector3.Lerp(_gatherFrom, _gatherTo, k);
                _squash.localRotation = Quaternion.Euler(0, 0, 90f);
                _squash.localScale = Vector3.one;
                if (IsTop) TopPose(dt, 0f, 1f, 1f, 0.8f);
                if (_gatherT < 1f) return false;
                _merged = true;
                _go.SetActive(false);
                return true;
            }

            // ---- the خذروف: upright, with wind round its waist

            // each ring: height above the sprite's middle, half width, half depth (sprite pixels), and where its gust starts
            static readonly Vector4[] Rings = { new Vector4(13f, 47f, 11f, 0f), new Vector4(-9f, 38f, 8f, 2.6f) };
            const int SwirlPoints = 14;
            const float SwirlSpan = 2.2f;        // radians of ring behind each gust's head
            const float TopSpin = 19f;           // radians a second: about three turns a second

            /// <summary>Turns the wind rings on (a خذروف shot) or off.</summary>
            void Swirl(bool on)
            {
                _swirlOn = on;
                if (!on)
                {
                    if (_swirl != null) foreach (var l in _swirl) l.enabled = false;
                    return;
                }
                if (_swirl == null)
                {
                    _swirl = new LineRenderer[Rings.Length * 2];
                    for (int i = 0; i < _swirl.Length; i++)
                    {
                        var go = new GameObject("Wind " + i);
                        go.transform.SetParent(_spin, false);
                        var l = go.AddComponent<LineRenderer>();
                        l.useWorldSpace = false;
                        l.sharedMaterial = Art.Unlit;
                        l.sortingOrder = 57;                       // over the top's body (56)
                        l.numCapVertices = 3;
                        l.positionCount = SwirlPoints;
                        l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0.85f));
                        var g = new Gradient();
                        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0.95f, 1f) });
                        l.colorGradient = g;
                        _swirl[i] = l;
                    }
                }
                foreach (var l in _swirl) l.enabled = true;
            }

            /// <summary>The top's pose this frame: upright (a lean in degrees), squashed by sx/sy, the wind going round.</summary>
            void TopPose(float dt, float lean, float sx, float sy, float speed)
            {
                _topPhase += dt * TopSpin * Mathf.Max(0.2f, speed);
                _squash.localRotation = Quaternion.Euler(0, 0, lean);
                _squash.localScale = new Vector3(sx, sy, 1f);
                _spin.localRotation = Quaternion.identity;
                if (_swirl == null || !_swirlOn || _sprite.sprite == null) return;
                float px = _sprite.transform.localScale.x / _sprite.sprite.pixelsPerUnit;     // one sprite pixel, in _spin space
                float width = 7.5f * px * _spin.lossyScale.x;
                for (int r = 0; r < Rings.Length; r++)
                {
                    var ring = Rings[r];
                    // two gusts on each ring, half a turn apart; only the front of the ring (its lower half) is drawn,
                    // and it runs past the body's edges, so the wind wraps round the top as it whirls in place
                    for (int g = 0; g < 2; g++)
                    {
                        var l = _swirl[r * 2 + g];
                        float head = _topPhase + ring.w + g * Mathf.PI;
                        l.widthMultiplier = width * (r == 0 ? 1f : 0.85f);
                        int n = 0;
                        for (int j = 0; j < SwirlPoints; j++)
                        {
                            float th = head - SwirlSpan * (1f - j / (float)(SwirlPoints - 1));
                            float a = Mathf.Repeat(th, Mathf.PI * 2f);
                            if (a < Mathf.PI) a = Mathf.PI;                // the back half: held at the edge (hidden by the body)
                            l.SetPosition(j, new Vector3(Mathf.Cos(a) * ring.y * px, (ring.x + Mathf.Sin(a) * ring.z) * px, 0f));
                            if (Mathf.Repeat(th, Mathf.PI * 2f) >= Mathf.PI) n++;
                        }
                        l.enabled = n >= 2;
                    }
                }
            }

            /// <summary>An arrow comes down head first: never flat, never pointing up.</summary>
            static float StuckAngle(float a)
            {
                a = Mathf.DeltaAngle(0f, a);
                if (a > 0f) a = -a;
                return Mathf.Clamp(a, -160f, -20f);
            }

            static float NearestHalfTurn(float from, float to)
            {
                // an ellipse looks the same after 180 degrees: take the closest equivalent axis
                float d = Mathf.DeltaAngle(from, to);
                if (d > 90f) d -= 180f;
                if (d < -90f) d += 180f;
                return from + d;
            }
        }
    }
}
