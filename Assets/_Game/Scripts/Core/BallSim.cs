using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    public enum ContactKind { Wall, Ceiling, Block, Ground, Piece }

    public enum SimEventType
    {
        Launch, Bounce, Hit, Break, Land,
        Collect,     // a ball took a loose football or a coffee cup
        Teleport,    // a ball went in one باب نجدي and out of the other (Pos/BlockId = in, To/HpAfter = out)
        Spin,        // a فرّارة sent a ball off in a new direction
        Explode,     // a علبة فرقيع burst (Pos = its centre)
        Shield,      // a ضب shrugged off the first hit of the turn
        Stick,       // a شهد caught a ball
        Release,     // the شهد let the ball drop
        NetHit,      // a hit landed on a شبكة (HpAfter = what is left of the net)
        NetTorn,     // the net tore and fell
        Split,       // a twin ball split in two (Ball = the new ball)
        Pierce,      // a rocket ball went through a block
        Burn,        // an ember mark burnt a block at the end of the turn
        Crumble,     // a sweet of حفنة القرقيعان crumbled on the block it hit (it is gone, counted as landed)
        Henna,       // a نقش الحناء mark went on a block (BlockId); at the end of the turn, each block of its row takes a Burn-like hit
        HennaRow,    // a henna-marked row lost its 1 at the end of the turn (Pos = the mark, BlockId = the marked block)
        Smoke,       // المبخرة's smoke rose up a column (Pos = the block hit, To = the top of the column)
        TopSpin,     // الدوّامة spun on the block it hit (Pos)
    }

    /// <summary>
    /// Something that happened during a shot, stamped with its exact time inside the 240 Hz step,
    /// so the view can put squash, sparks and number pops on the frame of impact.
    /// </summary>
    public readonly struct SimEvent
    {
        public readonly SimEventType Type;
        public readonly double Time;        // seconds since the shot started
        public readonly int Ball;           // -1 when no ball is involved
        public readonly Vec2 Pos;           // ball centre at the event
        public readonly Vec2 Normal;        // surface normal for contacts
        public readonly Vec2 Dir;           // ball direction after the event
        public readonly ContactKind Kind;
        public readonly int BlockId;        // -1 when not a piece
        public readonly int HpAfter;
        public readonly Vec2 To;            // Teleport: where the ball came out

        public SimEvent(SimEventType type, double time, int ball, Vec2 pos, Vec2 normal, Vec2 dir, ContactKind kind, int blockId, int hpAfter, Vec2 to = default)
        {
            Type = type; Time = time; Ball = ball; Pos = pos; Normal = normal; Dir = dir; Kind = kind; BlockId = blockId; HpAfter = hpAfter; To = to;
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
        public int Damage;       // taken off per hit: the gear's damage, doubled by golden boots and by a coffee cup
        public bool Coffee;
        public Gear Kind;
        public bool Split;       // a twin that has already split (and every twin it made)
        public bool Pierced;     // a rocket that has already gone through a block
        public bool Spent;       // her shots and الدوّامة: the special part has happened (a sweet: it was one of a handful)
        public int Inside;       // pass-through piece the ball is still inside after using it (-1: none)
        public int Ignore;       // block the ball is passing through (honeycomb drop, rocket); cleared on the next contact (-1: none)
        public int StuckOn;      // honeycomb holding the ball (-1: none)
        public double ReleaseAt; // shot time the honeycomb lets go
        public bool Stuck => StuckOn >= 0;
    }

    /// <summary>
    /// The deterministic ball simulation: constant speed, fixed 240 Hz steps, exact mirror reflections,
    /// earliest contact first and up to four contacts per step, balls pass through each other.
    /// Contains no engine code, so the aim guide, the automatic level tester and the game all run the same rules.
    /// Counters (score, breaks, dates...) add up from the last Shoot or ResetCounters.
    /// </summary>
    public sealed class BallSim
    {
        public readonly GameRules R;
        public readonly Board Board;
        public readonly List<SimEvent> Events = new List<SimEvent>();

        BallState[] _balls = new BallState[16];
        int _count;
        readonly List<BallState> _spawns = new List<BallState>();
        Vec2 _start, _dir;
        int _landedCount, _launchCount;

        public double Time { get; private set; }
        public int Count => _count;
        public double FirstLandX { get; private set; } = double.NaN;
        public bool Active { get; private set; }
        public bool Done => Active && _landedCount == _count && _spawns.Count == 0;

        // ---- counters
        public int Breaks { get; private set; }
        public int GoldBreaks { get; private set; }
        public int Pickups { get; private set; }            // loose footballs taken
        public int Score { get; private set; }
        public int Dates { get; private set; }              // dates dropped by broken blocks
        public int BlockHits { get; private set; }          // every contact with a solid piece (for «ارتدادات!»)
        public readonly HashSet<int> EmberTouched = new HashSet<int>();
        public readonly HashSet<int> HennaMarked = new HashSet<int>();

        /// <summary>A windy level's sideways push (Weather.Wind): added to a ball's unit direction per second, so it curves.</summary>
        public double Wind;

        /// <summary>Points per point of a number = ScorePerDamage × this (GearRules.ScoreWeight of the level's gear).</summary>
        public int ScoreWeight = 1;

        public BallSim(GameRules rules, Board board, int scoreWeight = 1)
        {
            R = rules;
            Board = board;
            ScoreWeight = Math.Max(1, scoreWeight);
        }

        int PerPoint => R.ScorePerDamage * ScoreWeight;

        public BallState Ball(int i) => _balls[i];

        public void ResetCounters()
        {
            Breaks = GoldBreaks = Pickups = Score = Dates = BlockHits = 0;
            EmberTouched.Clear();
            HennaMarked.Clear();
        }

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

        /// <summary>Start a shot: count balls of a kind leave the start point one after another along dir, each taking damage off per hit.</summary>
        public void Shoot(Vec2 start, Vec2 dir, int count, int damage = 1, Gear kind = Gear.Football)
        {
            _start = start;
            _dir = ClampAim(dir, R);
            _count = Math.Max(1, count);
            if (_balls.Length < _count) _balls = new BallState[Math.Max(_count, _balls.Length * 2)];
            for (int i = 0; i < _count; i++)
            {
                _balls[i] = new BallState { Damage = Math.Max(1, damage), Kind = kind, Inside = -1, Ignore = -1, StuckOn = -1 };
            }
            _spawns.Clear();
            _landedCount = 0;
            _launchCount = _count;
            Time = 0;
            FirstLandX = double.NaN;
            ResetCounters();
            Events.Clear();
            Active = true;
        }

        /// <summary>Recall: every ball in the air drops straight down through the blocks; damage done so far is kept.</summary>
        public void Recall()
        {
            for (int i = 0; i < _count; i++)
            {
                if (_balls[i].Launched && !_balls[i].Landed)
                {
                    _balls[i].Recalled = true;
                    _balls[i].StuckOn = -1;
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
            for (int i = 0; i < _count; i++)
            {
                ref BallState b = ref _balls[i];
                if (!b.Launched)
                {
                    double t0 = i * R.StreamGap;
                    if (i >= _launchCount || Time + dt <= t0) continue;
                    b.Launched = true;
                    b.Pos = _start;
                    b.PrevPos = _start;
                    b.Dir = _dir;
                    Events.Add(new SimEvent(SimEventType.Launch, t0, i, _start, Vec2.Zero, _dir, ContactKind.Wall, -1, 0));
                    if (b.Kind == Gear.Candy && !b.Spent)
                    {
                        // حفنة القرقيعان: the handful opens as it leaves: two more sweets either side of the aim
                        b.Spent = true;
                        foreach (double a in new[] { -R.CandySpreadDeg, R.CandySpreadDeg })
                        {
                            var sweet = b;
                            sweet.Dir = ClampAim(_dir.Rotated(a), R);
                            _spawns.Add(sweet);
                        }
                    }
                    // the ball only flies for the part of this step after its launch time
                    Move(ref b, i, Math.Max(0, Time + dt - t0), Math.Max(Time, t0));
                    continue;
                }
                if (b.Landed) continue;
                b.PrevPos = b.Pos;
                if (b.Stuck)
                {
                    Block honey = Board.Find(b.StuckOn);
                    double releaseAt = honey != null && honey.Alive ? b.ReleaseAt : Time;   // a broken honeycomb lets go at once
                    if (Time + dt <= releaseAt) continue;
                    double from = Math.Max(Time, releaseAt);
                    b.Ignore = b.StuckOn;
                    b.StuckOn = -1;
                    b.Dir = new Vec2(0, 1);
                    Events.Add(new SimEvent(SimEventType.Release, from, i, b.Pos, Vec2.Zero, b.Dir, ContactKind.Block, b.Ignore, 0));
                    Move(ref b, i, Time + dt - from, from);
                    continue;
                }
                Move(ref b, i, dt, Time);
            }
            // twins made during this step join after it, so no ref above is ever moved
            if (_spawns.Count > 0)
            {
                foreach (var s in _spawns)
                {
                    if (_count == _balls.Length) Array.Resize(ref _balls, _balls.Length * 2);
                    _balls[_count] = s;
                    Events.Add(new SimEvent(SimEventType.Split, Time + dt, _count, s.Pos, Vec2.Zero, s.Dir, ContactKind.Block, -1, 0));
                    _count++;
                }
                _spawns.Clear();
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
            // عجاج: the wind leans the ball sideways a little each step (not a ball dropping after the recall)
            if (Wind != 0 && !b.Recalled)
            {
                Vec2 d = new Vec2(b.Dir.X + Wind * dt, b.Dir.Y);
                if (d.LengthSq > 1e-12) b.Dir = AntiLoop(d.Normalized);
            }
            // a ball leaves the piece it was inside once it is clear of it
            if (b.Inside >= 0)
            {
                Block inside = Board.Find(b.Inside);
                if (inside == null || !inside.Alive || !inside.InsideTrigger(b.Pos)) b.Inside = -1;
            }
            double remaining = R.BallSpeed * dt;
            double travelled = 0;
            for (int k = 0; k < R.MaxContactsPerStep && remaining > 1e-9; k++)
            {
                if (!FindHit(b.Pos, b.Dir, remaining, b.Recalled, b.Inside, b.Ignore, true, out double s, out Vec2 n, out ContactKind kind, out Block blk))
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
                if (kind == ContactKind.Piece)
                {
                    UsePiece(ref b, index, blk, t);
                    continue;                                  // no bounce: the ball flies on through
                }
                if (kind == ContactKind.Block)
                {
                    BlockHits++;
                    if (b.Kind == Gear.Ember) EmberTouched.Add(blk.Id);
                    if (b.Kind == Gear.Henna && b.Spent) HennaMarked.Add(blk.Id);     // after the first (Special marks it), every block it touches
                    if (b.Kind == Gear.Candy)
                    {
                        // a sweet hits the first block it meets and crumbles there: it is gone (no bounce)
                        HitBlock(ref b, index, blk, t, n);
                        b.Landed = true;
                        _landedCount++;
                        Events.Add(new SimEvent(SimEventType.Crumble, t, index, b.Pos, n, b.Dir, kind, blk.Id, blk.Hp));
                        return;
                    }
                    if (b.Kind == Gear.Rocket && !b.Pierced)
                    {
                        // الكورة الصاروخية: the first block it meets takes the hit and the ball flies straight through
                        b.Pierced = true;
                        b.Ignore = blk.Id;
                        HitBlock(ref b, index, blk, t, n);
                        Events.Add(new SimEvent(SimEventType.Pierce, t, index, b.Pos, n, b.Dir, kind, blk.Id, blk.Hp));
                        continue;
                    }
                }
                b.Dir = b.Dir.Reflect(n).Normalized;
                b.Ignore = -1;                                 // any real contact ends a pass-through
                int id = -1, hpAfter = 0;
                if (kind == ContactKind.Block)
                {
                    id = blk.Id;
                    hpAfter = HitBlock(ref b, index, blk, t, n);
                }
                b.Dir = AntiLoop(b.Dir);
                Events.Add(new SimEvent(SimEventType.Bounce, t, index, b.Pos, n, b.Dir, kind, id, hpAfter));
                if (kind == ContactKind.Block && b.Kind == Gear.Twin && !b.Split)
                {
                    // كورة التوأم: on its first block hit a second ball leaves the same spot at an angle
                    b.Split = true;
                    Vec2 twin = AntiLoop(b.Dir.Rotated(R.TwinSplitDeg));
                    if (twin.Dot(n) <= 0.05) twin = AntiLoop(b.Dir.Rotated(-R.TwinSplitDeg));
                    if (twin.Dot(n) > 0.05)
                    {
                        var clone = b;
                        clone.Dir = twin;
                        clone.PrevPos = b.Pos;
                        clone.Inside = -1;
                        clone.Ignore = -1;
                        _spawns.Add(clone);
                    }
                }
                if (kind == ContactKind.Block && !b.Spent && (b.Kind == Gear.Henna || b.Kind == Gear.Incense || b.Kind == Gear.Top))
                {
                    b.Spent = true;
                    Special(b.Kind, blk, t, index, b.Pos);
                }
                if (kind == ContactKind.Block && blk.Kind == PieceKind.Honeycomb && blk.Alive)
                {
                    // شهد: the ball sticks where it hit, then drops straight down
                    b.StuckOn = blk.Id;
                    b.ReleaseAt = t + R.HoneyHold;
                    Events.Add(new SimEvent(SimEventType.Stick, t, index, b.Pos, n, b.Dir, kind, blk.Id, blk.Hp));
                    return;
                }
            }
        }

        /// <summary>Anti-loop: a path within a few degrees of horizontal tilts downward.</summary>
        Vec2 AntiLoop(Vec2 d)
        {
            double minSin = Math.Sin(R.AntiLoopDeg * Math.PI / 180.0);
            if (Math.Abs(d.Y) >= minSin) return d;
            double ang = d.AngleDeg + R.AntiLoopDeg * (d.X >= 0 ? 1 : -1);
            return Vec2.FromAngleDeg(ang);
        }

        /// <summary>A ball meets a solid piece. Returns the piece's number after the hit.</summary>
        int HitBlock(ref BallState b, int index, Block blk, double t, Vec2 n)
        {
            if ((blk.Kind == PieceKind.Lizard || blk.Guarded) && blk.ShieldUp && !blk.Netted)
            {
                blk.ShieldUp = false;
                Events.Add(new SimEvent(SimEventType.Shield, t, index, b.Pos, n, b.Dir, ContactKind.Block, blk.Id, blk.Hp));
                return blk.Hp;
            }
            Damage(blk, b.Damage, t, index, b.Pos, n, b.Dir);
            return blk.Hp;
        }

        /// <summary>Take amount off a piece: from its net first, then its number; break it at zero.</summary>
        void Damage(Block blk, int amount, double t, int ball, Vec2 pos, Vec2 n, Vec2 dir, SimEventType hitType = SimEventType.Hit)
        {
            if (!blk.Alive || amount <= 0) return;
            if (blk.Netted)
            {
                int dealt = Math.Min(blk.NetHp, amount);
                blk.NetHp -= dealt;
                Score += dealt * PerPoint / 2;
                Events.Add(new SimEvent(SimEventType.NetHit, t, ball, pos, n, dir, ContactKind.Block, blk.Id, blk.NetHp));
                if (!blk.Netted)
                {
                    blk.Rebuild(R);                             // the outline shrinks back to the dates
                    Events.Add(new SimEvent(SimEventType.NetTorn, t, ball, blk.Centre, n, dir, ContactKind.Block, blk.Id, blk.Hp));
                }
                return;                                         // the hit that tears the net stops at the net
            }
            int taken = Math.Min(blk.Hp, amount);
            blk.Hp -= taken;
            Score += taken * PerPoint;
            Events.Add(new SimEvent(hitType, t, ball, pos, n, dir, ContactKind.Block, blk.Id, blk.Hp));
            if (blk.Hp > 0) return;
            Break(blk, t, ball, pos, n, dir);
        }

        void Break(Block blk, double t, int ball, Vec2 pos, Vec2 n, Vec2 dir)
        {
            blk.Alive = false;
            blk.Hp = 0;
            Breaks++;
            Score += R.ScorePerBreak;
            if (blk.Gold) { GoldBreaks++; Score += R.ScorePerGold; }
            Dates += Scoring.DatesFor(blk);
            Events.Add(new SimEvent(SimEventType.Break, t, ball, pos, n, dir, ContactKind.Block, blk.Id, 0));
            if (blk.Kind == PieceKind.Firecracker) Explode(blk, t, ball);
        }

        /// <summary>علبة فرقيع: takes FirecrackerBlast off each of the 8 neighbours; a neighbouring box bursts in turn.</summary>
        void Explode(Block box, double t, int ball)
        {
            Events.Add(new SimEvent(SimEventType.Explode, t, ball, box.Centre, Vec2.Zero, Vec2.Zero, ContactKind.Block, box.Id, 0));
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    Block nb = Board.At(box.Row + dr, box.Col + dc);
                    if (nb == null || !nb.Solid || nb.Row < 0) continue;
                    Damage(nb, R.FirecrackerBlast, t, ball, nb.Centre, Vec2.Zero, Vec2.Zero);
                }
            }
        }

        /// <summary>
        /// Her shots and الدوّامة, on the first block one hits (after its own hit): نقش الحناء marks it for the end of the turn
        /// (and every block it touches after that);
        /// المبخرة's smoke takes IncenseSmoke off every block above it in its column; الدوّامة takes TopSpin off each of
        /// the 8 round it.
        /// </summary>
        void Special(Gear kind, Block blk, double t, int ball, Vec2 pos)
        {
            switch (kind)
            {
                case Gear.Henna:
                    HennaMarked.Add(blk.Id);
                    Events.Add(new SimEvent(SimEventType.Henna, t, ball, blk.Centre, Vec2.Zero, Vec2.Zero, ContactKind.Block, blk.Id, blk.Hp));
                    break;
                case Gear.Incense:
                {
                    Vec2 top = blk.Centre;
                    var above = new List<Block>();
                    foreach (var o in Board.Blocks)
                        if (o.Alive && o.Solid && o.Row >= 0 && o.Col == blk.Col && o.Row < blk.Row) above.Add(o);
                    above.Sort((x, y) => y.Row.CompareTo(x.Row));            // nearest first, as the smoke rises
                    if (above.Count > 0) top = above[above.Count - 1].Centre;
                    Events.Add(new SimEvent(SimEventType.Smoke, t, ball, blk.Centre, Vec2.Zero, Vec2.Zero, ContactKind.Block, blk.Id, blk.Hp, top));
                    foreach (var o in above) Damage(o, R.IncenseSmoke, t, ball, o.Centre, Vec2.Zero, Vec2.Zero);
                    break;
                }
                case Gear.Top:
                    Events.Add(new SimEvent(SimEventType.TopSpin, t, ball, pos, Vec2.Zero, Vec2.Zero, ContactKind.Block, blk.Id, blk.Hp));
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (dr == 0 && dc == 0) continue;
                            Block nb = Board.At(blk.Row + dr, blk.Col + dc);
                            if (nb == null || !nb.Solid || nb.Row < 0) continue;
                            Damage(nb, R.TopSpin, t, ball, nb.Centre, Vec2.Zero, Vec2.Zero);
                        }
                    break;
            }
        }

        /// <summary>
        /// نقش الحناء: at the end of the turn every block in the row of a marked block loses HennaRow (each block once, however
        /// many marks its row has; the marked block too, if it still stands).
        /// </summary>
        public void ApplyHenna()
        {
            if (HennaMarked.Count == 0) return;
            var rows = new Dictionary<int, Block>();
            foreach (int id in HennaMarked)
            {
                Block m = Board.Find(id);
                if (m == null) continue;
                if (!rows.ContainsKey(m.Row) || m.Id < rows[m.Row].Id) rows[m.Row] = m;
            }
            HennaMarked.Clear();
            var keys = new List<int>(rows.Keys);
            keys.Sort();
            foreach (int row in keys)
            {
                var mark = rows[row];
                Events.Add(new SimEvent(SimEventType.HennaRow, Time, -1, mark.Centre, Vec2.Zero, Vec2.Zero, ContactKind.Block, mark.Id, 0));
                var inRow = new List<Block>();
                foreach (var o in Board.Blocks) if (o.Alive && o.Solid && o.Row == row) inRow.Add(o);
                inRow.Sort((x, y) => x.Col.CompareTo(y.Col));
                foreach (var o in inRow) Damage(o, R.HennaRow, Time, -1, o.Centre, Vec2.Zero, Vec2.Zero, SimEventType.Burn);
            }
        }

        /// <summary>كورة الجمر: at the end of the turn every block an ember ball touched loses EmberBurn more.</summary>
        public void BurnEmbers()
        {
            if (EmberTouched.Count == 0) return;
            var ids = new List<int>(EmberTouched);
            ids.Sort();
            EmberTouched.Clear();
            foreach (int id in ids)
            {
                Block blk = Board.Find(id);
                if (blk == null || !blk.Alive || !blk.Solid) continue;
                Damage(blk, R.EmberBurn, Time, -1, blk.Centre, Vec2.Zero, Vec2.Zero, SimEventType.Burn);
            }
        }

        /// <summary>The slipper and the watermelon: break a block outright, whatever its number or net (it still bursts if it is a firecracker box).</summary>
        public void Smash(Block blk)
        {
            if (blk == null || !blk.Alive || !blk.Solid) return;
            if (blk.Netted)
            {
                blk.NetHp = 0;
                blk.Rebuild(R);
                Events.Add(new SimEvent(SimEventType.NetTorn, Time, -1, blk.Centre, Vec2.Zero, Vec2.Zero, ContactKind.Block, blk.Id, blk.Hp));
            }
            Score += blk.Hp * PerPoint;
            Break(blk, Time, -1, blk.Centre, Vec2.Zero, Vec2.Zero);
        }

        /// <summary>A ball flies into a pass-through piece.</summary>
        void UsePiece(ref BallState b, int index, Block piece, double t)
        {
            b.Inside = piece.Id;
            switch (piece.Kind)
            {
                case PieceKind.Football:
                    piece.Alive = false;
                    Pickups++;
                    b.Inside = -1;
                    Events.Add(new SimEvent(SimEventType.Collect, t, index, b.Pos, Vec2.Zero, b.Dir, ContactKind.Piece, piece.Id, 0));
                    break;
                case PieceKind.Coffee:
                    piece.Used = true;
                    if (!b.Coffee)
                    {
                        b.Coffee = true;
                        b.Damage *= 2;
                        Events.Add(new SimEvent(SimEventType.Collect, t, index, b.Pos, Vec2.Zero, b.Dir, ContactKind.Piece, piece.Id, 0));
                    }
                    break;
                case PieceKind.Pinwheel:
                    piece.Used = true;
                    b.Dir = SpinDirection();
                    Events.Add(new SimEvent(SimEventType.Spin, t, index, b.Pos, Vec2.Zero, b.Dir, ContactKind.Piece, piece.Id, 0));
                    break;
                case PieceKind.Door:
                {
                    Block other = Board.Find(piece.Link);
                    if (other == null || !Board.IsActive(other)) break;     // a door whose partner is gone does nothing
                    Vec2 from = b.Pos;
                    // come out of the other door as if both were the same doorway, still flying the same way
                    Vec2 exit = other.Centre - (b.Pos - piece.Centre);
                    b.Pos = exit;
                    b.PrevPos = exit;                                       // no in-between frame across the board
                    b.Inside = other.Id;
                    Events.Add(new SimEvent(SimEventType.Teleport, t, index, from, Vec2.Zero, b.Dir, ContactKind.Piece, piece.Id, other.Id, exit));
                    break;
                }
            }
        }

        /// <summary>فرّارة: a seeded random direction, kept at least 15° away from horizontal.</summary>
        Vec2 SpinDirection()
        {
            double ang = Board.Rng.NextDouble() * 360.0;
            Vec2 d = Vec2.FromAngleDeg(ang);
            double minSin = Math.Sin(15 * Math.PI / 180.0);
            if (Math.Abs(d.Y) < minSin)
            {
                double ySign = d.Y < 0 ? -1 : 1;
                double xSign = d.X < 0 ? -1 : 1;
                d = new Vec2(xSign * Math.Cos(15 * Math.PI / 180.0), ySign * minSin);
            }
            return d.Normalized;
        }

        /// <summary>Earliest contact along a path: walls, ceiling, ground, solid pieces and (optionally) pass-through pieces.</summary>
        public bool FindHit(Vec2 p, Vec2 d, double maxS, bool ignoreBlocks, int insideId, int ignoreId, bool includePieces,
            out double best, out Vec2 normal, out ContactKind kind, out Block block)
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
                double reach = Block.BoundRadius + R.NetPad + r;
                for (int i = 0; i < blocks.Count; i++)
                {
                    Block blk = blocks[i];
                    if (!blk.Alive || blk.Row < 0) continue;
                    if (blk.Solid)
                    {
                        if (blk.Id == ignoreId) continue;
                        if (!NearPath(p, d, Math.Min(maxS, best), blk.Centre, reach)) continue;
                        if (blk.Raycast(p, d, Math.Min(maxS, best), out double s, out Vec2 n) && s < best)
                        {
                            best = s; normal = n; kind = ContactKind.Block; block = blk;
                        }
                    }
                    else if (includePieces && blk.Id != insideId)
                    {
                        if (blk.TriggerEntry(p, d, Math.Min(maxS, best), out double s) && s < best)
                        {
                            best = s; normal = Vec2.Zero; kind = ContactKind.Piece; block = blk;
                        }
                    }
                }
            }
            if (best == double.MaxValue) return false;
            if (kind != ContactKind.Block && kind != ContactKind.Piece) block = null;
            return true;
        }

        /// <summary>Earliest solid contact along a path (pass-through pieces are flown through).</summary>
        public bool FindHit(Vec2 p, Vec2 d, double maxS, bool ignoreBlocks, out double best, out Vec2 normal, out ContactKind kind, out Block block)
            => FindHit(p, d, maxS, ignoreBlocks, -1, -1, false, out best, out normal, out kind, out block);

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
        /// using the same contact code but without touching the blocks. Pass-through pieces don't stop it. Stops at the ground.
        /// </summary>
        public List<Vec2> TraceGuide(Vec2 start, Vec2 dir, int bounces, List<Vec2> into = null)
        {
            var pts = into ?? new List<Vec2>(bounces + 2);
            pts.Clear();
            Vec2 p = start, d = ClampAim(dir, R);
            pts.Add(p);
            if (Wind != 0) return TraceWindy(p, d, bounces, pts);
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

        /// <summary>The guide on a windy level: walked in short steps, leaning with the wind as the ball will.</summary>
        List<Vec2> TraceWindy(Vec2 p, Vec2 d, int bounces, List<Vec2> pts)
        {
            const double seg = 6;
            double dtSeg = seg / R.BallSpeed;
            int hits = 0;
            for (int i = 0; i < 900; i++)
            {
                if (FindHit(p, d, seg, false, out double s, out Vec2 n, out ContactKind kind, out Block _))
                {
                    p += d * s;
                    pts.Add(p);
                    if (kind == ContactKind.Ground || hits++ >= bounces) break;
                    d = d.Reflect(n).Normalized;
                    continue;
                }
                p += d * seg;
                if (i % 3 == 0) pts.Add(p);
                Vec2 w = new Vec2(d.X + Wind * dtSeg, d.Y);
                d = AntiLoop(w.Normalized);
            }
            return pts;
        }
    }
}
