using System;
using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Rules of the ball code, checked without the engine (Window > General > Test Runner > EditMode).</summary>
    public class BallSimTests
    {
        static GameRules Rules() => new GameRules();

        static List<SimEvent> RunShot(Board board, Vec2 start, double angleDeg, int balls, GameRules r, double maxSeconds = 30)
        {
            var sim = new BallSim(r, board);
            sim.Shoot(start, Vec2.FromAngleDeg(angleDeg), balls);
            var all = new List<SimEvent>();
            int guard = (int)(maxSeconds * r.StepHz);
            while (!sim.Done && guard-- > 0)
            {
                sim.Step();
                all.AddRange(sim.Events);
                sim.Events.Clear();
            }
            Assert.IsTrue(sim.Done, "every ball should land");
            return all;
        }

        [Test]
        public void SameShotGivesSameEvents()
        {
            var r = Rules();
            var a = RunShot(SampleLevels.Concept().BuildBoard(r), new Vec2(213.6, r.LaunchY), 250, 9, r);
            var b = RunShot(SampleLevels.Concept().BuildBoard(r), new Vec2(213.6, r.LaunchY), 250, 9, r);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Type, b[i].Type);
                Assert.AreEqual(a[i].Time, b[i].Time);
                Assert.AreEqual(a[i].Pos, b[i].Pos);
                Assert.AreEqual(a[i].BlockId, b[i].BlockId);
            }
        }

        [Test]
        public void BallNeverEntersABlock()
        {
            var r = Rules();
            for (int ang = 192; ang <= 348; ang += 6)
            {
                var board = SampleLevels.Concept().BuildBoard(r);
                var sim = new BallSim(r, board);
                sim.Shoot(new Vec2(195, r.LaunchY), Vec2.FromAngleDeg(ang), 3);
                int guard = 40 * 240;
                while (!sim.Done && guard-- > 0)
                {
                    sim.Step();
                    sim.Events.Clear();
                    for (int i = 0; i < sim.Count; i++)
                    {
                        var ball = sim.Ball(i);
                        if (!ball.Launched || ball.Landed || ball.Recalled) continue;
                        foreach (var blk in board.Blocks)
                        {
                            if (!board.IsActive(blk)) continue;
                            Assert.IsFalse(blk.ContainsInflated(ball.Pos, 1e-6), $"angle {ang}: ball {i} inside block {blk.Id} at {ball.Pos}");
                        }
                        Assert.GreaterOrEqual(ball.Pos.X, r.WallLeft + r.BallRadius - 1e-6);
                        Assert.LessOrEqual(ball.Pos.X, r.WallRight - r.BallRadius + 1e-6);
                        Assert.GreaterOrEqual(ball.Pos.Y, r.Ceiling + r.BallRadius - 1e-6);
                    }
                }
                Assert.IsTrue(sim.Done, $"angle {ang}: balls should land");
            }
        }

        [Test]
        public void StraightUpIntoASquareComesStraightBack()
        {
            var r = Rules();
            var board = new Board(r);
            var blk = board.Add(3, 3, BlockShape.Square, 5);
            var events = RunShot(board, new Vec2(blk.Centre.X, r.LaunchY), -90, 1, r);
            var hit = events.Find(e => e.Type == SimEventType.Hit);
            Assert.AreEqual(blk.Id, hit.BlockId);
            Assert.AreEqual(0, hit.Dir.X, 1e-9);
            Assert.AreEqual(1, hit.Dir.Y, 1e-9);
            Assert.AreEqual(4, blk.Hp);
        }

        [Test]
        public void WallsAndCeilingMirrorTheBall()
        {
            var r = Rules();
            var events = RunShot(new Board(r), new Vec2(195, r.LaunchY), -135, 1, r);
            var wall = events.Find(e => e.Type == SimEventType.Bounce && e.Kind == ContactKind.Wall);
            Assert.AreEqual(r.WallLeft + r.BallRadius, wall.Pos.X, 1e-9);
            Assert.Greater(wall.Dir.X, 0);
            var ceil = events.Find(e => e.Type == SimEventType.Bounce && e.Kind == ContactKind.Ceiling);
            Assert.AreEqual(r.Ceiling + r.BallRadius, ceil.Pos.Y, 1e-9);
            Assert.Greater(ceil.Dir.Y, 0);
        }

        [Test]
        public void SpeedStaysConstant()
        {
            var r = Rules();
            var board = SampleLevels.Concept().BuildBoard(r);
            var sim = new BallSim(r, board);
            sim.Shoot(new Vec2(213.6, r.LaunchY), Vec2.FromAngleDeg(250), 1);
            for (int k = 0; k < 600 && !sim.Done; k++)
            {
                sim.Step();
                var b = sim.Ball(0);
                Assert.AreEqual(1.0, b.Dir.Length, 1e-9);
            }
        }

        [Test]
        public void NoShotStartsFlat()
        {
            var r = Rules();
            Vec2 d = BallSim.ClampAim(new Vec2(1, 0.2), r);
            Assert.AreEqual(-r.MinLaunchAngleDeg, d.AngleDeg, 1e-9);
            Vec2 e = BallSim.ClampAim(new Vec2(-1, 0), r);
            Assert.AreEqual(-(180 - r.MinLaunchAngleDeg), e.AngleDeg, 1e-9);
        }

        [Test]
        public void AntiLoopTiltsNearlyFlatPathsDown()
        {
            var r = Rules();
            var events = RunShot(SampleLevels.Concept().BuildBoard(r), new Vec2(30, r.LaunchY), -82, 3, r);
            double minSin = Math.Sin(r.AntiLoopDeg * Math.PI / 180) - 1e-9;
            foreach (var e in events)
                if (e.Type == SimEventType.Bounce) Assert.GreaterOrEqual(Math.Abs(e.Dir.Y), minSin);
        }

        [Test]
        public void StreamLeavesEveryGap()
        {
            var r = Rules();
            var events = RunShot(new Board(r), new Vec2(195, r.LaunchY), -70, 5, r);
            var launches = events.FindAll(e => e.Type == SimEventType.Launch);
            Assert.AreEqual(5, launches.Count);
            for (int i = 0; i < 5; i++) Assert.AreEqual(i * r.StreamGap, launches[i].Time, 1e-9);
        }

        [Test]
        public void RecallDropsBallsAndKeepsDamage()
        {
            var r = Rules();
            var board = SampleLevels.Concept().BuildBoard(r);
            int hpBefore = 0, hpAfter = 0;
            foreach (var b in board.Blocks) hpBefore += b.Hp;
            var sim = new BallSim(r, board);
            sim.Shoot(new Vec2(213.6, r.LaunchY), Vec2.FromAngleDeg(250), 9);
            for (int k = 0; k < 240; k++) sim.Step();
            sim.Recall();
            for (int k = 0; k < 240 * 5 && !sim.Done; k++) sim.Step();
            Assert.IsTrue(sim.Done);
            foreach (var b in board.Blocks) hpAfter += Math.Max(0, b.Hp);
            Assert.Less(hpAfter, hpBefore);
        }

        [Test]
        public void GoatEatsWhenARowReachesIt()
        {
            var r = Rules();
            var level = new LevelData { balls = 1, launchX = 195 };
            level.cells.Add(new CellData(r.GoatRow - 1, 6, BlockShape.Square, 99));
            var loop = new TurnLoop(r, level);
            loop.TryFire(Vec2.FromAngleDeg(-100));            // up and to the left, away from the block
            for (int k = 0; k < 240 * 30 && loop.Phase == Phase.Flying; k++) loop.Tick(r.Dt);
            Assert.AreEqual(Phase.Lost, loop.Phase);
        }

        [Test]
        public void BreakingTheLastBlockWinsBeforeRowsMove()
        {
            var r = Rules();
            var level = new LevelData { balls = 3, launchX = 195 };
            var cell = new CellData(r.GoatRow - 1, 3, BlockShape.Square, 1);
            level.cells.Add(cell);
            var loop = new TurnLoop(r, level);
            double cx = r.ColX(3) + 23;
            loop.TryFire(new Vec2(cx - 195, -60));
            for (int k = 0; k < 240 * 30 && loop.Phase == Phase.Flying; k++) loop.Tick(r.Dt);
            Assert.AreEqual(Phase.Won, loop.Phase);
        }

        [Test]
        public void NextShotStartsWhereTheFirstBallLanded()
        {
            var r = Rules();
            var level = new LevelData { balls = 2, launchX = 195 };
            level.cells.Add(new CellData(-5, 0, BlockShape.Square, 5));   // keeps the level going
            var loop = new TurnLoop(r, level);
            loop.TryFire(Vec2.FromAngleDeg(-60));
            for (int k = 0; k < 240 * 30 && loop.Phase == Phase.Flying; k++) loop.Tick(r.Dt);
            Assert.AreEqual(Phase.Aim, loop.Phase);
            Assert.AreNotEqual(195, loop.LaunchX);
            Assert.GreaterOrEqual(loop.LaunchX, r.MinLaunchX);
            Assert.LessOrEqual(loop.LaunchX, r.MaxLaunchX);
        }

        [Test]
        public void GuideEndsAtTheFirstContact()
        {
            var r = Rules();
            var board = new Board(r);
            var blk = board.Add(2, 3, BlockShape.Circle, 5);
            var sim = new BallSim(r, board);
            var pts = sim.TraceGuide(new Vec2(blk.Centre.X, r.LaunchY), new Vec2(0, -1), 0);
            Assert.AreEqual(2, pts.Count);
            Assert.AreEqual(blk.Centre.Y + Block.CircleRadius + r.BallRadius, pts[1].Y, 1e-9);
        }
    }
}
