using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>«حارتي» (Alley): buying pieces with dates, and it sticks across a save.</summary>
    public class AlleyTests
    {
        static Profile Rich()
        {
            var p = new Profile();
            for (int i = 1; i <= Alley.OpenAfter; i++) p.stars[i] = 1;
            p.coins = 100000;
            return p;
        }

        [Test]
        public void BuyingAPieceSpendsDatesAndSticks()
        {
            var p = Rich();
            Assert.IsTrue(Alley.Open(p));
            var piece = Alley.Pieces[0];
            int before = p.coins;
            Assert.IsTrue(Alley.Buy(p, piece));
            Assert.AreEqual(before - piece.price, p.coins);
            Assert.IsTrue(Alley.Owns(p, piece));
            Assert.IsFalse(Alley.Buy(p, piece), "not twice");
            Assert.AreEqual(1, Alley.Built(p));
            var back = Profile.FromJson(p.ToJson());
            Assert.IsTrue(Alley.Owns(back, piece));
        }

        [Test]
        public void ShortOnDatesBuysNothing()
        {
            var p = Rich();
            p.coins = 0;
            Assert.IsFalse(Alley.Buy(p, Alley.Pieces[0]));
            Assert.AreEqual(0, Alley.Built(p));
        }

        [Test]
        public void EveryPieceNameHasEnglish()
        {
            Loc.En = true;
            try { foreach (var pc in Alley.Pieces) Assert.AreNotEqual(pc.name, Loc.T(pc.name), pc.id); }
            finally { Loc.En = false; }
        }
    }
}
