using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    public enum Phase { Aim, Flying, Won, Lost }

    /// <summary>How a level is played: the ball chosen on the level card, the boosts picked for it, and the replay choices.</summary>
    [Serializable]
    public struct PlayOptions
    {
        public Gear gear;
        public BoostSet boosts;
        public bool practice;      // a replay just for fun: no score bar, no stars or best score (the game reads this)
        public int sky;            // a replay's time of day: 0 = the level's own, else the view's theme number + 1
        public bool goldenGoat;    // the rare golden goat: the first time dates reach her she eats them instead of ending the level

        public PlayOptions(Gear gear, BoostSet boosts = default)
        {
            this.gear = gear;
            this.boosts = boosts;
            practice = false;
            sky = 0;
            goldenGoat = false;
        }
    }

    /// <summary>
    /// One turn: aim, kick a stream of balls, let them bounce, then every block moves down a row
    /// and the special pieces make their between-turn moves. The goal is checked before the rows move,
    /// so breaking the last block always wins. Also runs the items, the one save per level, score, stars,
    /// dates and shot praise. Pure logic; the view drives it with Tick(seconds) and reads its state.
    /// </summary>
    public sealed class TurnLoop
    {
        public readonly GameRules R;
        public readonly LevelData Level;
        public readonly PlayOptions Options;
        public Gear Gear => Options.gear;
        public Board Board { get; private set; }
        public BallSim Sim { get; private set; }
        public Phase Phase { get; private set; }
        public int Turn { get; private set; }
        public int Balls { get; private set; }
        public double LaunchX { get; private set; }
        public bool Revived { get; private set; }
        public bool HoldingRows { get; private set; }       // فزعة: the next end of turn keeps the rows where they are
        public Praise LastPraise { get; private set; }
        public int FinalScore { get; private set; }         // set when the level is won (score + win bonus)
        public int Stars { get; private set; }
        public bool ClearedBoard { get; private set; }
        /// <summary>The golden goat is still waiting at the bottom (she saves the level once).</summary>
        public bool GoldenGoat { get; private set; }

        int _brokenBefore, _goldBefore, _scoreBefore, _datesBefore, _hitsBefore, _pickupsBefore;
        public int Pickups => _pickupsBefore + Sim.Pickups;   // +1s taken this level
        public int Broken => _brokenBefore + Sim.Breaks;
        public int GoldBroken => _goldBefore + Sim.GoldBreaks;
        public int Score => _scoreBefore + Sim.Score;
        public int Dates => _datesBefore + Sim.Dates;
        public int Damage => GearRules.Damage(Gear) * (Options.boosts.boots ? 2 : 1);
        public int GuideBounces => Options.boosts.sunglasses ? 1 : 0;

        /// <summary>Seconds of simulation waiting to be stepped; Accumulator / Dt is the render interpolation factor.</summary>
        public double Accumulator { get; private set; }

        /// <summary>What changed between the last two turns, for the view: sprouts grown, pieces gone, blocks netted.</summary>
        public readonly List<Block> Grown = new List<Block>();
        public readonly List<Block> Removed = new List<Block>();
        public readonly List<Block> Netted = new List<Block>();
        /// <summary>The date blocks the golden goat ate at the end of the last turn (empty on every other turn).</summary>
        public readonly List<Block> GoldenEaten = new List<Block>();

        public event Action TurnEnded;
        public event Action RowsMoved;

        public TurnLoop(GameRules rules, LevelData level) : this(rules, level, new PlayOptions(GearRules.ForLevel(level.id))) { }

        public TurnLoop(GameRules rules, LevelData level, Gear gear) : this(rules, level, new PlayOptions(gear)) { }

        public TurnLoop(GameRules rules, LevelData level, PlayOptions options)
        {
            R = rules;
            Level = level;
            Options = options;
            Restart();
        }

        TurnLoop(TurnLoop src)
        {
            R = src.R;
            Level = src.Level;
            Options = src.Options;
            Board = src.Board.Clone();
            Sim = new BallSim(R, Board, GearRules.ScoreWeight(Gear)) { Wind = Weather.Wind(Level.id) };
            Phase = src.Phase;
            Turn = src.Turn;
            Balls = src.Balls;
            LaunchX = src.LaunchX;
            Revived = src.Revived;
            HoldingRows = src.HoldingRows;
            GoldenGoat = src.GoldenGoat;
            BossActed = src.BossActed;
            _brokenBefore = src.Broken;
            _goldBefore = src.GoldBroken;
            _scoreBefore = src.Score;
            _datesBefore = src.Dates;
            _pickupsBefore = src.Pickups;
        }

        /// <summary>An independent copy to try a shot on (the bot and the tester plan with these). Only while aiming.</summary>
        public TurnLoop CloneForPlanning()
        {
            if (Phase == Phase.Flying) throw new InvalidOperationException("Clone only between shots");
            return new TurnLoop(this);
        }

        public void Restart()
        {
            Board = Level.BuildBoard(R);
            Sim = new BallSim(R, Board, GearRules.ScoreWeight(Gear)) { Wind = Weather.Wind(Level.id) };
            Phase = Phase.Aim;
            Turn = 1;
            Balls = Level.balls + (Options.boosts.sack ? 3 : 0);
            LaunchX = Math.Max(R.MinLaunchX, Math.Min(R.MaxLaunchX, Level.launchX));
            _brokenBefore = _goldBefore = _scoreBefore = _datesBefore = _hitsBefore = _pickupsBefore = 0;
            Accumulator = 0;
            Revived = false;
            HoldingRows = false;
            LastPraise = Praise.None;
            FinalScore = 0;
            Stars = 0;
            ClearedBoard = false;
            GoldenGoat = Options.goldenGoat;
            Grown.Clear();
            Removed.Clear();
            Netted.Clear();
            GoldenEaten.Clear();
            if (HarvestTurn == 1) Netted.AddRange(Board.NetStrongest(Level.harvestCount, Level.netHp));
            BossActed = false;
            if (Boss == BossMove.Towers) Board.GuardColumn(Bosses.TowerColumn(Turn, R.Columns));
        }

        /// <summary>The region boss's move (Bosses), or None on other levels.</summary>
        public BossMove Boss => Bosses.MoveFor(Level.id);
        /// <summary>The boss's move did something at the end of the last turn (a sound and a shake for the view).</summary>
        public bool BossActed { get; private set; }
        int HarvestTurn => Bosses.UsesNets(Level.id) ? Level.harvestTurn : 0;

        /// <summary>The region boss's move between turns, after the pieces made theirs; new pieces go in Grown.</summary>
        void BossTurn()
        {
            BossActed = false;
            switch (Boss)
            {
                case BossMove.Cart:
                    BossActed = Board.SlideLowestRow(Turn % 2 == 0 ? 1 : -1).Count > 0;
                    break;
                case BossMove.Rocks:
                    if (Turn % 2 == 0)
                    {
                        var rock = Board.DropBossRock();
                        if (rock != null) { Grown.Add(rock); BossActed = true; }
                    }
                    break;
                case BossMove.Towers:
                    Board.GuardColumn(Bosses.TowerColumn(Turn, R.Columns));
                    BossActed = true;
                    break;
                case BossMove.Spring:
                    if (Turn % 3 == 0)
                    {
                        var sprouts = Board.SpringSprouts(3, 2);
                        Grown.AddRange(sprouts);
                        BossActed = sprouts.Count > 0;
                    }
                    break;
            }
        }

        public Vec2 LaunchPoint => new Vec2(LaunchX, R.LaunchY);

        public bool CanRecall => Phase == Phase.Flying && Sim.Time >= R.RecallAfter;

        /// <summary>Before a kick the kid can walk along the ground (Port Plan "Launch spot", our addition).</summary>
        public void WalkTo(double x)
        {
            if (Phase != Phase.Aim) return;
            LaunchX = Math.Max(R.MinLaunchX, Math.Min(R.MaxLaunchX, x));
        }

        public bool TryFire(Vec2 aimDir)
        {
            if (Phase != Phase.Aim) return false;
            Fold();
            Sim.Shoot(LaunchPoint, aimDir, Balls, Damage, Gear);
            Phase = Phase.Flying;
            Accumulator = 0;
            LastPraise = Praise.None;
            return true;
        }

        public void Recall()
        {
            if (Phase == Phase.Flying) Sim.Recall();
        }

        /// <summary>Advance by real seconds (already multiplied by the fast-forward factor). Steps stay fixed-size.</summary>
        public void Tick(double seconds)
        {
            if (Phase != Phase.Flying) return;
            Accumulator += Math.Max(0, Math.Min(seconds, 0.25));
            double dt = R.Dt;
            while (Accumulator >= dt && Phase == Phase.Flying)
            {
                Sim.Step();
                Accumulator -= dt;
                if (Sim.Done) EndTurn();
            }
        }

        /// <summary>Run the current shot to its end at once (the tester and the bot's look-ahead).</summary>
        public void RunToEnd(double recallAfter = double.MaxValue, int maxSteps = 240 * 120)
        {
            for (int k = 0; k < maxSteps && Phase == Phase.Flying; k++)
            {
                if (Sim.Time >= recallAfter) Sim.Recall();
                Sim.Step();
                Sim.Events.Clear();
                if (Sim.Done) EndTurn();
            }
        }

        /// <summary>The view calls this after reading Sim.Events each frame.</summary>
        public void ClearEvents() => Sim.Events.Clear();

        /// <summary>Move the sim's counters into the level totals (before a new shot or after an item).</summary>
        void Fold()
        {
            _brokenBefore += Sim.Breaks;
            _goldBefore += Sim.GoldBreaks;
            _scoreBefore += Sim.Score;
            _datesBefore += Sim.Dates;
            _hitsBefore += Sim.BlockHits;
            Balls += Sim.Pickups;
            _pickupsBefore += Sim.Pickups;
            Sim.ResetCounters();
        }

        void EndTurn()
        {
            Accumulator = 0;
            Sim.BurnEmbers();                                       // كورة الجمر marks burn before the goal check
            Sim.ApplyHenna();                                       // نقش الحناء rows too
            int shotBreaks = Sim.Breaks, shotHits = Sim.BlockHits;
            Fold();
            Grown.Clear();
            Removed.Clear();
            Netted.Clear();
            GoldenEaten.Clear();
            if (GoalMet())
            {
                LastPraise = Scoring.PraiseFor(shotBreaks, shotHits, ClearedBoard);
                Win();
                TurnEnded?.Invoke();
                return;
            }
            LastPraise = Scoring.PraiseFor(shotBreaks, shotHits, false);
            if (!double.IsNaN(Sim.FirstLandX)) LaunchX = Sim.FirstLandX;

            // between turns, always in this order so replays match
            Removed.AddRange(Board.RemoveUsedPickups());           // coffee cups and pinwheels touched this turn
            if (HoldingRows)
            {
                HoldingRows = false;                               // فزعة: the neighbours hold the fronds up for one turn
            }
            else
            {
                Board.ShiftDown();                                 // every piece comes down a row
                Board.DropRocks();                                 // rocks fall one more
                if (Level.endless) Grown.AddRange(Endless.AddRow(Board, Turn + 1));   // «بلا نهاية»: a new row at the top
            }
            Board.SwingBaskets();                                  // baskets swing sideways
            Grown.AddRange(Board.GrowOffshoots());                 // offshoots grow a small block
            Removed.AddRange(Board.RemovePickupsAtGoat());         // the goat eats pickups harmlessly
            Board.RaiseShields();                                  // lizards guard again
            Turn++;
            BossTurn();                                            // the region boss's own move (Bosses)
            if (HarvestTurn > 1 && Turn == HarvestTurn)
                Netted.AddRange(Board.NetStrongest(Level.harvestCount, Level.netHp));
            // the golden goat: the first time dates reach her she eats them (gone, not broken: no score, no dates)
            if (Board.GoatEats && GoldenGoat)
            {
                GoldenGoat = false;
                GoldenEaten.AddRange(Board.EatAtGoat());
            }
            RowsMoved?.Invoke();

            if (Board.GoatEats) Phase = Phase.Lost;
            else if (Level.endless) Phase = Phase.Aim;             // «بلا نهاية» only ends when the goat eats
            else if (Board.AliveCount == 0) Win();                 // she ate the last dates on the board
            else if (Level.goal == GoalType.SurviveTurns && Turn > Level.goalCount) Win();
            else Phase = Phase.Aim;
            TurnEnded?.Invoke();
        }

        /// <summary>
        /// The goal is already met mid-kick (the last block just broke, or the last one the goal needed): the turn will
        /// end in a win once the balls land. The view uses it for the slow-motion finish. Surviving turns never counts here.
        /// </summary>
        public bool GoalReachedNow
        {
            get
            {
                if (Level.endless) return false;
                if (Board.AliveCount == 0) return true;
                switch (Level.goal)
                {
                    case GoalType.BreakCount: return Broken >= Level.goalCount;
                    case GoalType.CollectGold: return GoldBroken >= Level.goalCount;
                    default: return false;
                }
            }
        }

        void Win()
        {
            Phase = Phase.Won;
            ClearedBoard = Board.AliveCount == 0;
            FinalScore = Score + Scoring.WinBonus(R, Turn, ClearedBoard);
            Stars = Scoring.Stars(FinalScore, Level.twoStars, Level.threeStars);
        }

        bool GoalMet()
        {
            if (Level.endless) return false;                       // a cleared board just waits for the next row
            if (Board.AliveCount == 0) { ClearedBoard = true; return true; }   // clearing the board always ends the level
            switch (Level.goal)
            {
                case GoalType.BreakCount: return _brokenBefore >= Level.goalCount;
                case GoalType.CollectGold: return _goldBefore >= Level.goalCount;
                default: return false;
            }
        }

        // ------------------------------------------------------------------ items (used while aiming)

        /// <summary>The blocks an item broke or moved, for the view to animate.</summary>
        public readonly List<Block> ItemTargets = new List<Block>();

        bool AfterItem()
        {
            Fold();
            if (GoalMet()) { Win(); TurnEnded?.Invoke(); }
            return true;
        }

        /// <summary>النعال الطاير: break one block you tap.</summary>
        public bool UseSlipper(int blockId)
        {
            ItemTargets.Clear();
            if (Phase != Phase.Aim) return false;
            Block b = Board.Find(blockId);
            if (b == null || !b.Alive || !b.Solid || b.Row < 0) return false;
            ItemTargets.Add(b);
            Sim.Smash(b);
            return AfterItem();
        }

        /// <summary>الحبحبة: splat the 3 x 3 cells around a tapped cell, whatever the numbers.</summary>
        public bool UseWatermelon(int row, int col)
        {
            ItemTargets.Clear();
            if (Phase != Phase.Aim || row < 0 || row >= R.GoatRow || col < 0 || col >= R.Columns) return false;
            ItemTargets.AddRange(Board.SolidAround(row, col, 1));
            foreach (var b in ItemTargets) Sim.Smash(b);
            return AfterItem();
        }

        /// <summary>فزعة: no rows come down at the end of this turn.</summary>
        public bool UseFaz3a()
        {
            ItemTargets.Clear();
            if (Phase != Phase.Aim || HoldingRows) return false;
            HoldingRows = true;
            return true;
        }

        /// <summary>هزّ النخلة: the smallest numbers go to the rows nearest the kid, and every piece goes up a row (Board.Shuffle).</summary>
        public bool UseShake()
        {
            ItemTargets.Clear();
            if (Phase != Phase.Aim) return false;
            ItemTargets.AddRange(Board.Shuffle());
            return true;
        }

        public bool UseItem(Item item, int blockId = -1, int row = -1, int col = -1)
        {
            switch (item)
            {
                case Item.Slipper: return UseSlipper(blockId);
                case Item.Watermelon: return UseWatermelon(row, col);
                case Item.Faz3a: return UseFaz3a();
                default: return UseShake();
            }
        }

        // ------------------------------------------------------------------ the one save per level

        public bool CanRevive => Phase == Phase.Lost && !Revived;

        /// <summary>Coins earned in play push every block up two rows; once per level.</summary>
        public bool Revive()
        {
            if (!CanRevive) return false;
            Revived = true;
            Board.PushUp(R.ReviveRows);
            Phase = Phase.Aim;
            RowsMoved?.Invoke();
            return true;
        }

        /// <summary>Progress toward the goal as (done, needed), for the HUD.</summary>
        public (int done, int needed) GoalProgress
        {
            get
            {
                switch (Level.goal)
                {
                    case GoalType.BreakCount: return (Math.Min(Broken, Level.goalCount), Level.goalCount);
                    case GoalType.CollectGold: return (Math.Min(GoldBroken, Level.goalCount), Level.goalCount);
                    case GoalType.SurviveTurns: return (Math.Min(Turn - 1, Level.goalCount), Level.goalCount);
                    default: return (Broken, Broken + Board.AliveCount);
                }
            }
        }

        /// <summary>0..1 toward the goal, for the star bar.</summary>
        public double GoalFraction
        {
            get
            {
                var (done, needed) = GoalProgress;
                return needed <= 0 ? 1 : Math.Min(1.0, (double)done / needed);
            }
        }
    }
}
