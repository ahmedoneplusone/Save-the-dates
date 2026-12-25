using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>رؤيا (update 1.7): her own wardrobe and tools beside حمودي's, kept through the save and the cloud.</summary>
    public class RoyaTests
    {
        [Test]
        public void EachKidHasTheirOwnShelvesAndTheSharedOnesAreOnBoth()
        {
            foreach (var l in Looks.OnShelf(Shelf.Thobe, Hero.Roya)) StringAssert.StartsWith("rdress_", l.id);
            foreach (var l in Looks.OnShelf(Shelf.Thobe)) StringAssert.StartsWith("thobe_", l.id);
            Assert.AreEqual(6, Looks.OnShelf(Shelf.Hair, Hero.Roya).Count);
            Assert.AreEqual(7, Looks.OnShelf(Shelf.Head, Hero.Roya).Count);
            Assert.AreEqual(Looks.OnShelf(Shelf.Glasses).Count, Looks.OnShelf(Shelf.Glasses, Hero.Roya).Count);
            Assert.AreEqual(1, Looks.OnShelf(Shelf.Weapon, Hero.Roya).Count, "her مهفّة");
            Assert.AreEqual(1, Looks.OnShelf(Shelf.Bow, Hero.Roya).Count, "her الخذروف");
            Assert.AreEqual(6, Looks.OutfitsFor(Hero.Roya).Count);
            foreach (var o in Looks.OutfitsFor(Hero.Roya))
                foreach (var id in o.Pieces()) Assert.IsNotNull(Looks.Find(id), id);
        }

        [Test]
        public void HerFreePiecesAreOwnedFromTheStart()
        {
            var p = new Profile();
            foreach (var id in new[] { Looks.RoyaDress, Looks.RoyaHead, Looks.RoyaHair, Looks.RoyaWeapon, "rhead_none" })
                Assert.IsTrue(p.Owns(Looks.Find(id)), id);
        }

        [Test]
        public void SwitchingKidsSwitchesTheLookAndTheWeapon()
        {
            var p = new Profile { thobe = "thobe_navy", sling = "sl_gold", bow = "bow_falcon", weapon = Weapon.Bow };
            Assert.AreEqual("thobe_navy", p.Wearing().thobe);
            Assert.AreEqual("bow_falcon", p.WeaponLook(Weapon.Bow));
            p.hero = Hero.Roya;
            Assert.AreEqual(Looks.RoyaDress, p.Wearing().thobe);
            Assert.AreEqual(Looks.RoyaHair, p.Equipped(Shelf.Hair));
            Assert.IsFalse(p.HasBow, "she has no bow");
            Assert.AreEqual(Looks.RoyaWeapon, p.WeaponLook(Weapon.Bow));
            p.hero = Hero.Hamoudi;
            Assert.IsTrue(p.HasBow);
        }

        [Test]
        public void HerPiecesGoOnHerAndSharedOnesOnWhoeverIsPlayed()
        {
            var p = new Profile { hero = Hero.Hamoudi };
            p.Equip(Looks.Find("rdress_teal"));
            Assert.AreEqual("rdress_teal", p.rDress);
            Assert.AreEqual(Looks.DefaultThobe, p.thobe, "his thobe stays");
            p.Equip(Looks.Find("glasses_sun"));
            Assert.AreEqual("glasses_sun", p.glasses);
            Assert.AreEqual(Looks.DefaultGlasses, p.rGlasses);
            p.hero = Hero.Roya;
            p.Equip(Looks.Find("glasses_round"));
            Assert.AreEqual("glasses_round", p.rGlasses);
            Assert.AreEqual("glasses_sun", p.glasses);
            p.weapon = Weapon.Ball;
            p.Equip(Looks.Find("rw_fan"));
            Assert.AreEqual("rw_fan", p.rWeapon);
            Assert.AreEqual(Weapon.Sling, p.weapon, "a new tool is what she plays with");
        }

        [Test]
        public void KeptThroughTheSaveAndUnownedPiecesFallBack()
        {
            var p = new Profile { hero = Hero.Roya, rDress = "rdress_sadu", rHair = "rhair_bun", rHead = "rhead_garangao", rGlasses = "glasses_stars", rBow = "rw_top" };
            p.owned.AddRange(new[] { "rdress_sadu", "rhair_bun", "rhead_garangao", "glasses_stars", "rw_top" });
            var b = Profile.FromJson(p.ToJson());
            Assert.AreEqual(Hero.Roya, b.hero);
            Assert.AreEqual("rdress_sadu", b.rDress);
            Assert.AreEqual("rhair_bun", b.rHair);
            Assert.AreEqual("rhead_garangao", b.rHead);
            Assert.AreEqual("glasses_stars", b.rGlasses);
            Assert.AreEqual("rw_top", b.rBow, "her khathrouf is kept");

            p.owned.Clear();
            var c = Profile.FromJson(p.ToJson());
            Assert.AreEqual(Looks.RoyaDress, c.rDress, "not bought: back to her free one");
            Assert.AreEqual("", c.rBow, "not bought: she has no khathrouf");
            var d = Profile.FromJson("{\"rDress\":\"thobe_navy\"}");
            Assert.AreEqual(Looks.RoyaDress, d.rDress, "his thobe is not hers");
            Assert.AreEqual(Hero.Hamoudi, d.hero, "an old save plays حمودي");
        }

        [Test]
        public void TheHairShowsUnderAllButTheShaylaAndTheBukhnaq()
        {
            Assert.IsTrue(Looks.RoyaHairShows("rhead_none"));
            Assert.IsTrue(Looks.RoyaHairShows("rhead_garangao"));
            Assert.IsFalse(Looks.RoyaHairShows("rhead_shayla"));
            Assert.IsFalse(Looks.RoyaHairShows("rhead_shayla_white"));
            Assert.IsFalse(Looks.RoyaHairShows("rhead_bukhnaq"));
        }

        [Test]
        public void BuyingHerOutfitDressesHer()
        {
            var p = new Profile { coins = 5000, hero = Hero.Roya };
            var o = Looks.OutfitsFor(Hero.Roya).Find(x => x.id == "r_school");
            Assert.IsTrue(Progress.Buy(p, o));
            Assert.AreEqual("rdress_teal", p.rDress);
            Assert.AreEqual("rhair_ponytail", p.rHair);
            Assert.AreEqual("glasses_round", p.rGlasses);
            Assert.AreEqual(Looks.DefaultThobe, p.thobe);
        }
    }
}
