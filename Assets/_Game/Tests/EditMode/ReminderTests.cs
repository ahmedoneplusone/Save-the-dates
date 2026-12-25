using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The phone's reminders (Reminders): gentle, never at night, never before the player said yes.</summary>
    public class ReminderTests
    {
        static Profile Player(bool asked = true)
        {
            var p = new Profile { notifyAsked = asked };
            for (int i = 1; i <= 10; i++) p.stars[i] = 2;
            return p;
        }

        [Test]
        public void NoneBeforeTheFirstLevelsOrBeforeTheYesOrWhenOff()
        {
            var now = new DateTime(2026, 11, 15, 10, 0, 0);
            Assert.IsEmpty(Reminders.For(new Profile { notifyAsked = true }, now), "a new player");
            Assert.IsEmpty(Reminders.For(Player(false), now), "not asked yet");
            var off = Player(); off.notify = false;
            Assert.IsEmpty(Reminders.For(off, now));
        }

        [Test]
        public void TheGiftTodayIfItIsWaitingElseTomorrowAndNeverAtNight()
        {
            var p = Player();
            var morning = new DateTime(2026, 11, 15, 10, 0, 0);
            var l = Reminders.For(p, morning);
            Assert.AreEqual(3, l.Count);
            Assert.AreEqual(new DateTime(2026, 11, 15, 17, 30, 0), l[0].at, "today's gift is still waiting");
            p.giftDay = Progress.DayKey(morning);
            Assert.AreEqual(new DateTime(2026, 11, 16, 17, 30, 0), Reminders.For(p, morning)[0].at, "opened today: tomorrow");
            p.giftDay = "";
            Assert.AreEqual(new DateTime(2026, 11, 16, 17, 30, 0), Reminders.For(p, new DateTime(2026, 11, 15, 21, 0, 0))[0].at, "too late today");
            foreach (var r in l)
            {
                Assert.That(r.at.Hour, Is.InRange(16, 19), "afternoon or early evening only");
                Assert.IsNotEmpty(r.title);
            }
            Assert.AreEqual(3, (l[1].at.Date - morning.Date).Days);
            Assert.AreEqual(7, (l[2].at.Date - morning.Date).Days);
        }

        [Test]
        public void TheChoiceIsKeptThroughTheSave()
        {
            var p = Player(); p.notify = false;
            var b = Profile.FromJson(p.ToJson());
            Assert.IsFalse(b.notify);
            Assert.IsTrue(b.notifyAsked);
            var old = Profile.FromJson("{}");
            Assert.IsTrue(old.notify);
            Assert.IsFalse(old.notifyAsked, "an old save is asked once");
        }
    }
}
