using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The map's goals banner (Goals) and trying a piece in a level before buying it (Progress.StartTrial).</summary>
    public class GoalTests
    {
        static Profile Beaten(int upTo, int stars = 3)
        {
            var p = new Profile();
            for (int i = 1; i <= upTo; i++) p.stars[i] = stars;
            return p;
        }

        [Test]
        public void TheBossShowsWhenItIsClose()
        {
            var p = Beaten(Chapters.Last(1) - 3);
            var g = Goals.For(p);
            Assert.AreEqual("الزعيم في المرحلة {0}", g[0].text);
            Assert.AreEqual(Chapters.Last(1), g[0].number);
            Assert.AreEqual(g[0].need - 3, g[0].have);
        }

        [Test]
        public void TheNextThingThatOpensAndAShortLevel()
        {
            var p = Beaten(5);
            p.stars[4] = 1;
            var g = Goals.For(p);
            var opens = g.Find(x => x.name != null);
            Assert.AreEqual(Progress.IntroLevel(Item.Shake), opens.number, "هزّ النخلة at level 8 comes first");
            var three = g.Find(x => x.text.StartsWith("جيب"));
            Assert.AreEqual(4, three.number);
            Assert.AreEqual(1, three.have);
        }

        [Test]
        public void NothingLeftAtTheEnd()
        {
            var g = Goals.For(Beaten(Chapters.Levels));
            Assert.IsTrue(g.TrueForAll(x => x.level == 0 || x.level <= Chapters.Levels));
        }

        [Test]
        public void ATrialIsWornForALevelThenPutBack()
        {
            var p = new Profile { sling = "sl_palm", weapon = Weapon.Ball };
            p.owned.Add("sl_palm");
            var gold = Looks.Find("sl_gold");
            Assert.IsTrue(Progress.StartTrial(p, gold));
            Assert.AreEqual("sl_gold", p.sling);
            Assert.AreEqual(Weapon.Sling, p.weapon);
            var saved = Profile.FromJson(p.ToJson());
            Assert.AreEqual("sl_palm", saved.sling, "a save taken mid-trial loads with his own piece back on");
            Assert.AreEqual(Weapon.Ball, saved.weapon);
            Assert.AreEqual(gold, Progress.EndTrial(p));
            Assert.AreEqual("sl_palm", p.sling);
            Assert.AreEqual(Weapon.Ball, p.weapon);
            Assert.IsNull(Progress.EndTrial(p), "nothing to end twice");
            Assert.IsFalse(Progress.StartTrial(p, Looks.Find("sl_palm")), "owned already");
        }
    }
}
