using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    public enum ContactKind { Wall, Ceiling, Block, Ground }

    public enum SimEventType { Launch, Bounce, Hit, Break, Land }

    /// <summary>
    /// Something that happened during a shot, stamped with its exact time inside the 240 Hz step,
    /// so the view can put squash, sparks and number pops on the frame of impact.
    /// </summary>
    public readonly struct SimEvent
    {
        public readonly SimEventType Type;
        public readonly double Time;        // seconds since the shot started
        public readonly int Ball;
        public readonly Vec2 Pos;           // ball centre at the event
        public readonly Vec2 Normal;        // surface normal for contacts
        public readonly Vec2 Dir;           // ball direction after the event
        public readonly ContactKind Kind;
        public readonly int BlockId;        // -1 when not a block
        public readonly int HpAfter;

        public SimEvent(SimEventType type, double time, int ball, Vec2 pos, Vec2 normal, Vec2 dir, ContactKind kind, int blockId, int hpAfter)
        {
            Type = type; Time = time; Ball = ball; Pos = pos; Normal = normal; Dir = dir; Kind = kind; BlockId = blockId; HpAfter = hpAfter;
        }

        public override string ToString() => $"{Type} t={Time:0.0000} ball={Ball} pos={Pos} kind={Kind} block={BlockId} hp={HpAfter}";
    }

    public struct BallState
    {
        public Vec2 Pos;
        public Vec2 PrevPos;     // position at the start of the last step, for render interpolation
        public Vec2 Dir;         // unit direction
        public bool Launched;
        public bool Landed;
        public bool Recalled;    // dropping straight down after the recall button
    }

    /// <summary>
    /// The deterministic ball simulation: constant speed, fixed 240 Hz steps, exact mirror reflections,
    /// earliest contact first and up to four contacts per step, balls pass through each other.
    /// Contains no engine code, so the aim guide, the automatic level tester and the game all run the same rules.
    /// </summary>
    public sealed class BallSim
    {
        public readonly GameRules R;
        public readonly Board Board;
        public readonly List<SimEvent> Events = new List<SimEvent>();

        BallState[] _balls = Array.Empty<BallState>();
        Vec2 _start, _dir;
        int _landedCount;

        public double Time { get; private set; }
        public int Count => _balls.Length;
        public double FirstLandX { get; private set; } = double.NaN;
        public int Breaks { get; private set; }
        public bool Active { get; private set; }
        public bool Done => Active && _landedCount == _balls.Length;

        public BallSim(GameRules rules, Board board)
        {
            R = rules;
            Board = board;
        }

        public BallState Ball(int i) => _balls[i];

        /// <summary>Limit an aim direction to at least the minimum launch angle above the ground; returns a unit vector.</summary>
        public static Vec2 ClampAim(Vec2 dir, GameRules r)
        {
            Vec2 d = dir.Normalized;
            if (d.LengthSq < 0.5) d = new Vec2(0, -1);
            double minUp = Math.Sin(r.MinLaunchAngleDeg * Math.PI / 180.0);
            if (d.Y > -minUp)
            {
                double side = d.X >= 0 ? 1 : -1;
                double ang = -r.MinLaunchAngleDeg;                       // just above horizontal, right
                d = side > 0 ? Vec2.FromAngleDeg(ang) : Vec2.FromAngleDeg(180 - ang);
            }
            return d;
        }

        /// <summary>Start a shot: count balls leave the start point one after another along dir.</summary>
        public void Shoot(Vec2 start, Vec2 dir, int count)
        {
            _start = start;
            _dir = ClampAim(dir, R);
            _balls = new BallState[Math.Max(1, count)];
            _landedCount = 0;
            Time = 0;
            FirstLandX = double.NaN;
            Breaks = 0;
            Events.Clear();
            Active = true;
        }

        /// <summary>Recall: every ball in the air drops straight down through the blocks; damage done so far is kept.</summary>
        public void Recall()
        {
            for (int i = 0; i < _balls.Length; i++)
            {
                if (_balls[i].Launched && !_balls[i].Landed)
                {
                    _balls[i].Recalled = true;
                    _balls[i].Dir = new Vec2(0, 1);
                }
                else if (!_balls[i].Launched)
                {
                    // not kicked yet: it simply lands where it is
                    _balls[i].Launched = true;
                    _balls[i].Recalled = true;
                    _balls[i].Pos = _start;
                    _balls[i].PrevPos = _start;
                    _balls[i].Dir = new Vec2(0, 1);
                }
            }
        }

        /// <summary>Advance one fixed step (1 / StepHz seconds).</summary>
        public void Step()
        {
            if (!Active || Done) return;
            double dt = R.Dt;
            for (int i = 0; i < _balls.Length; i++)
            {
                ref BallState b = ref _balls[i];
                if (!b.Launched)
                {
                    double t0 = i * R.StreamGap;
                    if (Time + dt <= t0) continue;
                    b.Launched = true;
                    b.Pos = _start;
                    b.PrevPos = _start;
                    b.Dir = _dir;
                    Events.Add(new SimEvent(SimEventType.Launch, t0, i, _start, Vec2.Zero, _dir, ContactKind.Wall, -1, 0));
                    // the ball only flies for the part of this step after its launch time
                    Move(ref b, i, Math.Max(0, Time + dt - t0), Math.Max(Time, t0));
                    continue;
                }
                if (b.Landed) continue;
                b.PrevPos = b.Pos;
                Move(ref b, i, dt, Time);
            }
            Time += dt;
        }

        void Move(ref BallState b, int index, double dt, double tStart)
        {
            if (!b.Recalled && tStart > R.PullAfter)
            {
                // long-turn pull: rotate gently toward straight down
                double target = 90, ang = b.Dir.AngleDeg;
                double step = R.PullDegPerSecond * dt;
                double diff = target - ang;
                while (diff > 180) diff -= 360;
                while (diff < -180) diff += 360;
                ang += Math.Max(-step, Math.Min(step, diff));
                b.Dir = Vec2.FromAngleDeg(ang);
            }
            double remaining = R.BallSpeed * dt;
            double travelled = 0;
            for (int k = 0; k < R.MaxContactsPerStep && remaining > 1e-9; k++)
            {
                if (!FindHit(b.Pos, b.Dir, remaining, b.Recalled, out double s, out Vec2 n, out ContactKind kind, out Block blk))
                {
                    b.Pos += b.Dir * remaining;
                    travelled += remaining;
                    remaining = 0;
                    break;
                }
                b.Pos += b.Dir * s;
                travelled += s;
                remaining -= s;
                double t = tStart + travelled / R.BallSpeed;
                if (kind == ContactKind.Ground)
                {
                    b.Pos = new Vec2(b.Pos.X, R.Ground);
                    b.Landed = true;
                    _landedCount++;
                    if (double.IsNaN(FirstLandX)) FirstLandX = Math.Max(R.MinLaunchX, Math.Min(R.MaxLaunchX, b.Pos.X));
                    Events.Add(new SimEvent(SimEventType.Land, t, index, b.Pos, new Vec2(0, -1), b.Dir, kind, -1, 0));
                    return;
                }
                b.Dir = b.Dir.Reflect(n).Normalized;
                int id = -1, hpAfter = 0;
                if (kind == ContactKind.Block)
                {
                    id = blk.Id;
                    blk.Hp--;
                    hpAfter = blk.Hp;
                    Events.Add(new SimEvent(SimEventType.Hit, t, index, b.Pos, n, b.Dir, kind, id, hpAfter));
                    if (blk.Hp <= 0)
                    {
                        blk.Alive = false;
                        Breaks++;
                        Events.Add(new SimEvent(SimEventType.Break, t, index, b.Pos, n, b.Dir, kind, id, 0));
                    }
                }
                // anti-loop: a path within a few degrees of horizontal after a bounce tilts downward
                double minSin = Math.Sin(R.AntiLoopDeg * Math.PI / 180.0);
                if (Math.Abs(b.Dir.Y) < minSin)
                {
                    double ang = b.Dir.AngleDeg + R.AntiLoopDeg * (b.Dir.X >= 0 ? 1 : -1);
                    b.Dir = Vec2.FromAngleDeg(ang);
                }
                Events.Add(new SimEvent(SimEventType.Bounce, t, index, b.Pos, n, b.Dir, kind, id, hpAfter));
            }
        }

        /// <summary>Earliest contact along a path: walls, ceiling, ground and every active block.</summary>
        public bool FindHit(Vec2 p, Vec2 d, double maxS, bool ignoreBlocks, out double best, out Vec2 normal, out ContactKind kind, out Block block)
        {
            best = double.MaxValue; normal = Vec2.Zero; kind = ContactKind.Wall; block = null;
            double r = R.BallRadius;
            // walls and ceiling are planes the ball centre can't cross
            if (d.X < -1e-12) TryPlane((R.WallLeft + r - p.X) / d.X, new Vec2(1, 0), ContactKind.Wall, maxS, ref best, ref normal, ref kind);
            if (d.X > 1e-12) TryPlane((R.WallRight - r - p.X) / d.X, new Vec2(-1, 0), ContactKind.Wall, maxS, ref best, ref normal, ref kind);
            if (d.Y < -1e-12) TryPlane((R.Ceiling + r - p.Y) / d.Y, new Vec2(0, 1), ContactKind.Ceiling, maxS, ref best, ref normal, ref kind);
            if (d.Y > 1e-12) TryPlane((R.Ground - p.Y) / d.Y, new Vec2(0, -1), ContactKind.Ground, maxS, ref best, ref normal, ref kind);
            if (!ignoreBlocks)
            {
                var blocks = Board.Blocks;
                for (int i = 0; i < blocks.Count; i++)
                {
                    Block blk = blocks[i];
                    if (!Board.IsActive(blk)) continue;
                    if (!NearPath(p, d, Math.Min(maxS, best), blk.Centre, Block.BoundRadius + r)) continue;
                    if (blk.Raycast(p, d, Math.Min(maxS, best), out double s, out Vec2 n) && s < best)
                    {
                        best = s; normal = n; kind = ContactKind.Block; block = blk;
                    }
                }
            }
            if (best == double.MaxValue) return false;
            if (kind != ContactKind.Block) block = null;
            return true;
        }

        static void TryPlane(double s, Vec2 n, ContactKind k, double maxS, ref double best, ref Vec2 normal, ref ContactKind kind)
        {
            if (s < 0) s = 0;
            if (s <= maxS && s < best) { best = s; normal = n; kind = k; }
        }

        static bool NearPath(Vec2 p, Vec2 d, double len, Vec2 c, double radius)
        {
            double u = Math.Max(0, Math.Min(len, (c - p).Dot(d)));
            return (p + d * u - c).LengthSq <= radius * radius;
        }

        /// <summary>
        /// The aim guide: the path a ball would take from start along dir, up to a number of bounces,
        /// using the same contact code but without touching the blocks. Stops at the ground.
        /// </summary>
        public List<Vec2> TraceGuide(Vec2 start, Vec2 dir, int bounces, List<Vec2> into = null)
        {
            var pts = into ?? new List<Vec2>(bounces + 2);
            pts.Clear();
            Vec2 p = start, d = ClampAim(dir, R);
            pts.Add(p);
            for (int k = 0; k <= bounces; k++)
            {
                if (!FindHit(p, d, 4000, false, out double s, out Vec2 n, out ContactKind kind, out Block _))
                {
                    pts.Add(p + d * 4000);
                    break;
                }
                p += d * s;
                pts.Add(p);
                if (kind == ContactKind.Ground) break;
                d = d.Reflect(n).Normalized;
            }
            return pts;
        }
    }
}
