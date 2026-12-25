using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>«بلا نهاية» (Endless): a new row every turn, no win, the run ends only when the goat eats, best kept.</summary>
    public class EndlessTests
    {
        [Test]
        public void ARunStartsWithItsRowsAndTheSameSeedMakesTheSameRun()
        {
            var a = Endless.Make(42);
            var b = Endless.Make(42);
            Assert.IsTrue(a.endless);
            Assert.AreEqual(a.cells.Count, b.cells.Count);
            for (int i = 0; i < a.cells.Count; i++) { Assert.AreEqual(a.cells[i].col, b.cells[i].col); Assert.AreEqual(a.cells[i].hp, b.cells[i].hp); }
            Assert.IsTrue(a.cells.Exists(c => c.kind == PieceKind.Football), "every row brings a +1 ball");
            Assert.IsTrue(a.cells.TrueForAll(c => c.row >= 0 && c.row < Endless.StartRows));
        }

        [Test]
        public void ANewRowComesInEveryTurnAndClearingTheBoardDoesNotWin()
        {
            var rules = new GameRules();
            var L = Endless.Make(7);
            var loop = new TurnLoop(rules, L, new PlayOptions(Gear.Football));
            int turnsSeen = 0;
            var bot = new Bot(11, BotProfile.Casual);
            while (loop.Phase == Phase.Aim && turnsSeen < 60)
            {
                loop.TryFire(bot.ChooseAim(loop));
                loop.RunToEnd(8);
                turnsSeen++;
                Assert.AreNotEqual(Phase.Won, loop.Phase);
                if (loop.Phase == Phase.Aim) Assert.IsTrue(loop.Board.Blocks.Exists(x => x.Alive && x.Row == 0), "a row at the top");
            }
            Assert.AreEqual(Phase.Lost, loop.Phase, "the rows get stronger until the goat eats");
            Assert.Greater(loop.Turn, 5);
        }

        [Test]
        public void TheBestIsKept()
        {
            var p = new Profile();
            Assert.IsTrue(Endless.Record(p, 12, 900));
            Assert.IsFalse(Endless.Record(p, 9, 500));
            Assert.AreEqual(12, p.endlessBest);
            var back = Profile.FromJson(p.ToJson());
            Assert.AreEqual(12, back.endlessBest);
            Assert.AreEqual(900, back.endlessScore);
            Assert.AreEqual(2, back.endlessRuns);
        }

        [Test]
        public void ItOpensAfterTheFirstBoss()
        {
            var p = new Profile();
            Assert.IsFalse(Endless.IsOpen(p));
            for (int i = 1; i <= Chapters.Last(1); i++) p.stars[i] = 1;
            Assert.IsTrue(Endless.IsOpen(p));
        }
    }
}
