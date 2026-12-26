using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The map's one «التحديات» count and the goat's turns-left sign (December 2026).</summary>
    public class ChallengeTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 26, 12, 0, 0);

        [Test]
        public void NothingWaitsForANewPlayer() => Assert.AreEqual(0, Challenges.Waiting(new Profile(), Now));

        [Test]
        public void WinningTodaysChallengeTakesOneOffTheCount()
        {
            var p = new Profile();
            for (int i = 1; i <= 30; i++) p.stars[i] = 1;
            Assert.IsTrue(Progress.DailyOpen(p));
            int before = Challenges.Waiting(p, Now);
            p.dailyDay = Progress.DayKey(Now);
            Assert.AreEqual(before - 1, Challenges.Waiting(p, Now));
        }

        [Test]
        public void TheSignCountsTheRowsLeftToTheGoat()
        {
            var r = new GameRules();
            var board = new Board(r);
            Assert.AreEqual(0, board.TurnsToGoat());
            board.Blocks.Add(new Block { Id = 1, Kind = PieceKind.Date, Row = r.GoatRow - 3, Col = 2, Hp = 5 });
            Assert.AreEqual(3, board.TurnsToGoat());
            board.Blocks.Add(new Block { Id = 2, Kind = PieceKind.Coffee, Row = r.GoatRow - 1, Col = 3 });
            Assert.AreEqual(3, board.TurnsToGoat(), "a pickup does not feed her");
            board.Blocks.Add(new Block { Id = 3, Kind = PieceKind.Date, Row = r.GoatRow - 1, Col = 4, Hp = 5 });
            Assert.AreEqual(1, board.TurnsToGoat());
        }
    }
}
