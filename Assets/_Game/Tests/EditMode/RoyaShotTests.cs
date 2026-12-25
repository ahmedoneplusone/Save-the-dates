using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>الدوّامة (update 1.7), and the special shots both kids share since رؤيا's own were dropped.</summary>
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
        public void BothKidsHaveTheSameShots()
        {
            CollectionAssert.AreEqual(new[] { Gear.Twin, Gear.Ember, Gear.Rocket, Gear.Top }, Progress.Specials);
            Assert.AreEqual(Chapters.Last(4) + 1, GearRules.UnlockLevel(Gear.Top));
            Assert.AreEqual(Gear.Twin, Progress.GearUnlockedBy(Chapters.Last(1)));
            Assert.AreEqual(Gear.Top, Progress.GearUnlockedBy(Chapters.Last(4)));
            var p = new Profile();
            for (int i = 1; i <= Chapters.Last(4); i++) p.stars[i] = 1;
            Progress.IntroduceSpecials(p);
            p.gear = Gear.Ember;
            foreach (var h in new[] { Hero.Hamoudi, Hero.Roya })
            {
                p.hero = h;
                CollectionAssert.AreEqual(Progress.Specials, Progress.OpenSpecials(p));
                Assert.AreEqual(Gear.Ember, Progress.GearFor(p, 50));
            }
        }

        [Test]
        public void HerOldShotsJoinHisWithoutASecondStarterSupply()
        {
            int all = 0x7F << 16;                              // the starter supply of all seven was given
            var p = Profile.FromJson("{\"specials\":[1,2,3,10,20,30,7],\"gear\":\"Henna\",\"introduced\":" + (all | 5) + "}");
            CollectionAssert.AreEqual(new[] { 11, 22, 33, 7 }, p.specials);
            Assert.AreEqual(Gear.Ember, p.gear);
            Assert.AreEqual((0xF << 16) | 5, p.introduced);
            var again = Profile.FromJson(p.ToJson());
            CollectionAssert.AreEqual(p.specials, again.specials);
            Assert.AreEqual(p.introduced, again.introduced);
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
