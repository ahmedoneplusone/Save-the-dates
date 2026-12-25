using System;
using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>One replay test per special piece (Port Plan "Board pieces"), on the same ball code the game runs.</summary>
    public class PieceTests
    {
        static GameRules Rules() => new GameRules();
        static double ColCentre(GameRules r, int col) => r.ColX(col) + 23;

        /// <summary>Run one shot to the end and return every event.</summary>
        static List<SimEvent> Shot(Board board, double x, double angleDeg, int balls, int damage, GameRules r, double maxSeconds = 40)
        {
            var sim = new BallSim(r, board);
            sim.Shoot(new Vec2(x, r.LaunchY), Vec2.FromAngleDeg(angleDeg), balls, damage);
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

        static void PlayTurn(TurnLoop loop, Vec2 aim)
        {
            Assert.IsTrue(loop.TryFire(aim), "should be aiming");
            for (int k = 0; k < 240 * 60 && loop.Phase == Phase.Flying; k++)
            {
                loop.Tick(loop.R.Dt);
                loop.ClearEvents();
            }
            Assert.AreNotEqual(Phase.Flying, loop.Phase, "the turn should end");
        }

        static readonly Vec2 Up = new Vec2(0, -1);

        // ------------------------------------------------------------------ كورة, loose football

        [Test]
        public void LooseFootballAddsOneBallFromTheNextTurn()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 3, launchX = ColCentre(r, 3) };
            level.cells.Add(CellData.Piece(4, 3, PieceKind.Football));
            level.cells.Add(new CellData(0, 0, BlockShape.Square, 99));       // keeps the level going
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(4, loop.Balls, "three balls passed it, but it counts once");
            Assert.IsFalse(loop.Board.Blocks.Find(b => b.Kind == PieceKind.Football).Alive);
        }

        [Test]
        public void ABallThroughThePlusRingsEdgeTakesIt()
        {
            // the +1's gold ring is drawn 15.5 round the cell's centre and a ball is 9.45 across: a ball passing 20 off the
            // centre crosses the ring, so it takes it (at the old 14 it flew through without: the phone test of 1.6.1)
            var r = Rules();
            var board = new Board(r);
            var plus = board.Add(4, 3, PieceKind.Football, BlockShape.Square, 0);
            var events = Shot(board, ColCentre(r, 3) + 20, -90, 1, 1, r);
            Assert.AreEqual(1, events.FindAll(e => e.Type == SimEventType.Collect).Count);
            Assert.IsFalse(plus.Alive);
        }

        [Test]
        public void ABallClearOfThePlusRingLeavesIt()
        {
            var r = Rules();
            var board = new Board(r);
            var plus = board.Add(4, 3, PieceKind.Football, BlockShape.Square, 0);
            var events = Shot(board, ColCentre(r, 3) + 27, -90, 1, 1, r);
            Assert.AreEqual(0, events.FindAll(e => e.Type == SimEventType.Collect).Count);
            Assert.IsTrue(plus.Alive, "27 off the centre the ball stays clear of the ring");
        }

        // ------------------------------------------------------------------ فنجال قهوة, coffee cup

        [Test]
        public void CoffeeCupDoublesTheDamageOfBallsThroughIt()
        {
            var r = Rules();
            var board = new Board(r);
            board.Add(6, 3, PieceKind.Coffee, BlockShape.Square, 0);
            var target = board.Add(2, 3, BlockShape.Square, 20);
            var events = Shot(board, ColCentre(r, 3), -90, 1, 1, r);
            Assert.AreEqual(1, events.FindAll(e => e.Type == SimEventType.Collect).Count);
            Assert.AreEqual(18, events.Find(e => e.Type == SimEventType.Hit).HpAfter, "a pebble does 2 after the coffee");
            Assert.AreEqual(18, target.Hp);
        }

        [Test]
        public void CoffeeCupServesTheWholeStreamThenGoes()
        {
            var r = Rules();
            var level = new LevelData { id = 1, balls = 3, launchX = ColCentre(r, 3) };
            level.cells.Add(CellData.Piece(6, 3, PieceKind.Coffee));
            level.cells.Add(new CellData(2, 3, BlockShape.Square, 30));
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            var block = loop.Board.Blocks.Find(b => b.Kind == PieceKind.Date);
            Assert.AreEqual(30 - 3 * 2, block.Hp, "all three pebbles hit for 2");
            Assert.IsFalse(loop.Board.Blocks.Find(b => b.Kind == PieceKind.Coffee).Alive, "a used cup goes at the end of the turn");
        }

        // ------------------------------------------------------------------ باب نجدي, Najdi doors

        [Test]
        public void DoorSendsTheBallOutOfItsPartnerFlyingTheSameWay()
        {
            var r = Rules();
            var board = new Board(r);
            var a = board.Add(5, 3, PieceKind.Door, BlockShape.Square, 0);
            var b = board.Add(2, 0, PieceKind.Door, BlockShape.Square, 0);
            board.LinkDoors(a, b);
            var events = Shot(board, a.Centre.X, -90, 1, 2, r);
            var hops = events.FindAll(e => e.Type == SimEventType.Teleport);
            Assert.AreEqual(2, hops.Count, "up through A and out of B, then down through B and out of A");
            Assert.AreEqual(b.Centre.X, hops[0].To.X, 1e-9);
            Assert.AreEqual(b.Centre.Y - r.DoorRadius, hops[0].To.Y, 1e-9);
            Assert.AreEqual(-1, hops[0].Dir.Y, 1e-9);
            Assert.AreEqual(a.Centre.Y + r.DoorRadius, hops[1].To.Y, 1e-9);
            var land = events.Find(e => e.Type == SimEventType.Land);
            Assert.AreEqual(a.Centre.X, land.Pos.X, 1e-9);
        }

        // ------------------------------------------------------------------ فرّارة, pinwheel

        [Test]
        public void PinwheelSpinsReplayFromTheSeed()
        {
            var r = Rules();
            Vec2 SpinDir(int seed)
            {
                var board = new Board(r, seed);
                board.Add(5, 3, PieceKind.Pinwheel, BlockShape.Square, 0);
                var events = Shot(board, ColCentre(r, 3), -90, 1, 2, r);
                return events.Find(e => e.Type == SimEventType.Spin).Dir;
            }
            Vec2 first = SpinDir(7), again = SpinDir(7);
            Assert.AreEqual(first, again, "same seed, same spin");
            Assert.GreaterOrEqual(Math.Abs(first.Y), Math.Sin(15 * Math.PI / 180) - 1e-12, "never sent off nearly flat");
            bool anyDifferent = false;
            for (int s = 8; s < 14; s++) anyDifferent |= !SpinDir(s).Equals(first);
            Assert.IsTrue(anyDifferent, "other seeds spin other ways");
        }

        // ------------------------------------------------------------------ علبة فرقيع, firecracker box

        [Test]
        public void FirecrackerBurstsAndTakesThreeOffEachNeighbour()
        {
            var r = Rules();
            var board = new Board(r);
            var box = board.Add(4, 3, PieceKind.Firecracker, BlockShape.Square, 1);
            var around = new List<Block>
            {
                board.Add(3, 2, BlockShape.Square, 10), board.Add(3, 3, BlockShape.Square, 10), board.Add(3, 4, BlockShape.Square, 10),
                board.Add(4, 2, BlockShape.Square, 10), board.Add(4, 4, BlockShape.Square, 10),
            };
            var far = board.Add(0, 0, BlockShape.Square, 10);
            var events = Shot(board, box.Centre.X, -90, 1, 1, r);
            Assert.IsFalse(box.Alive);
            Assert.AreEqual(1, events.FindAll(e => e.Type == SimEventType.Explode).Count);
            foreach (var b in around) Assert.AreEqual(10 - r.FirecrackerBlast, b.Hp, $"neighbour {b.Row},{b.Col}");
            Assert.AreEqual(10, far.Hp);
        }

        [Test]
        public void FirecrackerSetsOffTheBoxNextToIt()
        {
            var r = Rules();
            var board = new Board(r);
            var first = board.Add(4, 3, PieceKind.Firecracker, BlockShape.Square, 1);
            var second = board.Add(4, 4, PieceKind.Firecracker, BlockShape.Square, r.FirecrackerBlast);   // exactly one blast's worth
            var nextToSecond = board.Add(4, 5, BlockShape.Square, 10);
            var nextToBoth = board.Add(3, 4, BlockShape.Square, 10);
            var events = Shot(board, first.Centre.X, -90, 1, 1, r);
            Assert.IsFalse(second.Alive);
            Assert.AreEqual(2, events.FindAll(e => e.Type == SimEventType.Explode).Count);
            Assert.AreEqual(10 - r.FirecrackerBlast, nextToSecond.Hp);
            Assert.AreEqual(10 - 2 * r.FirecrackerBlast, nextToBoth.Hp, "both boxes burst next to it");
        }

        // ------------------------------------------------------------------ ضب, spiny-tailed lizard

        [Test]
        public void LizardShrugsOffTheFirstHitEveryTurn()
        {
            var r = Rules();
            var level = new LevelData { id = 1, balls = 2, launchX = ColCentre(r, 3) };
            level.cells.Add(CellData.Piece(3, 3, PieceKind.Lizard, 5, BlockShape.Circle));
            var loop = new TurnLoop(r, level);
            var lizard = loop.Board.Blocks[0];
            PlayTurn(loop, Up);
            Assert.AreEqual(4, lizard.Hp, "first pebble ignored, second takes 1");
            Assert.IsTrue(lizard.ShieldUp, "guard is back up for the next turn");
            PlayTurn(loop, Up);
            Assert.AreEqual(3, lizard.Hp);
        }

        // ------------------------------------------------------------------ شهد, honeycomb

        [Test]
        public void HoneycombHoldsTheBallThenDropsItStraightDown()
        {
            var r = Rules();
            var board = new Board(r);
            var honey = board.Add(3, 3, PieceKind.Honeycomb, BlockShape.Hex, 10);
            var events = Shot(board, honey.Centre.X, -90, 1, 1, r);
            var stick = events.Find(e => e.Type == SimEventType.Stick);
            var release = events.Find(e => e.Type == SimEventType.Release);
            Assert.AreEqual(1, events.FindAll(e => e.Type == SimEventType.Stick).Count);
            Assert.AreEqual(r.HoneyHold, release.Time - stick.Time, 1e-9);
            Assert.AreEqual(9, honey.Hp);
            Assert.AreEqual(honey.Centre.X, events.Find(e => e.Type == SimEventType.Land).Pos.X, 1e-9);
        }

        [Test]
        public void BrokenHoneycombHoldsNothing()
        {
            var r = Rules();
            var board = new Board(r);
            var honey = board.Add(3, 3, PieceKind.Honeycomb, BlockShape.Hex, 1);
            var events = Shot(board, honey.Centre.X, -90, 1, 1, r);
            Assert.IsFalse(honey.Alive);
            Assert.AreEqual(0, events.FindAll(e => e.Type == SimEventType.Stick).Count);
        }

        // ------------------------------------------------------------------ صخرة, rock

        [Test]
        public void RockFallsTwoRowsWhenTheCellBelowIsFree()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 6) };
            level.cells.Add(CellData.Piece(2, 0, PieceKind.Rock, 50));
            level.cells.Add(CellData.Piece(2, 2, PieceKind.Rock, 50));
            level.cells.Add(new CellData(3, 2, BlockShape.Square, 50));       // under the second rock
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(4, loop.Board.Blocks[0].Row, "free below: two rows");
            Assert.AreEqual(3, loop.Board.Blocks[1].Row, "blocked: one row like the rest");
        }

        // ------------------------------------------------------------------ زنبيل معلّق, hanging basket

        [Test]
        public void BasketSwingsAndTurnsBackAtTheEdge()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 3) };
            level.cells.Add(CellData.Piece(0, 5, PieceKind.Basket, 50, dir: 1));
            level.cells.Add(CellData.Piece(4, 0, PieceKind.Basket, 50, dir: 1));
            var loop = new TurnLoop(r, level);
            var top = loop.Board.Blocks[0];
            var low = loop.Board.Blocks[1];
            PlayTurn(loop, Up);
            Assert.AreEqual(6, top.Col);
            Assert.AreEqual(2, low.Col, "from row 5 down it swings two columns");
            PlayTurn(loop, Up);
            Assert.AreEqual(5, top.Col, "edge reached: it swings back");
        }

        // ------------------------------------------------------------------ فسيلة, palm offshoot

        [Test]
        public void OffshootGrowsAOneHitBlockBesideItTheSameWayEveryTime()
        {
            var r = Rules();
            (int row, int col) Grow()
            {
                var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 6), seed = 3 };
                level.cells.Add(CellData.Piece(2, 3, PieceKind.Offshoot, 50));
                var loop = new TurnLoop(r, level);
                PlayTurn(loop, Up);
                Assert.AreEqual(1, loop.Grown.Count);
                var sprout = loop.Grown[0];
                Assert.AreEqual(r.SproutHp, sprout.Hp);
                var shoot = loop.Board.Blocks[0];
                Assert.AreEqual(1, Math.Abs(sprout.Row - shoot.Row) + Math.Abs(sprout.Col - shoot.Col), "right next to it");
                return (sprout.Row, sprout.Col);
            }
            Assert.AreEqual(Grow(), Grow());
        }

        // ------------------------------------------------------------------ شبكة, harvest net

        [Test]
        public void NetTakesTheHitsFirstThenTears()
        {
            var r = Rules();
            var board = new Board(r);
            var blk = board.Add(3, 3, BlockShape.Circle, 10);
            board.NetStrongest(1, 2);
            var events = Shot(board, blk.Centre.X, -90, 3, 1, r);
            var first = events.Find(e => e.Type == SimEventType.Bounce && e.Kind == ContactKind.Block);
            Assert.AreEqual(blk.Centre.Y + Block.CircleRadius + r.BallRadius + r.NetPad, first.Pos.Y, 1e-9, "the ball strikes the net, 4 units out");
            Assert.AreEqual(2, events.FindAll(e => e.Type == SimEventType.NetHit).Count);
            Assert.AreEqual(1, events.FindAll(e => e.Type == SimEventType.NetTorn).Count);
            Assert.AreEqual(9, blk.Hp, "only the third ball reached the dates");
        }

        [Test]
        public void HarvestDayNetsTheStrongestBlocks()
        {
            var r = Rules();
            var level = new LevelData { id = 25, balls = 1, launchX = ColCentre(r, 3), harvestTurn = 2, harvestCount = 2, netHp = 5 };
            level.cells.Add(new CellData(0, 0, BlockShape.Square, 30));
            level.cells.Add(new CellData(0, 6, BlockShape.Square, 20));
            level.cells.Add(new CellData(1, 0, BlockShape.Square, 10));
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(2, loop.Netted.Count);
            Assert.AreEqual(5, loop.Board.Blocks[0].NetHp);
            Assert.AreEqual(5, loop.Board.Blocks[1].NetHp);
            Assert.AreEqual(0, loop.Board.Blocks[2].NetHp);
        }

        // ------------------------------------------------------------------ goals and gear

        [Test]
        public void CollectingTheGoldenDatesWins()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 3), goal = GoalType.CollectGold, goalCount = 1 };
            level.cells.Add(new CellData(3, 3, BlockShape.Square, 1, gold: true));
            level.cells.Add(new CellData(0, 0, BlockShape.Square, 99));
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(Phase.Won, loop.Phase);
        }

        [Test]
        public void KeepingTheGoatHungryForNTurnsWins()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 6), goal = GoalType.SurviveTurns, goalCount = 2 };
            level.cells.Add(new CellData(0, 0, BlockShape.Square, 99));
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(Phase.Aim, loop.Phase);
            PlayTurn(loop, Up);
            Assert.AreEqual(Phase.Won, loop.Phase);
        }

        [Test]
        public void ClearingTheBoardEndsAnyLevel()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 3), goal = GoalType.BreakCount, goalCount = 99 };
            level.cells.Add(new CellData(3, 3, BlockShape.Square, 1));
            level.cells.Add(CellData.Piece(0, 0, PieceKind.Football));            // pickups don't count as dates
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(Phase.Won, loop.Phase);
        }

        [Test]
        public void TheGoatEatsPickupsWithoutLosing()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 3) };
            level.cells.Add(CellData.Piece(r.GoatRow - 1, 0, PieceKind.Football));
            level.cells.Add(new CellData(0, 6, BlockShape.Square, 99));
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            Assert.AreEqual(Phase.Aim, loop.Phase);
            Assert.AreEqual(1, loop.Removed.Count);
        }

        [Test]
        public void EveryHitTakesOneOff()
        {
            var r = Rules();
            Assert.AreEqual(1, new TurnLoop(r, new LevelData { id = 3 }).Damage);
            Assert.AreEqual(1, new TurnLoop(r, new LevelData { id = 4 }).Damage, "from level 4 too: the number on a date is the hits it needs");
        }

        [Test]
        public void HalvedLevelsNeedTheSameHits()
        {
            // a number made for 2 per hit, halved and rounded up, takes the same hits at 1 per hit
            for (int n = 1; n <= 99; n++) Assert.AreEqual((n + 1) / 2, LevelScale.Half(n), "number " + n);
            Assert.AreEqual(10, LevelScale.Half(20));
            Assert.AreEqual(4, LevelScale.Half(7));
            var level = new LevelData { id = 25, harvestTurn = 3, netHp = 9 };
            level.cells.Add(new CellData(0, 0, BlockShape.Square, 13));
            level.cells.Add(CellData.Piece(0, 1, PieceKind.Firecracker, 6));
            level.cells.Add(CellData.Piece(0, 2, PieceKind.Coffee));
            Assert.AreEqual(3, LevelScale.Halve(level));
            Assert.AreEqual(7, level.cells[0].hp);
            Assert.AreEqual(3, level.cells[1].hp);
            Assert.AreEqual(0, level.cells[2].hp, "pass-through pieces have no number");
            Assert.AreEqual(5, level.netHp);
        }

        [Test]
        public void AHitScoresWhatItDidBeforeTheNumbersWereHalved()
        {
            var r = Rules();
            var level = new LevelData { id = 6, balls = 1, launchX = ColCentre(r, 3) };
            level.cells.Add(new CellData(3, 3, BlockShape.Square, 50));
            var loop = new TurnLoop(r, level);
            PlayTurn(loop, Up);
            int hits = 50 - loop.Board.Blocks[0].Hp;
            Assert.Greater(hits, 0);
            Assert.AreEqual(hits * 2 * r.ScorePerDamage, loop.Score, "from level 4 a point counts double (it was 2 points a hit)");
            var pebbles = new LevelData { id = 2, balls = 1, launchX = ColCentre(r, 3) };
            pebbles.cells.Add(new CellData(3, 3, BlockShape.Square, 50));
            var early = new TurnLoop(r, pebbles);
            PlayTurn(early, Up);
            Assert.AreEqual((50 - early.Board.Blocks[0].Hp) * r.ScorePerDamage, early.Score, "levels 1–3 score as they did");
        }
    }
}
