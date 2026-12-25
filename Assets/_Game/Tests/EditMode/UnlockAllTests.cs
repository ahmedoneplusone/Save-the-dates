using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The «buy the game» flag: off, play stops at the end of chapter 1; on, it continues past it (still in order), and it is saved.</summary>
    public class UnlockAllTests
    {
        [Test]
        public void ANewPlayerHasOnlyTheFirstLevelOpen()
        {
            var p = new Profile();
            Assert.IsTrue(Progress.IsOpen(p, 1));
            Assert.IsFalse(Progress.IsOpen(p, 2));
            Assert.IsFalse(Progress.IsOpen(p, Profile.MaxLevel));
        }

        [Test]
        public void TheFlagLetsPlayPastChapterOneButStillInOrder()
        {
            // beaten up to the chapter-1 boss: Current = 17
            var p = new Profile { allLevels = true };
            for (int id = 1; id <= Chapters.FirstLength; id++) p.stars[id] = 1;
            Assert.IsTrue(Progress.IsOpen(p, 17), "the flag opens the next level past chapter 1");
            Assert.IsFalse(Progress.IsOpen(p, 18), "but still in order, one at a time");
            Assert.IsFalse(Progress.IsOpen(p, Profile.MaxLevel + 1));
            Assert.IsFalse(Progress.IsOpen(p, 0));
            p.allLevels = false;
            Assert.IsTrue(Progress.IsOpen(p, 16));
            Assert.IsFalse(Progress.IsOpen(p, 17), "capped at chapter 1 until bought");
        }

        [Test]
        public void TheFlagIsSaved()
        {
            var p = new Profile { allLevels = true, lessMotion = true, giftStreak = 4 };
            var q = Profile.FromJson(p.ToJson());
            Assert.IsTrue(q.allLevels);
            Assert.IsTrue(q.lessMotion);
            Assert.AreEqual(4, q.giftStreak);
        }
    }
}
