using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>How well the automatic tester's bot plays (Port Plan "Automatic tester": tries aims per turn, keeps the best).</summary>
    public sealed class BotProfile
    {
        public int Candidates = 22;        // aims tried across the sky each turn
        public int Refine = 4;             // extra aims around the best one
        public double AimNoiseDeg = 1.5;   // a finger is never exact
        public double TakeBest = 0.6;      // chance of firing the best aim; otherwise one of the next best
        public int TopK = 4;
        public double RecallAfter = 8;     // the bot taps recall on long turns, like players do

        /// <summary>The profile the levels are tuned with: a decent, not perfect, player.</summary>
        public static BotProfile Player => new BotProfile();

        /// <summary>A sharper bot for quick checks.</summary>
        public static BotProfile Sharp => new BotProfile { AimNoiseDeg = 0.3, TakeBest = 1.0 };

        /// <summary>A cheaper profile for the first passes of tuning.</summary>
        public static BotProfile Fast => new BotProfile { Candidates = 14, Refine = 2 };

        /// <summary>
        /// A casual player for the star lines: fewer aims looked at, a less steady finger, often not the best shot.
        /// Players reported 3 stars felt out of reach when the lines came from the sharp tuning bot.
        /// </summary>
        public static BotProfile Casual => new BotProfile { Candidates = 9, Refine = 0, AimNoiseDeg = 5, TakeBest = 0.4, TopK = 5 };
    }

    /// <summary>
    /// Plays a level with the real ball code: each turn it tries a spread of aims on copies of the game,
    /// scores what each shot would do (including the rows coming down afterwards) and fires a good one.
    /// </summary>
    public sealed class Bot
    {
        readonly BotProfile _p;
        readonly SeededRandom _rng;
        readonly List<(double angle, double value)> _tried = new List<(double, double)>(40);

        public Bot(int seed, BotProfile profile = null)
        {
            _p = profile ?? BotProfile.Player;
            _rng = new SeededRandom(seed);
        }

        public Vec2 ChooseAim(TurnLoop loop)
        {
            _tried.Clear();
            const double lo = -171, hi = -9;
            double step = (hi - lo) / (_p.Candidates - 1);
            double jitter = _rng.Range(-step / 2, step / 2);
            for (int i = 0; i < _p.Candidates; i++)
            {
                double a = Math.Max(lo, Math.Min(hi, lo + i * step + jitter));
                _tried.Add((a, Evaluate(loop, a)));
            }
            _tried.Sort((x, y) => y.value.CompareTo(x.value));
            double best = _tried[0].angle;
            for (int k = 1; k <= _p.Refine; k++)
            {
                double a = best + (k % 2 == 1 ? 1 : -1) * step * 0.25 * ((k + 1) / 2);
                if (a < lo || a > hi) continue;
                _tried.Add((a, Evaluate(loop, a)));
            }
            _tried.Sort((x, y) => y.value.CompareTo(x.value));
            int pick = 0;
            if (_rng.NextDouble() > _p.TakeBest) pick = _rng.Range(1, Math.Min(_p.TopK, _tried.Count) - 1);
            if (pick >= _tried.Count) pick = 0;
            double chosen = _tried[pick].angle + _rng.Range(-_p.AimNoiseDeg, _p.AimNoiseDeg);
            return Vec2.FromAngleDeg(chosen);
        }

        /// <summary>What a shot at this angle would be worth: try it on a copy of the game, all the way to the next aim.</summary>
        double Evaluate(TurnLoop loop, double angleDeg)
        {
            var copy = loop.CloneForPlanning();
            copy.TryFire(Vec2.FromAngleDeg(angleDeg));
            copy.RunToEnd(_p.RecallAfter);
            return Value(loop, copy);
        }

        static double Value(TurnLoop before, TurnLoop after)
        {
            if (after.Phase == Phase.Won) return 1e7 + after.FinalScore;
            if (after.Phase == Phase.Lost) return -1e7 + (after.Score - before.Score);
            var r = after.R;
            double v = after.Score - before.Score;
            v += (after.Broken - before.Broken) * 120;
            v += (after.Balls - before.Balls) * 260;
            if (before.Level.goal == GoalType.CollectGold) v += (after.GoldBroken - before.GoldBroken) * 900;
            // the goat: blocks close to the bottom are a danger, and hp left in the lowest rows is a threat
            int low = after.Board.LowestRow;
            if (low >= r.GoatRow - 3) v -= (low - (r.GoatRow - 4)) * (low - (r.GoatRow - 4)) * 450;
            int hpScale = GearRules.ScoreWeight(after.Gear);     // numbers were halved from level 4: weigh them as before
            foreach (var b in after.Board.Blocks)
            {
                if (!b.Alive || !b.Solid || b.Row < r.GoatRow - 4) continue;
                v -= b.Hp * hpScale * (b.Row - (r.GoatRow - 5)) * 6;
            }
            return v;
        }
    }

    /// <summary>What the automatic tester found for one level.</summary>
    public sealed class TestReport
    {
        public int Plays, Wins;
        public double WinRate => Plays == 0 ? 0 : (double)Wins / Plays;
        public double AvgTurnsWon, AvgDates;
        public List<int> WinScores = new List<int>();
        public int TwoStars, ThreeStars;
        public override string ToString() => $"win {WinRate:P0} ({Wins}/{Plays}) turns {AvgTurnsWon:0.0} stars {TwoStars}/{ThreeStars} dates {AvgDates:0}";
    }

    /// <summary>
    /// The automatic tester (Port Plan "Level design"): a bot plays a level many times with the real ball code,
    /// at full speed and without drawing, and reports win rate, turns used and scores. Star thresholds come from
    /// its winning scores: 2 stars at the median, 3 stars at the top quarter.
    /// </summary>
    public static class Tester
    {
        public static TestReport Run(LevelData level, int plays, int seed = 1, BotProfile profile = null, GameRules rules = null, int maxTurns = 45, bool parallel = true)
        {
            rules = rules ?? new GameRules();
            profile = profile ?? BotProfile.Player;
            var results = new (bool won, int turns, int score, int dates)[plays];
            Action<int> one = i =>
            {
                var loop = new TurnLoop(rules, level, new PlayOptions(GearRules.ForLevel(level.id)));
                var bot = new Bot(seed * 7919 + i * 104729 + level.id, profile);
                while (loop.Phase == Phase.Aim && loop.Turn <= maxTurns)
                {
                    loop.TryFire(bot.ChooseAim(loop));
                    loop.RunToEnd(profile.RecallAfter);
                }
                results[i] = (loop.Phase == Phase.Won, loop.Turn, loop.Phase == Phase.Won ? loop.FinalScore : 0, loop.Dates);
            };
            if (parallel) System.Threading.Tasks.Parallel.For(0, plays, one);
            else for (int i = 0; i < plays; i++) one(i);

            var rep = new TestReport { Plays = plays };
            double turns = 0, dates = 0;
            foreach (var res in results)
            {
                dates += res.dates;
                if (!res.won) continue;
                rep.Wins++;
                turns += res.turns;
                rep.WinScores.Add(res.score);
            }
            rep.AvgTurnsWon = rep.Wins == 0 ? 0 : turns / rep.Wins;
            rep.AvgDates = dates / Math.Max(1, plays);
            rep.WinScores.Sort();
            if (rep.WinScores.Count > 0)
            {
                rep.TwoStars = Percentile(rep.WinScores, 0.5);
                rep.ThreeStars = Math.Max(rep.TwoStars + 1, Percentile(rep.WinScores, 0.75));
            }
            return rep;
        }

        /// <summary>
        /// The star lines players get (November 2026 recalibration): a casual bot plays the level; 3 stars at its 60th
        /// percentile winning score and 2 stars at its 25th, so a casual player earns 3 stars on a bit under half of
        /// their wins and 2 or more on about three quarters. Never harder than the sharp tester's lines (sharpTwo/Three);
        /// when the casual bot rarely wins, the lines sit just under the sharp median instead.
        /// </summary>
        public static (int two, int three) PlayerStars(LevelData level, int sharpTwo, int sharpThree, int plays = 120, int seed = 23)
        {
            var rep = Run(level, plays, seed, BotProfile.Casual);
            int two, three;
            if (rep.WinScores.Count >= 10)
            {
                three = Percentile(rep.WinScores, 0.60);
                two = Percentile(rep.WinScores, 0.25);
            }
            else
            {
                three = (int)Math.Round(sharpTwo * 0.994 / 10.0) * 10;
                two = (int)Math.Round(sharpTwo * 0.963 / 10.0) * 10;
            }
            three = Math.Min(three, sharpThree);
            two = Math.Max(1, Math.Min(Math.Min(two, sharpTwo), three - 100));
            if (three <= two) three = two + 100;
            return (two, three);
        }

        static int Percentile(List<int> sorted, double q)
        {
            double pos = q * (sorted.Count - 1);
            int i = (int)Math.Floor(pos);
            int j = Math.Min(sorted.Count - 1, i + 1);
            return (int)Math.Round(sorted[i] + (sorted[j] - sorted[i]) * (pos - i));
        }
    }
}
