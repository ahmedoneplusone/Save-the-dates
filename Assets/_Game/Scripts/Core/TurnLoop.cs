using System;

namespace Alhaq.Core
{
    public enum Phase { Aim, Flying, Won, Lost }

    /// <summary>
    /// One turn: aim, kick a stream of balls, let them bounce, then every block moves down a row.
    /// The goal is checked before the rows move, so breaking the last block always wins.
    /// Pure logic; the view drives it with Tick(seconds) and reads its state.
    /// </summary>
    public sealed class TurnLoop
    {
        public readonly GameRules R;
        public readonly LevelData Level;
        public Board Board { get; private set; }
        public BallSim Sim { get; private set; }
        public Phase Phase { get; private set; }
        public int Turn { get; private set; }
        public int Balls { get; private set; }
        public double LaunchX { get; private set; }
        int _brokenBefore;
        public int Broken => _brokenBefore + (Phase == Phase.Flying ? Sim.Breaks : 0);

        /// <summary>Seconds of simulation waiting to be stepped; Accumulator / Dt is the render interpolation factor.</summary>
        public double Accumulator { get; private set; }

        public event Action TurnEnded;
        public event Action RowsMoved;

        public TurnLoop(GameRules rules, LevelData level)
        {
            R = rules;
            Level = level;
            Restart();
        }

        public void Restart()
        {
            Board = Level.BuildBoard(R);
            Sim = new BallSim(R, Board);
            Phase = Phase.Aim;
            Turn = 1;
            Balls = Level.balls;
            LaunchX = Math.Max(R.MinLaunchX, Math.Min(R.MaxLaunchX, Level.launchX));
            _brokenBefore = 0;
            Accumulator = 0;
        }

        public Vec2 LaunchPoint => new Vec2(LaunchX, R.LaunchY);

        public bool CanRecall => Phase == Phase.Flying && Sim.Time >= R.RecallAfter;

        public bool TryFire(Vec2 aimDir)
        {
            if (Phase != Phase.Aim) return false;
            Sim.Shoot(LaunchPoint, aimDir, Balls);
            Phase = Phase.Flying;
            Accumulator = 0;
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

        /// <summary>The view calls this after reading Sim.Events each frame.</summary>
        public void ClearEvents() => Sim.Events.Clear();

        void EndTurn()
        {
            Accumulator = 0;
            _brokenBefore += Sim.Breaks;
            if (GoalMet())
            {
                Phase = Phase.Won;
                TurnEnded?.Invoke();
                return;
            }
            if (!double.IsNaN(Sim.FirstLandX)) LaunchX = Sim.FirstLandX;
            Board.ShiftDown();
            Turn++;
            RowsMoved?.Invoke();
            Phase = Board.GoatEats ? Phase.Lost : Phase.Aim;
            TurnEnded?.Invoke();
        }

        bool GoalMet()
        {
            switch (Level.goal)
            {
                case GoalType.BreakCount: return _brokenBefore >= Level.goalCount;
                default: return Board.AliveCount == 0;
            }
        }
    }
}
