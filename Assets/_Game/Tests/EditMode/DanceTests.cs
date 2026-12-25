using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Win dances (Dances): they open with stars, a pick sticks only when open, and the save keeps it.</summary>
    public class DanceTests
    {
        static Profile WithStars(int total)
        {
            var p = new Profile();
            for (int i = 1; i <= Profile.MaxLevel && total > 0; i++) { p.stars[i] = System.Math.Min(3, total); total -= p.stars[i]; }
            return p;
        }

        [Test]
        public void DancesOpenWithStars()
        {
            var p = WithStars(39);
            Assert.IsTrue(Dances.IsOpen(p, 0));
            Assert.IsFalse(Dances.IsOpen(p, 1));
            Assert.IsFalse(Dances.Pick(p, 1));
            Assert.AreEqual(0, Dances.Current(p));
            Assert.AreEqual(1, Dances.Next(p).id);
            p = WithStars(40);
            Assert.IsTrue(Dances.Pick(p, 1));
            Assert.AreEqual(1, Dances.Current(p));
        }

        [Test]
        public void ThePickSurvivesTheSave()
        {
            var p = WithStars(160);
            Assert.IsTrue(Dances.Pick(p, 3));
            var back = Profile.FromJson(p.ToJson());
            Assert.AreEqual(3, back.dance);
            Assert.AreEqual(3, Dances.Current(back));
        }

        [Test]
        public void AShutPickFallsBackToTheHop()
        {
            var p = WithStars(10);
            p.dance = 4;                     // e.g. a save from another device with more stars, then a reset
            Assert.AreEqual(0, Dances.Current(p));
        }

        [Test]
        public void TheNextDanceShowsAsAGoalWhenClose()
        {
            var p = WithStars(25);
            Assert.IsTrue(Goals.For(p).Exists(g => g.text == "رقصة {1} بعد {0} نجمة" && g.number == 15));
            Assert.IsNull(Dances.Next(WithStars(Profile.MaxLevel * 3)));
        }
    }
}
