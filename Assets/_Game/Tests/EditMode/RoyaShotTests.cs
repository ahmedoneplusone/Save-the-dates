using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>رؤيا's special shots and الدوّامة (update 1.7): what each does, whose it is and when it opens.</summary>
    public class RoyaShotTests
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
        public void CandyLeavesAsThreeSweetsThatEachCrumbleOnTheirFirstBlock()
        {
            var loop = new TurnLoop(R, Level(30, 1, new CellData(3, 2, BlockShape.Square, 50), new CellData(3, 3, BlockShape.Square, 50),
                                                    new CellData(3, 4, BlockShape.Square, 50)), Gear.Candy);
            var ev = Shoot(loop, -90);
            Assert.AreEqual(2, ev.FindAll(e => e.Type == SimEventType.Split).Count, "two more sweets join the first");
            Assert.AreEqual(3, ev.FindAll(e => e.Type == SimEventType.Crumble).Count);
            Assert.AreEqual(3, ev.FindAll(e => e.Type == SimEventType.Hit && e.Ball >= 0).Count, "one hit each, no bounces off the dates");
            Assert.AreEqual(1, loop.Balls, "the handful is still one ball next turn");
        }

        [Test]
        public void HennaTakesOneOffTheWholeRowOfItsMarkAtTheEndOfTheTurn()
        {
            var loop = new TurnLoop(R, Level(60, 1, new CellData(3, 3, BlockShape.Square, 40), new CellData(3, 0, BlockShape.Square, 5),
                                                    new CellData(3, 6, BlockShape.Square, 5), new CellData(1, 0, BlockShape.Square, 5)), Gear.Henna);
            var mark = loop.Board.Blocks.Find(b => b.Col == 3);
            var left = loop.Board.Blocks.Find(b => b.Col == 0 && b.Row == mark.Row);
            var right = loop.Board.Blocks.Find(b => b.Col == 6);
            var other = loop.Board.Blocks.Find(b => b.Col == 0 && b.Row != mark.Row);
            var ev = Shoot(loop, -90);
            Assert.AreEqual(1, ev.FindAll(e => e.Type == SimEventType.Henna).Count);
            Assert.AreEqual(1, ev.FindAll(e => e.Type == SimEventType.HennaRow).Count);
            Assert.AreEqual(4, left.Hp, "its row's far end");
            Assert.AreEqual(4, right.Hp);
            Assert.AreEqual(5, other.Hp, "another row is left alone");
            int hits = ev.FindAll(e => e.Type == SimEventType.Hit && e.Ball >= 0 && e.BlockId == mark.Id).Count;
            Assert.AreEqual(40 - hits - R.HennaRow, mark.Hp, "the marked one too");
        }

        [Test]
        public void HennaMarksTheRowOfEveryBlockItTouches()
        {
            // straight up: the first block (row 4) marks its row; the ball comes back down and lands, so a second row is
            // only marked when the ball touches a block in it. Aimed into a corner it touches two rows.
            var loop = new TurnLoop(R, Level(60, 1, new CellData(4, 3, BlockShape.Square, 40), new CellData(2, 3, BlockShape.Square, 40),
                                                    new CellData(4, 0, BlockShape.Square, 5), new CellData(2, 6, BlockShape.Square, 5)), Gear.Henna);
            var low = loop.Board.Blocks.Find(b => b.Col == 0);
            var high = loop.Board.Blocks.Find(b => b.Col == 6);
            var ev = Shoot(loop, -90);
            var rows = ev.FindAll(e => e.Type == SimEventType.HennaRow).Count;
            Assert.AreEqual(4, low.Hp, "the first block's row");
            Assert.AreEqual(rows >= 2 ? 4 : 5, high.Hp, "a second row only when the ball touched a block in it");
        }

        [Test]
        public void IncenseSmokeTakesOneOffEveryBlockAboveTheFirstHit()
        {
            var loop = new TurnLoop(R, Level(70, 1, new CellData(1, 3, BlockShape.Square, 10), new CellData(2, 3, BlockShape.Square, 10),
                                                    new CellData(4, 3, BlockShape.Square, 30), new CellData(2, 5, BlockShape.Square, 10)), Gear.Incense);
            var ev = Shoot(loop, -90);
            Assert.AreEqual(1, ev.FindAll(e => e.Type == SimEventType.Smoke).Count);
            var col3 = loop.Board.Blocks.FindAll(b => b.Col == 3);
            col3.Sort((a, b) => a.Row.CompareTo(b.Row));
            Assert.AreEqual(9, col3[0].Hp, "the top one");
            Assert.AreEqual(9, col3[1].Hp);
            Assert.AreEqual(10, loop.Board.Blocks.Find(b => b.Col == 5).Hp, "another column is left alone");
        }

        [Test]
        public void TopTakesOneOffEachOfTheEightRoundItsFirstHit()
        {
            var loop = new TurnLoop(R, Level(95, 1, new CellData(3, 3, BlockShape.Square, 40), new CellData(2, 2, BlockShape.Square, 5),
                                                    new CellData(2, 4, BlockShape.Square, 5), new CellData(3, 2, BlockShape.Square, 5),
                                                    new CellData(3, 4, BlockShape.Square, 5), new CellData(3, 6, BlockShape.Square, 5)), Gear.Top);
            var ev = Shoot(loop, -90);
            Assert.AreEqual(1, ev.FindAll(e => e.Type == SimEventType.TopSpin).Count, "once a ball");
            foreach (var b in loop.Board.Blocks)
            {
                if (b.Col == 3 || b.Col == 6) continue;
                Assert.AreEqual(4, b.Hp, "a neighbour at " + b.Row + "," + b.Col);
            }
            Assert.AreEqual(5, loop.Board.Blocks.Find(b => b.Col == 6).Hp, "not a neighbour");
        }

        [Test]
        public void EachKidHasTheirOwnShotsAndTheTopIsForBoth()
        {
            CollectionAssert.AreEqual(new[] { Gear.Twin, Gear.Ember, Gear.Rocket, Gear.Top }, Progress.SpecialsFor(Hero.Hamoudi));
            CollectionAssert.AreEqual(new[] { Gear.Candy, Gear.Henna, Gear.Incense, Gear.Top }, Progress.SpecialsFor(Hero.Roya));
            Assert.AreEqual(GearRules.UnlockLevel(Gear.Twin), GearRules.UnlockLevel(Gear.Candy), "hers open with his");
            Assert.AreEqual(GearRules.UnlockLevel(Gear.Ember), GearRules.UnlockLevel(Gear.Henna));
            Assert.AreEqual(GearRules.UnlockLevel(Gear.Rocket), GearRules.UnlockLevel(Gear.Incense));
            Assert.AreEqual(Chapters.Last(4) + 1, GearRules.UnlockLevel(Gear.Top));
            Assert.AreEqual(Gear.Candy, Progress.GearUnlockedBy(Chapters.Last(1), Hero.Roya));
            Assert.AreEqual(Gear.Twin, Progress.GearUnlockedBy(Chapters.Last(1)));
            Assert.AreEqual(Gear.Top, Progress.GearUnlockedBy(Chapters.Last(4), Hero.Roya));
        }

        [Test]
        public void TheLevelCardOffersOnlyTheShotsOfTheKidPlayed()
        {
            var p = new Profile();
            for (int i = 1; i <= Chapters.Last(4); i++) p.stars[i] = 1;
            Progress.IntroduceSpecials(p);
            Assert.Greater(Progress.SpecialsLeft(p, Gear.Candy), 0, "her starter supply comes with his");
            CollectionAssert.AreEqual(new[] { Gear.Twin, Gear.Ember, Gear.Rocket, Gear.Top }, Progress.OpenSpecials(p));
            p.hero = Hero.Roya;
            CollectionAssert.AreEqual(new[] { Gear.Candy, Gear.Henna, Gear.Incense, Gear.Top }, Progress.OpenSpecials(p));
            p.gear = Gear.Ember;
            Assert.AreEqual(Gear.Football, Progress.GearFor(p, 50), "his ember is not hers");
            p.gear = Gear.Henna;
            Assert.AreEqual(Gear.Henna, Progress.GearFor(p, 50));
        }

        [Test]
        public void AnOldSaveWithThreeStocksKeepsThemAndGetsTheRest()
        {
            var p = Profile.FromJson("{\"specials\":[4,5,6]}");
            Assert.AreEqual(Progress.Specials.Length, p.specials.Length);
            Assert.AreEqual(4, Progress.SpecialsLeft(p, Gear.Twin));
            Assert.AreEqual(6, Progress.SpecialsLeft(p, Gear.Rocket));
            Assert.AreEqual(0, Progress.SpecialsLeft(p, Gear.Top));
        }
    }
}
