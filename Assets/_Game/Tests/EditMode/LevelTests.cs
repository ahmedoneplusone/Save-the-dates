using System;
using System.Collections.Generic;
using System.Text;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Level rules from the Port Plan, checked on every sample level, plus a full replay of each one.</summary>
    public class LevelTests
    {
        static IEnumerable<LevelData> Samples() => SampleLevels.All();

        [TestCaseSource(nameof(Samples))]
        public void NoDateBlockStartsNextToTheGoat(LevelData level)
        {
            var r = new GameRules();
            foreach (var c in level.cells)
            {
                if (c.kind >= PieceKind.Football) continue;
                Assert.Less(c.row, r.GoatRow - 1, $"{level.name}: a block at row {c.row} could lose the level on turn 1");
            }
        }

        [TestCaseSource(nameof(Samples))]
        public void CellsAreInsideTheBoardAndNeverShared(LevelData level)
        {
            var r = new GameRules();
            var seen = new HashSet<(int, int)>();
            foreach (var c in level.cells)
            {
                Assert.IsTrue(c.col >= 0 && c.col < r.Columns, $"{level.name}: column {c.col}");
                Assert.IsTrue(seen.Add((c.row, c.col)), $"{level.name}: two pieces in cell {c.row},{c.col}");
                if (c.kind < PieceKind.Football) Assert.Greater(c.hp, 0, $"{level.name}: block {c.row},{c.col} needs a number");
            }
        }

        [TestCaseSource(nameof(Samples))]
        public void DoorsComeInPairsAndHoneycombsStayRare(LevelData level)
        {
            var board = level.BuildBoard(new GameRules());
            int honey = 0;
            foreach (var b in board.Blocks)
            {
                if (b.Kind == PieceKind.Door) Assert.GreaterOrEqual(b.Link, 0, $"{level.name}: door {b.Row},{b.Col} has no partner");
                if (b.Kind == PieceKind.Honeycomb) honey++;
            }
            Assert.LessOrEqual(honey, 2, "at most 2 honeycombs per level (Piffle players disliked sticky spam)");
        }

        [TestCaseSource(nameof(Samples))]
        public void GoalsCanBeReached(LevelData level)
        {
            var board = level.BuildBoard(new GameRules());
            int dates = 0, gold = 0;
            foreach (var b in board.Blocks)
            {
                if (!b.Solid) continue;
                dates++;
                if (b.Gold) gold++;
            }
            if (level.goal == GoalType.BreakCount) Assert.LessOrEqual(level.goalCount, dates, level.name);
            if (level.goal == GoalType.CollectGold) Assert.LessOrEqual(level.goalCount, gold, level.name);
        }

        /// <summary>
        /// Plays each sample level for up to 10 turns with a fixed set of aims, twice, and compares a fingerprint of
        /// every event and the board after each turn. Also proves no ball ever ends up inside a solid piece.
        /// </summary>
        [TestCaseSource(nameof(Samples))]
        public void EverySampleReplaysExactly(LevelData level)
        {
            string a = Play(level), b = Play(level);
            Assert.AreEqual(a, b);
        }

        static readonly double[] Aims = { -62, -118, -84, -103, -71, -96, -125, -55, -90, -110 };

        static string Play(LevelData level)
        {
            var r = new GameRules();
            var loop = new TurnLoop(r, level);
            var log = new StringBuilder();
            for (int turn = 0; turn < Aims.Length && loop.Phase == Phase.Aim; turn++)
            {
                loop.TryFire(Vec2.FromAngleDeg(Aims[turn]));
                int guard = 240 * 90;
                while (loop.Phase == Phase.Flying && guard-- > 0)
                {
                    loop.Tick(r.Dt);
                    foreach (var e in loop.Sim.Events) log.Append(e.Type).Append(e.Time.ToString("R")).Append(e.BlockId).Append(e.HpAfter).Append(';');
                    CheckNoBallInside(loop);
                    loop.ClearEvents();
                }
                Assert.AreNotEqual(Phase.Flying, loop.Phase, $"{level.name}: turn {turn + 1} never ended");
                log.Append('|').Append(loop.Phase).Append(loop.Balls).Append(loop.LaunchX.ToString("R"));
                foreach (var b in loop.Board.Blocks) if (b.Alive) log.Append(b.Id).Append('@').Append(b.Row).Append(',').Append(b.Col).Append('=').Append(b.Hp).Append('/').Append(b.NetHp).Append(' ');
                log.Append('\n');
            }
            return log.ToString();
        }

        static void CheckNoBallInside(TurnLoop loop)
        {
            var sim = loop.Sim;
            for (int i = 0; i < sim.Count; i++)
            {
                var ball = sim.Ball(i);
                if (!ball.Launched || ball.Landed || ball.Recalled) continue;
                foreach (var blk in loop.Board.Blocks)
                {
                    if (!loop.Board.IsActive(blk) || !blk.Solid || blk.Id == ball.Ignore) continue;
                    Assert.IsFalse(blk.ContainsInflated(ball.Pos, 1e-6), $"{loop.Level.name}: ball {i} inside {blk.Kind} {blk.Id} at {ball.Pos}");
                }
            }
        }
    }
}
