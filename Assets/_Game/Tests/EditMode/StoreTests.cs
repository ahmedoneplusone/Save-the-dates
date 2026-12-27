using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>What the game shows and times around the store and the ads (the store and Google themselves need a phone).</summary>
    public class StoreTests
    {
        [Test]
        public void RiyalsAreWrittenLikeEveryOtherNumber()
        {
            Assert.AreEqual("٩٫٩٩ ر.س", PriceText.For(9.99m, "SAR", "SAR 9.99"));
            Assert.AreEqual("١٠ ر.س", PriceText.For(10m, "SAR", "SAR 10.00"));
            Assert.AreEqual("١٢٫٥٠ ر.س", PriceText.For(12.5m, "SAR", null));
        }

        [Test]
        public void AnotherCurrencyKeepsTheStoresText()
        {
            Assert.AreEqual("AED 9.99", PriceText.For(9.99m, "AED", "AED 9.99"));
            Assert.AreEqual("$2.99", PriceText.For(2.99m, "USD", "$2.99"));
        }

        [Test]
        public void NoPriceIsNotAPrice()
        {
            Assert.IsNull(PriceText.For(0m, "SAR", ""));
            Assert.IsNull(PriceText.For(0m, null, null));
        }

        [Test]
        public void AnAdIsThrownAwayBeforeItsHourIsUp()
        {
            var at = new DateTime(2027, 2, 1, 20, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(AdTiming.Fresh(at, at));
            Assert.IsTrue(AdTiming.Fresh(at, at.AddMinutes(54)));
            Assert.IsFalse(AdTiming.Fresh(at, at.AddMinutes(55)));
            Assert.IsFalse(AdTiming.Fresh(at, at.AddMinutes(-1)), "the phone's clock was set back");
        }

        [Test]
        public void FailedAdsAreAskedForLessAndLess()
        {
            Assert.AreEqual(15f, AdTiming.RetryAfter(1));
            Assert.AreEqual(30f, AdTiming.RetryAfter(2));
            Assert.AreEqual(60f, AdTiming.RetryAfter(3));
            Assert.AreEqual(600f, AdTiming.RetryAfter(7));
            Assert.AreEqual(600f, AdTiming.RetryAfter(1000));
        }
    }
}
