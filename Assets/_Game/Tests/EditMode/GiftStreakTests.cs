using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The daily gift's seven-day streak: days in a row count up, a missed day starts again, day seven pays a bonus.</summary>
    public class GiftStreakTests
    {
        static readonly DateTime Day0 = new DateTime(2026, 11, 1);

        [Test]
        public void SevenDaysInARowPayTheBonusThenStartAgain()
        {
            var p = new Profile();
            for (int d = 0; d < 6; d++)
            {
                Progress.ClaimGift(p, Day0.AddDays(d), 0);
                Assert.AreEqual(d + 1, p.giftStreak);
                Assert.AreEqual(d + 1, Progress.GiftStreakDays(p, Day0.AddDays(d)));
            }
            int before = p.coins;
            var r = Progress.ClaimGift(p, Day0.AddDays(6), 0);
            Assert.AreEqual(7, p.giftStreak);
            int own = r.kind == RewardKind.Coins ? r.amount : 0;
            Assert.AreEqual(before + own + Progress.GiftStreakBonus, p.coins);
            Assert.AreEqual(0, Progress.GiftStreakDays(p, Day0.AddDays(7)), "a new week shows empty before its first gift");
            Progress.ClaimGift(p, Day0.AddDays(7), 0);
            Assert.AreEqual(1, p.giftStreak);
        }

        [Test]
        public void AMissedDayStartsAgain()
        {
            var p = new Profile();
            Progress.ClaimGift(p, Day0, 0);
            Progress.ClaimGift(p, Day0.AddDays(1), 0);
            Assert.AreEqual(2, p.giftStreak);
            Assert.AreEqual(0, Progress.GiftStreakDays(p, Day0.AddDays(3)));
            Progress.ClaimGift(p, Day0.AddDays(3), 0);
            Assert.AreEqual(1, p.giftStreak);
        }

        [Test]
        public void TheSameDayCountsOnce()
        {
            var p = new Profile();
            Progress.ClaimGift(p, Day0, 0);
            Progress.ClaimGift(p, Day0, 3);
            Assert.AreEqual(1, p.giftStreak);
        }
    }
}
