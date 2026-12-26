using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>«لقطة الأسبوع» (Moments): one moment a week, steady all week, a few dates once.</summary>
    public class MomentTests
    {
        [Test]
        public void OneMomentAWeekSteadyAllWeek()
        {
            var mon = new DateTime(2027, 1, 4);
            var m1 = Moments.ThisWeek(mon);
            var m2 = Moments.ThisWeek(mon.AddDays(3));
            Assert.AreEqual(m1.title, m2.title);
            var later = Moments.ThisWeek(mon.AddDays(7));
            // a different week usually rotates on (the list has several)
            Assert.IsNotNull(later);
            Assert.IsNotNull(Folk.Find(m1.folk));
        }

        [Test]
        public void TheFewDatesComeOnceAWeek()
        {
            var p = new Profile();
            var when = new DateTime(2027, 1, 4);
            Assert.IsTrue(Moments.GiftReady(p, when));
            Assert.AreEqual(Moments.Dates, Moments.Claim(p, when));
            Assert.AreEqual(0, Moments.Claim(p, when), "not twice the same week");
            Assert.IsTrue(Moments.GiftReady(p, when.AddDays(7)), "next week it is ready again");
            var back = Profile.FromJson(p.ToJson());
            Assert.AreEqual(p.momentWeek, back.momentWeek);
        }
    }
}
