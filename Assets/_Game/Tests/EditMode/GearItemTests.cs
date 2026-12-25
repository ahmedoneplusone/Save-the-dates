using System;
using System.Collections.Generic;
using System.IO;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Gear, boosts, items, the one save, praise, level files, the bot, and every generated level.</summary>
    public class GearItemTests
    {
        static readonly GameRules R = new GameRules();

        static LevelData Level(int id, int balls, params CellData[] cells)
        {
            var L = new LevelData { id = id, balls = balls, launchX = R.ColX(3) + R.CellSize / 2, goal = GoalType.ClearBoard, twoStars = 1000, threeStars = 2000 };
            L.cells.AddRange(cells);
            return L;
        }

        static List<SimEvent> Shoot(TurnLoop loop, double angleDeg)
        {
            var events = new List<SimEvent>();
            Assert.IsTrue(loop.TryFire(Vec2.FromAngleDeg(angleDeg)));
            int guard = 240 * 120;
            while (loop.Phase == Phase.Flying && guard-- > 0)
            {
                loop.Tick(R.Dt);
                events.AddRange(loop.Sim.Events);
                loop.ClearEvents();
            }
            Assert.AreNotEqual(Phase.Flying, loop.Phase, "the turn must end");
            return events;
        }

        [Test]
        public void GearDamageAndBoosts()
        {
            var L = Level(30, 5, new CellData(2, 3, BlockShape.Square, 50));
            Assert.AreEqual(1, new TurnLoop(R, L, Gear.Pebbles).Damage);
            Assert.AreEqual(1, new TurnLoop(R, L, Gear.Football).Damage, "every hit takes 1, so a number is the hits it needs");
            var boosted = new TurnLoop(R, L, new PlayOptions(Gear.Football, new BoostSet(true, true, true)));
            Assert.AreEqual(2, boosted.Damage, "golden boots double whatever the gear takes off");
            Assert.AreEqual(8, boosted.Balls, "the sack adds 3 balls");
            Assert.AreEqual(1, boosted.GuideBounces, "sunglasses show the second bounce");
            Assert.AreEqual(Gear.Pebbles, new TurnLoop(R, Level(2, 5)).Gear, "levels 1–3 use the نبّاطة");
        }

        [Test]
        public void TwinSplitsOnceOnItsFirstBlockHit()
        {
            var loop = new TurnLoop(R, Level(30, 1, new CellData(3, 3, BlockShape.Square, 60)), Gear.Twin);
            var ev = Shoot(loop, -90);
            Assert.AreEqual(1, ev.FindAll(e => e.Type == SimEventType.Split).Count);
            Assert.AreEqual(2, loop.Sim.Count);
            Assert.AreEqual(1, loop.Balls, "the twin does not add a ball for the next turn");
        }

        [Test]
        public void RocketGoesThroughTheFirstBlockOnly()
        {
            var loop = new TurnLoop(R, Level(80, 1, new CellData(5, 3, BlockShape.Square, 10), new CellData(2, 3, BlockShape.Square, 10)), Gear.Rocket);
            var ev = Shoot(loop, -90);
            var blockEvents = ev.FindAll(e => e.BlockId >= 0 && (e.Type == SimEventType.Hit || e.Type == SimEventType.Pierce || e.Type == SimEventType.Bounce || e.Type == SimEventType.Break));
            Assert.AreEqual(SimEventType.Hit, blockEvents[0].Type);
            Assert.AreEqual(SimEventType.Pierce, blockEvents[1].Type);
            Assert.AreEqual(blockEvents[0].BlockId, blockEvents[1].BlockId);
            Assert.AreNotEqual(blockEvents[1].BlockId, blockEvents[2].BlockId, "the next contact is the block behind");
            Assert.AreEqual(1, ev.FindAll(e => e.Type == SimEventType.Pierce).Count);
        }

        [Test]
        public void EmberBurnsEveryTouchedBlockOnceAtTheEndOfTheTurn()
        {
            var loop = new TurnLoop(R, Level(60, 1, new CellData(3, 3, BlockShape.Square, 40)), Gear.Ember);
            var ev = Shoot(loop, -90);
            var burns = ev.FindAll(e => e.Type == SimEventType.Burn);
            Assert.AreEqual(1, burns.Count);
            Assert.AreEqual(-1, burns[0].Ball);
            int hits = ev.FindAll(e => e.Type == SimEventType.Hit).Count;
            var blk = loop.Board.Blocks[0];
            Assert.AreEqual(40 - hits - R.EmberBurn, blk.Hp);
        }

        [Test]
        public void SlipperAndWatermelonBreakWhateverTheNumbers()
        {
            var L = Level(30, 3,
                new CellData(2, 1, BlockShape.Square, 99), new CellData(3, 2, BlockShape.Circle, 99), new CellData(4, 3, BlockShape.Square, 99),
                new CellData(3, 3, BlockShape.Square, 99), new CellData(6, 6, BlockShape.Square, 5));
            var loop = new TurnLoop(R, L);
            int target = loop.Board.At(6, 6).Id;
            Assert.IsTrue(loop.UseSlipper(target));
            Assert.IsFalse(loop.Board.Find(target).Alive);
            Assert.AreEqual(1, loop.Broken);
            Assert.IsTrue(loop.UseWatermelon(3, 2));
            Assert.AreEqual(5, loop.Broken, "2,1 3,2 3,3 4,3 are inside the 3 x 3 around 3,2");
            Assert.AreEqual(Phase.Won, loop.Phase, "items that clear the board win the level");
        }

        [Test]
        public void Faz3aHoldsTheRowsForOneTurn()
        {
            var loop = new TurnLoop(R, Level(30, 1, new CellData(2, 0, BlockShape.Square, 99), new CellData(0, 6, BlockShape.Square, 99)));
            Assert.IsTrue(loop.UseFaz3a());
            Assert.IsFalse(loop.UseFaz3a(), "one فزعة at a time");
            Shoot(loop, -90);
            Assert.AreEqual(2, loop.Board.At(2, 0)?.Row ?? -1, "no rows came down");
            Shoot(loop, -90);
            Assert.IsNotNull(loop.Board.At(3, 0), "the next turn moves again");
        }

        [Test]
        public void ShakePutsSmallNumbersNearTheKidAndLiftsARow()
        {
            var L = Level(30, 1);
            for (int c = 0; c < 7; c++) L.cells.Add(new CellData(1 + c % 3, c, BlockShape.Square, 10 + c));
            var loop = new TurnLoop(R, L);
            var cells = new HashSet<(int, int)>();
            var numbers = new List<int>();
            foreach (var b in loop.Board.Blocks) { cells.Add((b.Row, b.Col)); numbers.Add(b.Hp); }
            Assert.IsTrue(loop.UseShake());
            var lifted = new HashSet<(int, int)>();
            var after = new List<int>();
            foreach (var b in loop.Board.Blocks) { lifted.Add((b.Row + 1, b.Col)); after.Add(b.Hp); }
            Assert.IsTrue(cells.SetEquals(lifted), "the same cells, one row higher");
            numbers.Sort();
            after.Sort();
            CollectionAssert.AreEqual(numbers, after, "every number stays");
            // the smallest numbers went to the row nearest the kid (the highest row number), the biggest to the farthest
            int near = int.MinValue, far = int.MaxValue;
            foreach (var b in loop.Board.Blocks) { near = System.Math.Max(near, b.Row); far = System.Math.Min(far, b.Row); }
            int maxNear = int.MinValue, minFar = int.MaxValue;
            foreach (var b in loop.Board.Blocks)
            {
                if (b.Row == near) maxNear = System.Math.Max(maxNear, b.Hp);
                if (b.Row == far) minFar = System.Math.Min(minFar, b.Hp);
            }
            Assert.Less(maxNear, minFar, "every date in the nearest row is smaller than every date in the farthest");
            Assert.Greater(loop.ItemTargets.Count, 0);
        }

        [Test]
        public void OneSavePerLevel()
        {
            var loop = new TurnLoop(R, Level(30, 1, new CellData(9, 0, BlockShape.Square, 99)));
            loop.WalkTo(R.ColX(6) + R.CellSize / 2);
            Shoot(loop, -90);
            Assert.AreEqual(Phase.Lost, loop.Phase);
            Assert.IsTrue(loop.CanRevive);
            Assert.IsTrue(loop.Revive());
            Assert.AreEqual(Phase.Aim, loop.Phase);
            Assert.AreEqual(8, loop.Board.Blocks[0].Row, "every block goes back up two rows");
            Shoot(loop, -90);
            Shoot(loop, -90);
            Assert.AreEqual(Phase.Lost, loop.Phase);
            Assert.IsFalse(loop.CanRevive);
        }

        [Test]
        public void PraiseNamesTheShot()
        {
            Assert.AreEqual(Praise.None, Scoring.PraiseFor(2, 10, false));
            Assert.AreEqual(Praise.Good, Scoring.PraiseFor(3, 10, false));
            Assert.AreEqual(Praise.Legend, Scoring.PraiseFor(5, 10, false));
            Assert.AreEqual(Praise.Hero, Scoring.PraiseFor(8, 10, false));
            Assert.AreEqual(Praise.Bounces, Scoring.PraiseFor(0, 40, false));
            Assert.AreEqual(Praise.Hero, Scoring.PraiseFor(0, 0, true));
            Assert.AreEqual("ممتاز!", Scoring.PraiseText(Praise.Good));
            Assert.AreEqual(3, Scoring.Stars(5000, 3000, 4000));
            Assert.AreEqual(2, Scoring.Stars(3500, 3000, 4000));
            Assert.AreEqual(1, Scoring.Stars(10, 3000, 4000));
        }

        static IEnumerable<LevelData> Samples() => SampleLevels.All();

        [TestCaseSource(nameof(Samples))]
        public void LevelFilesRoundTrip(LevelData L)
        {
            var back = LevelFile.FromJson(LevelFile.ToJson(L));
            Assert.AreEqual(L.id, back.id);
            Assert.AreEqual(L.balls, back.balls);
            Assert.AreEqual(L.goal, back.goal);
            Assert.AreEqual(L.goalCount, back.goalCount);
            Assert.AreEqual(L.harvestTurn, back.harvestTurn);
            Assert.AreEqual(L.seed, back.seed);
            Assert.AreEqual(L.launchX, back.launchX, 1e-9);
            Assert.AreEqual(L.cells.Count, back.cells.Count);
            // a basket's swing direction: 0 and +1 both mean right; other pieces ignore it
            string Key(CellData c) => $"{c.row},{c.col},{c.shape},{c.hp},{c.gold},{c.kind},{(c.kind == PieceKind.Basket ? (c.dir < 0 ? -1 : 1) : 0)}";
            var a = new List<string>(); foreach (var c in L.cells) a.Add(Key(c));
            var b = new List<string>(); foreach (var c in back.cells) b.Add(Key(c));
            a.Sort(); b.Sort();
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void TheTesterIsRepeatable()
        {
            var L = SampleLevels.Village();
            var a = Tester.Run(L, 4, 7, BotProfile.Fast, null, 30, false);
            var b = Tester.Run(L, 4, 7, BotProfile.Fast, null, 30, false);
            Assert.AreEqual(a.Wins, b.Wins);
            CollectionAssert.AreEqual(a.WinScores, b.WinScores);
        }

        /// <summary>Every shipped level file: it parses, follows the level rules and has star thresholds.</summary>
        [Test]
        public void EveryShippedLevelFollowsTheRules()
        {
            string dir = FindLevels();
            if (dir == null) Assert.Ignore("no level folder found");
            var files = Directory.GetFiles(dir, "level_*.json");
            Assert.Greater(files.Length, 0);
            foreach (var f in files)
            {
                var L = LevelFile.FromJson(File.ReadAllText(f));
                string name = Path.GetFileNameWithoutExtension(f);
                Assert.AreEqual("level_" + L.id.ToString("000"), name, "file name matches the id");
                Assert.Greater(L.twoStars, 0, name);
                Assert.GreaterOrEqual(L.threeStars, L.twoStars, name);
                Assert.Greater(L.balls, 0, name);
                var seen = new HashSet<(int, int)>();
                int dates = 0, gold = 0, honey = 0;
                foreach (var c in L.cells)
                {
                    Assert.IsTrue(c.col >= 0 && c.col < R.Columns, name);
                    Assert.IsTrue(seen.Add((c.row, c.col)), name + ": shared cell");
                    if (c.kind < PieceKind.Football) Assert.Less(c.row, R.GoatRow - 1, name + ": block too close to the goat");
                    if (c.kind == PieceKind.Honeycomb) honey++;
                }
                Assert.LessOrEqual(honey, 2, name);
                var board = L.BuildBoard(R);
                foreach (var b in board.Blocks) { if (!b.Solid) continue; dates++; if (b.Gold) gold++; if (b.Kind == PieceKind.Door) Assert.GreaterOrEqual(b.Link, 0); }
                if (L.goal == GoalType.BreakCount) Assert.LessOrEqual(L.goalCount, dates, name);
                if (L.goal == GoalType.CollectGold) Assert.LessOrEqual(L.goalCount, gold, name);
                Assert.AreEqual(L.id % 25 == 0, L.boss, name + ": boss flag");     // the files are numbered 25 to a world (Chapters.Source)
            }
        }

        static string FindLevels()
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory());
            for (int i = 0; i < 8 && d != null; i++, d = d.Parent)
            {
                string p = Path.Combine(d.FullName, "Assets", "_Game", "Resources", "Levels");
                if (Directory.Exists(p)) return p;
            }
            return null;
        }
    }
}
