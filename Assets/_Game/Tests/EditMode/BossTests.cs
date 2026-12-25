using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Each region's boss has its own move (Bosses) and the board does it.</summary>
    public class BossTests
    {
        [Test]
        public void EachRegionBossHasItsMove()
        {
            Assert.AreEqual(BossMove.Harvest, Bosses.MoveFor(Chapters.Last(1)));
            Assert.AreEqual(BossMove.Cart, Bosses.MoveFor(Chapters.Last(2)));
            Assert.AreEqual(BossMove.Rocks, Bosses.MoveFor(Chapters.Last(3)));
            Assert.AreEqual(BossMove.Towers, Bosses.MoveFor(Chapters.Last(4)));
            Assert.AreEqual(BossMove.Spring, Bosses.MoveFor(Chapters.Last(5)));
            Assert.AreEqual(BossMove.None, Bosses.MoveFor(Chapters.Last(2) - 1));
            Assert.IsTrue(Bosses.UsesNets(Chapters.Last(1)));
            Assert.IsFalse(Bosses.UsesNets(Chapters.Last(3)));
        }

        static Board Sample()
        {
            var b = new Board(new GameRules(), 5);
            b.Add(2, 0, BlockShape.Square, 6);
            b.Add(2, 3, BlockShape.Square, 4);
            b.Add(4, 6, BlockShape.Square, 3);
            b.Add(4, 2, BlockShape.Square, 5);
            return b;
        }

        [Test]
        public void TheCartSlidesTheLowestRowAndWrapsAround()
        {
            var b = Sample();
            var moved = b.SlideLowestRow(1);
            Assert.AreEqual(2, moved.Count);
            Assert.IsNotNull(b.At(4, 0), "off the right edge, on at the left");
            Assert.IsNotNull(b.At(4, 3));
            Assert.IsNotNull(b.At(2, 0), "the other rows stay");
        }

        [Test]
        public void TheRockLandsOnTheTopRow()
        {
            var b = Sample();
            var rock = b.DropBossRock();
            Assert.AreEqual(PieceKind.Rock, rock.Kind);
            Assert.AreEqual(0, rock.Row);
            Assert.GreaterOrEqual(rock.Hp, 2);
        }

        [Test]
        public void TheTowersGuardOneColumnAndTheGuardIgnoresAHit()
        {
            var b = Sample();
            b.GuardColumn(3);
            var g = b.At(2, 3);
            Assert.IsTrue(g.Guarded && g.ShieldUp);
            Assert.IsFalse(b.At(2, 0).Guarded);
            b.GuardColumn(0);
            Assert.IsFalse(g.Guarded || g.ShieldUp, "the guard moved on");
            Assert.IsTrue(b.At(2, 0).ShieldUp);
        }

        [Test]
        public void TheSpringSproutsBesideDatesButNeverNearTheGoat()
        {
            var b = Sample();
            var grown = b.SpringSprouts(3, 2);
            Assert.AreEqual(3, grown.Count);
            foreach (var s in grown) Assert.Less(s.Row, b.Rules.GoatRow - 2);
        }

        [Test]
        public void ABossLevelRunsItsMoveBetweenTurns()
        {
            var rules = new GameRules();
            foreach (int ch in new[] { 2, 3, 4, 5 })
            {
                var L = new LevelData { id = Chapters.Last(ch), balls = 3, boss = true, harvestTurn = 2, harvestCount = 2, netHp = 5 };
                for (int c = 0; c < 7; c += 2) L.cells.Add(new CellData(1, c, BlockShape.Square, 40));
                var loop = new TurnLoop(rules, L, new PlayOptions(Gear.Football));
                for (int t = 0; t < 3 && loop.Phase == Phase.Aim; t++) { loop.TryFire(new Vec2(0.3, -1).Normalized); loop.RunToEnd(8); }
                Assert.AreEqual(0, loop.Board.Blocks.FindAll(x => x.Netted).Count, "no nets outside الأحساء");
            }
        }
    }
}
