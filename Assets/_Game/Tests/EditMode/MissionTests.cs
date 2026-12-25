using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Three daily missions (Missions): drawn once a day from what the player has met, counted, taken once.</summary>
    public class MissionTests
    {
        static Profile Beaten(int upTo)
        {
            var p = new Profile();
            for (int i = 1; i <= upTo; i++) p.stars[i] = 1;
            return p;
        }

        [Test]
        public void ClosedOnTheFirstLevels()
        {
            Assert.IsFalse(Missions.Open(Beaten(Missions.OpenAfter - 1)));
            Assert.IsTrue(Missions.Open(Beaten(Missions.OpenAfter)));
        }

        [Test]
        public void ThreeADayTheSameAllDayAndNewTheNextDay()
        {
            var p = Beaten(30);
            Missions.Roll(p, "2026-11-15");
            Assert.AreEqual(Missions.Count, Missions.Today(p).Count);
            var first = new List<string>(p.missions);
            Missions.Add(p, Missions.Today(p)[0].kind, 1);
            Missions.Roll(p, "2026-11-15");
            CollectionAssert.AreEqual(first, p.missions);
            Assert.AreEqual(1, p.missionProgress[0], "the same day keeps its progress");

            bool changed = false;
            for (int d = 16; d <= 22 && !changed; d++)
            {
                Missions.Roll(p, "2026-11-" + d);
                changed = !Same(first, p.missions);
                Assert.AreEqual(0, p.missionProgress[0]);
            }
            Assert.IsTrue(changed, "a week of days gives other missions");
        }

        static bool Same(List<string> a, List<string> b)
        {
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        [Test]
        public void NoMissionAboutWhatThePlayerHasNotMet()
        {
            for (int d = 1; d <= 28; d++)
            {
                var p = Beaten(Missions.OpenAfter);
                Missions.Roll(p, "2026-02-" + d.ToString("00"));
                var kinds = new HashSet<MissionKind>();
                foreach (var m in Missions.Today(p))
                {
                    Assert.IsTrue(kinds.Add(m.kind), "three different missions");
                    Assert.That(m.kind, Is.Not.EqualTo(MissionKind.Daily).And.Not.EqualTo(MissionKind.Special)
                                          .And.Not.EqualTo(MissionKind.Plus).And.Not.EqualTo(MissionKind.Clean));
                }
            }
        }

        [Test]
        public void ALevelCountsAndAPracticeIsNotAWin()
        {
            var p = Beaten(30);
            p.missionDay = "x";
            p.missions.AddRange(new[] { "Break:50:40", "Win:2:50", "ThreeStars:1:60" });
            var done = Missions.Record(p, new MissionPlay { won = true, practice = true, stars = 3, broken = 30 });
            Assert.IsEmpty(done);
            Assert.AreEqual(30, p.missionProgress[0]);
            Assert.AreEqual(0, p.missionProgress[1], "a practice replay is not a win");
            done = Missions.Record(p, new MissionPlay { won = true, stars = 3, broken = 30 });
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, done);
            Assert.AreEqual(50, p.missionProgress[0], "not past the target");
            Assert.AreEqual(1, p.missionProgress[1]);
            Assert.AreEqual(2, Missions.Waiting(p), "two done, not yet taken");
        }

        [Test]
        public void EachIsTakenOnceAndAllThreePayTheBonus()
        {
            var p = Beaten(30);
            p.introduced = 1;                                   // he has هزّ النخلة
            p.missionDay = "2026-11-15";
            p.missions.AddRange(new[] { "Break:5:40", "Win:1:50", "Gold:1:50" });
            Missions.Record(p, new MissionPlay { won = true, stars = 1, broken = 9, gold = 1 });
            Assert.AreEqual(3, Missions.Waiting(p));
            Assert.IsTrue(Missions.Claim(p, 0, out var r));
            Assert.AreEqual(40, r.amount);
            Assert.IsFalse(Missions.Claim(p, 0, out _), "once");
            Assert.IsFalse(Missions.BonusReady(p));
            Missions.Claim(p, 1, out _); Missions.Claim(p, 2, out _);
            Assert.AreEqual(140, p.coins);
            Assert.IsTrue(Missions.BonusReady(p));
            Assert.AreEqual(1, Missions.Waiting(p));
            Assert.IsTrue(Missions.ClaimBonus(p, out var bonus));
            Assert.AreEqual(140 + Missions.BonusCoins, p.coins);
            Assert.AreEqual(2, bonus.Count);
            Assert.AreEqual(RewardKind.Item, bonus[1].kind);
            Assert.AreEqual(0, bonus[1].index, "an item he has met");
            Assert.AreEqual(1, p.items[0]);
            Assert.IsFalse(Missions.ClaimBonus(p, out _));
            Assert.AreEqual(0, Missions.Waiting(p));
        }

        [Test]
        public void NotDoneCannotBeTaken()
        {
            var p = Beaten(30);
            p.missions.AddRange(new[] { "Break:50:40", "Win:2:50", "ThreeStars:1:60" });
            Assert.IsFalse(Missions.Claim(p, 1, out _));
            Assert.AreEqual(0, p.coins);
        }

        [Test]
        public void KeptThroughTheSaveAndMergedFromTheCloud()
        {
            var p = Beaten(30);
            Missions.Roll(p, "2026-11-15");
            p.missionProgress[1] = 2; p.missionClaimed = 1;
            var back = Profile.FromJson(p.ToJson());
            CollectionAssert.AreEqual(p.missions, back.missions);
            Assert.AreEqual(2, back.missionProgress[1]);
            Assert.AreEqual(1, back.missionClaimed);

            var other = Profile.FromJson(p.ToJson());
            other.missionProgress[1] = 0; other.missionProgress[2] = 3; other.missionClaimed = 4;
            CloudSave.Merge(p, other);
            Assert.AreEqual(2, p.missionProgress[1]);
            Assert.AreEqual(3, p.missionProgress[2]);
            Assert.AreEqual(5, p.missionClaimed, "taken on either phone");

            var tomorrow = Beaten(30);
            Missions.Roll(tomorrow, "2026-11-16");
            CloudSave.Merge(p, tomorrow);
            Assert.AreEqual("2026-11-16", p.missionDay, "the later day's missions");
            Assert.AreEqual(0, p.missionClaimed);
        }
    }
}
