using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.UI;
using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// One-off effects in world space: dates dropping from broken blocks into the kid's thobe, confetti on a win,
    /// the flying slipper, the watermelon splat, ember sparks and the rocket's streak. Small and short, with no
    /// full-screen flashes (Port Plan "Piffle's complaints, fixed").
    /// </summary>
    public sealed class Fx
    {
        readonly Transform _root;
        readonly List<Particle> _parts = new List<Particle>();
        readonly List<Func<float, bool>> _jobs = new List<Func<float, bool>>();
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        int _datesThisFrame;

        sealed class Particle
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;          // board units
            public float life, age, spin, rot, gravity, size, endSize;
            public int date;                  // 0 not a date; 1 falling, 2 lying on the sand, 3 flying into the thobe
            public bool gold;
            public Color color;
        }

        // ---- catching dates (Port Plan "Catching dates"): the session tells us where the thobe is every frame
        public event Action<bool> DateCaught;      // a date went into the thobe (true for a golden one)
        public float PouchX = float.NaN;           // the thobe's x while the kid can catch; NaN while he is kicking
        public float HomeX = 195f;                 // where flying dates go when they are swept in
        public float PouchY = 688f;               // just above the teen's pouch rim (KidView.PouchY)
        public bool LoseLanded;                    // «جولة اللقط»: a date that hits the sand is lost, not picked up later
        const float GroundY = 714f, CatchHalfW = 22f, DateGravity = 560f;

        static readonly Color[] ConfettiColors =
        {
            new Color(0.94f, 0.24f, 0.33f), new Color(1f, 0.79f, 0.24f), new Color(0.18f, 0.76f, 0.63f),
            new Color(0.29f, 0.55f, 0.96f), new Color(0.55f, 0.43f, 0.89f), Color.white,
        };

        public Fx(Transform parent)
        {
            _root = new GameObject("Fx").transform;
            _root.SetParent(parent, false);
        }

        SpriteRenderer Take(Sprite s, int order)
        {
            var sr = _pool.Count > 0 ? _pool.Pop() : Art.SpriteObj("fx", _root, null, Color.white, order);
            sr.gameObject.SetActive(true);
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.color = Color.white;
            sr.transform.localRotation = Quaternion.identity;
            return sr;
        }

        void Give(SpriteRenderer sr)
        {
            sr.gameObject.SetActive(false);
            _pool.Push(sr);
        }

        public void Clear()
        {
            foreach (var p in _parts) Give(p.sr);
            _parts.Clear();
            _jobs.Clear();
            // sparks on their way when a level is left: back to the pool with the rest
            foreach (var sr in _sparkArt) if (sr.gameObject.activeSelf) Give(sr);
            _sparkArt.Clear();
            _sparks = 0;
            foreach (var f in _floats) if (f != null) UnityEngine.Object.Destroy(f);
            _floats.Clear();
        }

        readonly List<GameObject> _floats = new List<GameObject>();

        /// <summary>Broken blocks drop a few dates; they fall for real and the kid runs to catch them in his thobe.</summary>
        public void Dates(Vec2 from, int count, bool gold)
        {
            if (_datesThisFrame > 10) return;
            // اليوم الوطني and يوم التأسيس: the dates come down Saudi green
            var date = Sprites.Get(Meta.Seasons.Green(Meta.Seasons.Now) ? "play/date_green" : "play/coin");
            for (int i = 0; i < count; i++)
            {
                _datesThisFrame++;
                var sr = Take(date, 70);
                if (gold) sr.color = new Color(1f, 0.85f, 0.35f);
                _parts.Add(new Particle
                {
                    sr = sr, pos = new Vector2((float)from.X, (float)from.Y), vel = new Vector2(UnityEngine.Random.Range(-70f, 70f), UnityEngine.Random.Range(-240f, -120f)),
                    life = 99f, gravity = DateGravity, spin = UnityEngine.Random.Range(-300f, 300f), size = 0.68f, endSize = 0.68f, date = 1, gold = gold, color = sr.color,
                });
            }
            if (gold) Sparkle(from, 8);
        }

        /// <summary>The falling date nearest the ground (the one he is waiting for), for his eyes to follow.</summary>
        public bool LowestFalling(out Vector2 at)
        {
            at = default;
            bool found = false;
            foreach (var p in _parts)
            {
                if (p.date != 1 || (found && p.pos.y <= at.y)) continue;
                at = p.pos;
                found = true;
            }
            return found;
        }

        public bool AnyDates
        {
            get { foreach (var p in _parts) if (p.date > 0) return true; return false; }
        }

        /// <summary>
        /// Where the kid should run next: the soonest falling date he can still get under at this speed,
        /// else the nearest date on the sand (or about to land). False when there is nothing to catch.
        /// </summary>
        public bool NextDate(float pouchX, float speed, out float targetX)
        {
            targetX = pouchX;
            float bestT = float.MaxValue;
            bool found = false;
            foreach (var p in _parts)
            {
                if (p.date != 1) continue;
                float a = 0.5f * p.gravity, b = p.vel.y, c = p.pos.y - PouchY;
                float disc = b * b - 4f * a * c;
                if (disc < 0f) continue;
                float t = (-b + Mathf.Sqrt(disc)) / (2f * a);
                if (t < 0f) continue;
                float x = Mathf.Clamp(p.pos.x + p.vel.x * t, 30f, 362f);
                if (Mathf.Abs(x - pouchX) - CatchHalfW * 0.6f <= speed * t && t < bestT) { bestT = t; targetX = x; found = true; }
            }
            if (found) return true;
            float bestD = float.MaxValue;
            foreach (var p in _parts)
            {
                if (p.date != 1 && p.date != 2) continue;
                float x = p.date == 2 ? p.pos.x : Mathf.Clamp(p.pos.x + p.vel.x * 0.4f, 30f, 362f);
                float d = Mathf.Abs(x - pouchX) + (p.date == 1 ? 40f : 0f);
                if (d < bestD) { bestD = d; targetX = x; found = true; }
            }
            return found;
        }

        /// <summary>Everything still falling or lying about flies into the thobe now (the player is aiming again).</summary>
        public void CollectAll()
        {
            foreach (var p in _parts) if (p.date == 1 || p.date == 2) { p.date = 3; p.age = 0f; }
        }

        /// <summary>A date's frame: fall and bounce, lie on the sand, or fly into the thobe. False once it is caught.</summary>
        bool TickDate(Particle p, float dt)
        {
            p.age += dt;
            bool canCatch = !float.IsNaN(PouchX);
            switch (p.date)
            {
                case 1:
                    p.vel.y += p.gravity * dt;
                    p.pos += p.vel * dt;
                    if (p.pos.x < 30f) { p.pos.x = 30f; p.vel.x = Mathf.Abs(p.vel.x) * 0.5f; }
                    if (p.pos.x > 362f) { p.pos.x = 362f; p.vel.x = -Mathf.Abs(p.vel.x) * 0.5f; }
                    if (canCatch && p.vel.y > 0f && p.pos.y >= PouchY - 12f && p.pos.y <= PouchY + 14f && Mathf.Abs(p.pos.x - PouchX) <= CatchHalfW) return Caught(p);
                    if (p.pos.y >= GroundY && LoseLanded)
                    {
                        // missed: it sinks into the sand and fades
                        p.pos.y = GroundY;
                        p.date = 0; p.vel = Vector2.zero; p.gravity = 0f; p.spin = 0f;
                        p.age = 0f; p.life = 0.6f; p.endSize = p.size * 0.7f;
                        break;
                    }
                    if (p.pos.y >= GroundY)
                    {
                        p.pos.y = GroundY;
                        if (p.vel.y > 150f) { p.vel.y *= -0.3f; p.vel.x *= 0.5f; p.spin *= 0.5f; }
                        else { p.date = 2; p.vel = Vector2.zero; p.age = 0f; }
                    }
                    p.rot += p.spin * dt;
                    break;
                case 2:
                    // lying on its side until the kid runs over it
                    p.rot = Mathf.MoveTowardsAngle(p.rot, Mathf.DeltaAngle(0f, p.rot) >= 0f ? 90f : -90f, 400f * dt);
                    if (canCatch && Mathf.Abs(p.pos.x - PouchX) <= 20f) { p.date = 3; p.age = 0f; }
                    else if (p.age > 12f) { p.date = 3; p.age = 0f; }
                    break;
                default:
                    var target = new Vector2(canCatch ? PouchX : HomeX, PouchY - 2f);
                    p.pos = Vector2.MoveTowards(p.pos, target, dt * (380f + 900f * Mathf.Min(1f, p.age * 2f)));
                    p.rot += p.spin * dt;
                    if ((p.pos - target).sqrMagnitude < 25f) return Caught(p);
                    break;
            }
            p.sr.transform.localPosition = BoardSpace.ToWorld(p.pos.x, p.pos.y, -0.6f);
            p.sr.transform.localRotation = Quaternion.Euler(0, 0, p.rot);
            p.sr.transform.localScale = new Vector3(p.size, p.size, 1);
            p.sr.color = p.color;
            return true;
        }

        bool Caught(Particle p)
        {
            DateCaught?.Invoke(p.gold);
            Sparkle(new Vec2(p.pos.x, p.pos.y), p.gold ? 6 : 2);
            return false;
        }

        /// <summary>A spark from a broken bunch up to the goal box, along a curve, with a glint behind it; landed when it gets there.</summary>
        public void Spark(Vec2 from, Vector2 to, bool gold, Action landed)
        {
            if (_sparks >= 14) { landed?.Invoke(); return; }          // a big chain: the box still counts them all
            _sparks++;
            var sr = Take(Sprites.Get("town/star"), 95);
            var glow = Take(Art.SoftDisc(), 94);
            Color c = gold ? new Color(1f, 0.86f, 0.32f) : new Color(1f, 0.96f, 0.72f);
            var a = new Vector2((float)from.X, (float)from.Y);
            Vector2 mid = (a + to) / 2f + new Vector2(UnityEngine.Random.Range(-60f, 60f), 30f);
            float t = 0f, life = 0.38f + Vector2.Distance(a, to) / 1500f, trail = 0f;
            float k0 = (gold ? 26f : 19f) / Mathf.Max(0.01f, Sprites.Size(sr.sprite).x);
            _jobs.Add(dt =>
            {
                t += dt;
                float k = Mathf.Clamp01(t / life), e = k * k * (3f - 2f * k);
                Vector2 p = Vector2.Lerp(Vector2.Lerp(a, mid, e), Vector2.Lerp(mid, to, e), e);
                float s = k0 * (0.7f + 0.5f * Mathf.Sin(k * Mathf.PI));
                sr.transform.localPosition = BoardSpace.ToWorld(p.x, p.y, -0.75f);
                sr.transform.localRotation = Quaternion.Euler(0, 0, t * 420f);
                sr.transform.localScale = new Vector3(s, s, 1);
                sr.color = c;
                glow.transform.localPosition = BoardSpace.ToWorld(p.x, p.y, -0.74f);
                glow.transform.localScale = new Vector3(0.9f, 0.9f, 1);
                glow.color = new Color(c.r, c.g, c.b, 0.55f);
                trail += dt;
                if (trail > 0.05f)
                {
                    trail = 0f;
                    _parts.Add(new Particle { sr = Take(Art.SoftDisc(), 93), pos = p, vel = Vector2.zero, life = 0.25f, size = 0.28f, endSize = 0.05f, color = new Color(c.r, c.g, c.b, 0.8f) });
                }
                if (k < 1f) return true;
                _sparkArt.Remove(sr); _sparkArt.Remove(glow);
                Give(sr); Give(glow);
                _sparks--;
                landed?.Invoke();
                return false;
            });
            _sparkArt.Add(sr); _sparkArt.Add(glow);
        }
        int _sparks;
        readonly HashSet<SpriteRenderer> _sparkArt = new HashSet<SpriteRenderer>();

        /// <summary>A short rising number (the dates caught this turn).</summary>
        public void Float(Vector2 at, string text, Color color)
        {
            var label = Art.Label("Float", _root, text, 16f * BoardSpace.Scale, color, 96);
            _floats.Add(label.gameObject);
            float t = 0f;
            _jobs.Add(dt =>
            {
                t += dt;
                float k = Mathf.Clamp01(t / 1.1f);
                label.transform.localPosition = BoardSpace.ToWorld(at.x, at.y - 34f * Ease.OutCubic(k), -0.7f);
                float s = k < 0.15f ? Mathf.LerpUnclamped(0.4f, 1f, Ease.OutBack(k / 0.15f)) : 1f;
                label.transform.localScale = new Vector3(s, s, 1);
                var c = color; c.a = k > 0.7f ? (1f - k) / 0.3f : 1f; label.color = c;
                if (k >= 1f) { _floats.Remove(label.gameObject); UnityEngine.Object.Destroy(label.gameObject); return false; }
                return true;
            });
        }

        public void Sparkle(Vec2 at, int n)
        {
            var disc = Art.Disc();
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, s = UnityEngine.Random.Range(60f, 150f);
                var sr = Take(disc, 71);
                sr.color = new Color(1f, 0.93f, 0.55f);
                _parts.Add(new Particle { sr = sr, pos = new Vector2((float)at.X, (float)at.Y), vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life = 0.45f, size = 0.16f, endSize = 0f, color = sr.color });
            }
        }

        /// <summary>Stars pop out around the kid when a combo tier is crossed (more stars for bigger combos).</summary>
        public void KidStars(float kidX, int tier)
        {
            var star = Sprites.Get("play/star_on");
            int n = 3 + 4 * tier;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(200f, 340f, i / (float)Mathf.Max(1, n - 1)) * Mathf.Deg2Rad;
                float s = UnityEngine.Random.Range(90f, 150f + 40f * tier);
                var sr = Take(star, 92);
                _parts.Add(new Particle
                {
                    sr = sr, pos = new Vector2(kidX - 20f, 615f), vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s,   // from his face
                    life = 0.7f + 0.15f * tier, gravity = 260f, spin = UnityEngine.Random.Range(-300f, 300f),
                    size = UnityEngine.Random.Range(0.55f, 0.85f), endSize = 0.2f, color = Color.white,
                });
            }
        }

        public void Confetti(int count = 70)
        {
            var pill = Art.Pill(6, 12);
            bool green = Meta.Seasons.Green(Meta.Seasons.Now);           // national days: green and white confetti
            for (int i = 0; i < count; i++)
            {
                var sr = Take(pill, 90);
                var c = green ? (i % 3 == 2 ? Color.white : new Color(0f, 0.6f, 0.33f)) : ConfettiColors[i % ConfettiColors.Length];
                sr.color = c;
                _parts.Add(new Particle
                {
                    sr = sr, pos = new Vector2(UnityEngine.Random.Range(-10f, 400f), UnityEngine.Random.Range(-60f, 40f)),
                    vel = new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(80f, 220f)), life = 2.4f, gravity = 60f,
                    spin = UnityEngine.Random.Range(-540f, 540f), size = UnityEngine.Random.Range(0.8f, 1.3f), endSize = 0.8f, color = c,
                });
            }
        }

        public void Ember(Vec2 at)
        {
            var disc = Art.Disc();
            for (int i = 0; i < 6; i++)
            {
                var sr = Take(disc, 72);
                var c = i % 2 == 0 ? new Color(1f, 0.55f, 0.15f) : new Color(1f, 0.85f, 0.3f);
                sr.color = c;
                _parts.Add(new Particle { sr = sr, pos = new Vector2((float)at.X, (float)at.Y), vel = new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(-90f, -30f)), life = 0.5f, gravity = -40f, size = 0.2f, endSize = 0f, color = c });
            }
        }

        public void Pierce(Vec2 at, Vec2 dir)
        {
            var pill = Art.Pill(4, 26);
            for (int i = 0; i < 3; i++)
            {
                var sr = Take(pill, 72);
                var c = new Color(1f, 0.6f, 0.2f, 0.9f);
                sr.color = c;
                float ang = Mathf.Atan2(-(float)dir.Y, (float)dir.X) * Mathf.Rad2Deg - 90f;
                sr.transform.localRotation = Quaternion.Euler(0, 0, ang);
                _parts.Add(new Particle { sr = sr, pos = new Vector2((float)at.X, (float)at.Y) - new Vector2((float)dir.X, (float)dir.Y) * (8 * i), vel = Vector2.zero, life = 0.25f, size = 1f, endSize = 0.2f, rot = ang, color = c });
            }
        }

        /// <summary>النعال الطاير: spins in from off-screen the way mums throw it, smacks the block, then onHit.</summary>
        public void Slipper(Vec2 target, Action onHit)
        {
            var sr = Take(Sprites.Get("play/btn_slipper"), 95);
            var from = new Vector2(430f, 120f);
            var to = new Vector2((float)target.X, (float)target.Y);
            float t = 0f;
            bool hit = false;
            _jobs.Add(dt =>
            {
                t += dt;
                float k = Mathf.Clamp01(t / 0.42f);
                Vector2 p = Vector2.Lerp(from, to, Anim.InCubic(k * 0.6f + 0.4f * k * k));
                p.y -= Mathf.Sin(k * Mathf.PI) * 50f;
                sr.transform.localPosition = BoardSpace.ToWorld(p.x, p.y, -0.7f);
                sr.transform.localRotation = Quaternion.Euler(0, 0, -t * 1100f);
                float s = Mathf.Lerp(0.5f, 0.75f, k);
                sr.transform.localScale = new Vector3(s, s, 1);
                if (k >= 1f && !hit)
                {
                    hit = true;
                    onHit?.Invoke();
                    Sparkle(target, 10);
                }
                if (t > 0.6f) { Give(sr); return false; }
                if (hit) sr.color = new Color(1, 1, 1, 1f - (t - 0.42f) / 0.18f);
                return true;
            });
        }

        /// <summary>الحبحبة: drops from the sky with a whistle and splats the 3 x 3 area, then onHit.</summary>
        public void Watermelon(Vec2 centre, Action onHit)
        {
            var sr = Take(Sprites.Get("play/btn_watermelon"), 95);
            var to = new Vector2((float)centre.X, (float)centre.Y);
            float t = 0f;
            bool hit = false;
            _jobs.Add(dt =>
            {
                t += dt;
                float k = Mathf.Clamp01(t / 0.6f);
                float y = Mathf.Lerp(-80f, to.y, k * k);
                sr.transform.localPosition = BoardSpace.ToWorld(to.x, y, -0.7f);
                float s = Mathf.Lerp(0.6f, 1.0f, k);
                sr.transform.localScale = new Vector3(s, s, 1);
                sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 20f) * 12f);
                if (k >= 1f && !hit)
                {
                    hit = true;
                    Give(sr);
                    onHit?.Invoke();
                    Splat(to);
                    return false;
                }
                return true;
            });
        }

        void Splat(Vector2 at)
        {
            var disc = Art.Disc();
            for (int i = 0; i < 26; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, s = UnityEngine.Random.Range(90f, 260f);
                var c = i % 5 == 0 ? new Color(0.18f, 0.6f, 0.3f) : i % 7 == 0 ? new Color(0.15f, 0.12f, 0.12f) : new Color(0.95f, 0.3f, 0.36f);
                var sr = Take(disc, 94);
                sr.color = c;
                _parts.Add(new Particle { sr = sr, pos = at, vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life = 0.6f, gravity = 500f, size = UnityEngine.Random.Range(0.18f, 0.36f), endSize = 0.05f, color = c });
            }
        }

        public void Tick(float dt, float kidX)
        {
            _datesThisFrame = 0;
            for (int i = _jobs.Count - 1; i >= 0; i--) if (!_jobs[i](dt)) _jobs.RemoveAt(i);
            for (int i = _parts.Count - 1; i >= 0; i--)
            {
                var p = _parts[i];
                if (p.date > 0)
                {
                    if (!TickDate(p, dt)) { Give(p.sr); _parts.RemoveAt(i); }
                    continue;
                }
                p.age += dt;
                float k = p.age / p.life;
                if (k >= 1f) { Give(p.sr); _parts.RemoveAt(i); continue; }
                p.vel.y += p.gravity * dt;
                p.pos += p.vel * dt;
                p.rot += p.spin * dt;
                p.sr.transform.localPosition = BoardSpace.ToWorld(p.pos.x, p.pos.y, -0.6f);
                p.sr.transform.localRotation = Quaternion.Euler(0, 0, p.rot);
                float s = Mathf.Lerp(p.size, p.endSize, k);
                p.sr.transform.localScale = new Vector3(s, s, 1);
                var c = p.color;
                c.a *= k > 0.8f ? (1f - k) / 0.2f : 1f;
                p.sr.color = c;
            }
        }
    }
}
