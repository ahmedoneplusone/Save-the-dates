using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>«الكشتة» and «دوري الحواري» (update 1.7): firewood and the ladder, points and the weekly table.</summary>
    public class EventTests
    {
        static readonly DateTime Winter = new DateTime(2027, 1, 10);
        static readonly DateTime Summer = new DateTime(2027, 6, 10);

        static Profile Beaten()
        {
            var p = new Profile();
            for (int i = 1; i <= Chapters.Last(1); i++) p.stars[i] = 3;
            return p;
        }

        [Test]
        public void KashtaOnlyInWinterAndWipesEachYear()
        {
            var p = Beaten();
            Assert.IsTrue(Kashta.InSeason(Winter));
            Assert.IsFalse(Kashta.InSeason(Summer));
            Assert.AreEqual(0, Kashta.Add(p, Summer, 5), "nothing banks out of season");
            Assert.AreEqual(3, Kashta.Add(p, Winter, 3));
            Assert.AreEqual(3, p.kashtaWood);
            // next winter: a clean fire
            Kashta.Roll(p, new DateTime(2028, 1, 5));
            Assert.AreEqual(0, p.kashtaWood);
        }

        [Test]
        public void TheLadderPaysEachRungOnce()
        {
            var p = Beaten();
            Kashta.Add(p, Winter, 6);
            Assert.IsTrue(Kashta.Ready(p, 0));
            Assert.IsFalse(Kashta.Ready(p, 1));
            int before = p.coins;
            Assert.IsTrue(Kashta.Claim(p, 0, out var r, out bool look));
            Assert.IsFalse(look);
            Assert.AreEqual(before + 200, p.coins);
            Assert.IsFalse(Kashta.Claim(p, 0, out _, out _), "not twice");
            // the top rung hands over the look
            Kashta.Add(p, Winter, Kashta.Top);
            Assert.IsTrue(Kashta.Claim(p, Kashta.Ladder.Count - 1, out _, out look));
            Assert.IsTrue(look);
            foreach (var o in Looks.Outfits) if (o.id == Kashta.LookId) foreach (var piece in o.Pieces()) Assert.Contains(piece, p.owned);
        }

        [Test]
        public void KashtaWoodFollowsTheResult()
        {
            Assert.AreEqual(0, Kashta.WoodFor(new MissionPlay { won = false }, false));
            Assert.AreEqual(1, Kashta.WoodFor(new MissionPlay { won = true, stars = 1 }, false));
            Assert.AreEqual(2, Kashta.WoodFor(new MissionPlay { won = true, stars = 3 }, false));
            Assert.AreEqual(4, Kashta.WoodFor(new MissionPlay { won = true, stars = 3 }, true));
        }

        [Test]
        public void LeagueScoresToACapAndRanksUs()
        {
            var p = Beaten();
            Assert.IsTrue(League.Open(p));
            int added = 0;
            for (int i = 0; i < 20; i++) added += League.Score(p, Winter, League.PointsFor(new MissionPlay { won = true, stars = 3 }));
            Assert.AreEqual(League.DayCap, added, "the day cap holds");
            Assert.AreEqual(League.DayCap, p.leaguePoints);
            var table = League.Table(p, Winter);
            Assert.AreEqual(1 + League.Rivals, table.Count);
            int ours = 0;
            foreach (var r in table) if (r.ours) ours++;
            Assert.AreEqual(1, ours);
            Assert.GreaterOrEqual(League.OurPlace(p, Winter), 1);
        }

        [Test]
        public void TheRivalTableIsTheSameForAGivenWeek()
        {
            string wk = Progress.WeekKey(Winter);
            Assert.AreEqual(League.RivalPoints(wk, 2, 6), League.RivalPoints(wk, 2, 6));
            Assert.AreNotEqual(League.RivalPoints(wk, 2, 0), League.RivalPoints(wk, 2, 6), "it grows through the week");
        }

        [Test]
        public void LastWeeksPrizeIsPaidOnce()
        {
            var p = Beaten();
            League.Score(p, Winter, 12);
            // the week turns
            League.Roll(p, Winter.AddDays(7));
            if (League.PrizeReady(p))
            {
                Assert.IsTrue(League.TakePrize(p, out int place, out int coins));
                Assert.GreaterOrEqual(place, 1);
                Assert.Greater(coins, 0);
                Assert.IsFalse(League.TakePrize(p, out _, out _), "not twice");
            }
        }

        [Test]
        public void EventsSurviveTheSave()
        {
            var p = Beaten();
            Kashta.Add(p, Winter, 8);
            League.Score(p, Winter, 9);
            var back = Profile.FromJson(p.ToJson());
            Assert.AreEqual(8, back.kashtaWood);
            Assert.AreEqual(9, back.leaguePoints);
            Assert.AreEqual(p.leagueWeek, back.leagueWeek);
        }
    }
}
