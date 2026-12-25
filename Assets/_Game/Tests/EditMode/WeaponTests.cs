using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The نبّاطات, bows and حصى of محل الشكل (looks only), the weapon choice on the level card, and the save.</summary>
    public class WeaponTests
    {
        static readonly Weapon[] All = { Weapon.Sling, Weapon.Bow, Weapon.Ball };

        [Test]
        public void PebbleLevelsUseTheSlingshotAndLaterLevelsThePlayersChoice()
        {
            foreach (var w in All) Assert.AreEqual(Weapon.Sling, GearRules.WeaponFor(Gear.Pebbles, w), w.ToString());
            foreach (var g in new[] { Gear.Football, Gear.Twin, Gear.Ember, Gear.Rocket })
                foreach (var w in All)
                    Assert.AreEqual(w, GearRules.WeaponFor(g, w), g + " " + w);
        }

        [Test]
        public void TheWeaponButtonGoesRoundSlingshotBowAndBallAndSkipsTheBowUntilOneIsBought()
        {
            Assert.AreEqual(Weapon.Bow, GearRules.NextWeapon(Weapon.Sling, true));
            Assert.AreEqual(Weapon.Ball, GearRules.NextWeapon(Weapon.Bow, true));
            Assert.AreEqual(Weapon.Sling, GearRules.NextWeapon(Weapon.Ball, true));
            Assert.AreEqual(Weapon.Ball, GearRules.NextWeapon(Weapon.Sling, false));
            Assert.AreEqual(Weapon.Sling, GearRules.NextWeapon(Weapon.Ball, false));
            Assert.AreEqual(Weapon.Ball, GearRules.NextWeapon(Weapon.Bow, false));
            Assert.AreEqual(0, (int)Weapon.Sling, "old saves keep their numbers");
            Assert.AreEqual(1, (int)Weapon.Ball);
        }

        [Test]
        public void TheSlingshotAndTheBowAreTwoWeaponsThatShareTheAmmoStyleAndSurviveTheSave()
        {
            var p = new Profile();
            Assert.AreEqual(Looks.DefaultWeapon, p.sling);
            Assert.IsFalse(p.HasBow, "no bow until one is bought");
            Assert.AreEqual(Looks.DefaultWeapon, p.WeaponLook(Weapon.Bow), "no bow: drawn as his نبّاطة");
            Assert.AreEqual(Looks.DefaultAmmo, p.ammo);
            Assert.AreEqual(Weapon.Sling, p.weapon);
            p.owned.Add("sl_gold");
            p.owned.Add("bow_warrior");
            p.owned.Add("rk_meteor");
            p.weapon = Weapon.Ball;
            p.Equip(Looks.Find("sl_gold"));
            Assert.AreEqual(Weapon.Sling, p.weapon, "what he equips in السلاح is what he plays with");
            p.Equip(Looks.Find("bow_warrior"));
            Assert.AreEqual(Weapon.Bow, p.weapon);
            Assert.AreEqual("sl_gold", p.sling, "the bow does not take the نبّاطة's place");
            p.Equip(Looks.Find("rk_meteor"));
            Assert.AreEqual(Weapon.Bow, p.weapon, "a حصى style goes with both, so the weapon stays");
            Assert.AreEqual("bow_warrior", p.WeaponLook(Weapon.Bow));
            Assert.AreEqual("sl_gold", p.WeaponLook(Weapon.Sling));
            var q = Profile.FromJson(p.ToJson());
            Assert.AreEqual(Weapon.Bow, q.weapon);
            Assert.AreEqual("sl_gold", q.sling);
            Assert.AreEqual("bow_warrior", q.bow);
            Assert.AreEqual("rk_meteor", q.ammo);
            Assert.AreEqual("sl_gold", q.Equipped(Shelf.Weapon));
            Assert.AreEqual("bow_warrior", q.Equipped(Shelf.Bow));
            Assert.AreEqual("rk_meteor", q.Equipped(Shelf.Ammo));
            q.Equip(Looks.Find(Looks.DefaultBall));
            Assert.AreEqual(Weapon.Ball, q.weapon, "a ball skin: the football");
            Assert.AreEqual(Weapon.Ball, Profile.FromJson(q.ToJson()).weapon);
        }

        [Test]
        public void ABowWornInTheSlingshotsPlaceBeforeUpdate16BecomesHisBow()
        {
            // a save from 1.5 or before: the bow was a look of the نبّاطة, kept in "sling"
            var old = new Profile { sling = "bow_falcon", weapon = Weapon.Sling };
            old.owned.AddRange(new[] { "sl_neon", "sl_palm", "bow_falcon" });
            var q = Profile.FromJson(old.ToJson());
            Assert.AreEqual("bow_falcon", q.bow);
            Assert.AreEqual("sl_palm", q.sling, "his نبّاطة is the last one he bought");
            Assert.AreEqual(Weapon.Bow, q.weapon, "he played with the bow, so he still does");

            var ball = new Profile { sling = "bow_falcon", weapon = Weapon.Ball };
            ball.owned.Add("bow_falcon");
            var r = Profile.FromJson(ball.ToJson());
            Assert.AreEqual("bow_falcon", r.bow);
            Assert.AreEqual(Looks.DefaultWeapon, r.sling, "no نبّاطة bought: the free one");
            Assert.AreEqual(Weapon.Ball, r.weapon, "he played with the football: that stays");
            Assert.AreEqual(r.ToJson(), Profile.FromJson(r.ToJson()).ToJson(), "loading it again changes nothing");

            // bought a bow, then went back to a نبّاطة: the bow is still his, and he plays with the نبّاطة
            var back = new Profile { sling = "sl_neon", weapon = Weapon.Sling };
            back.owned.AddRange(new[] { "bow_bedouin", "sl_neon" });
            var s = Profile.FromJson(back.ToJson());
            Assert.AreEqual("bow_bedouin", s.bow);
            Assert.AreEqual("sl_neon", s.sling);
            Assert.AreEqual(Weapon.Sling, s.weapon);
            Assert.AreEqual(Weapon.Bow, GearRules.NextWeapon(s.weapon, s.HasBow), "the bow is in the round");
        }

        [Test]
        public void ALookNotBoughtOrNotOnItsShelfFallsBackToTheFreeOne()
        {
            // not bought, or on the wrong shelf; and the bow picked with no bow to play
            var p = new Profile { sling = "bow_warrior", bow = "sl_gold", ammo = "sl_gold", weapon = Weapon.Bow };
            var q = Profile.FromJson(p.ToJson());
            Assert.AreEqual(Looks.DefaultWeapon, q.sling);
            Assert.AreEqual("", q.bow);
            Assert.IsFalse(q.HasBow);
            Assert.AreEqual(Looks.DefaultAmmo, q.ammo);
            Assert.AreEqual(Weapon.Sling, q.weapon, "no bow: the نبّاطة");
            var bad = Profile.FromJson(new Profile { weapon = Weapon.Ball }.ToJson().Replace("\"Ball\"", "\"7\""));
            Assert.AreEqual(Weapon.Sling, bad.weapon, "a weapon that does not exist: the نبّاطة");
        }

        [Test]
        public void TheCatalogHasFreeDefaultsBowsAtTheTopAndAWeaponForEveryShelfItem()
        {
            var slings = Looks.OnShelf(Shelf.Weapon);
            var bows = Looks.OnShelf(Shelf.Bow);
            var ammo = Looks.OnShelf(Shelf.Ammo);
            Assert.AreEqual(11, slings.Count, "11 slingshots");
            Assert.AreEqual(4, bows.Count, "4 bows, a weapon of their own");
            Assert.AreEqual(12, ammo.Count, "12 حصى styles");
            Assert.AreEqual(0, Looks.Find(Looks.DefaultWeapon).price);
            Assert.AreEqual(0, Looks.Find(Looks.DefaultAmmo).price);
            Assert.AreEqual("", Looks.Default(Shelf.Bow), "no free bow");
            Assert.IsTrue(new Profile().Owns(Looks.Find(Looks.DefaultWeapon)));
            int maxSling = 0, minBow = int.MaxValue, maxBow = 0;
            string top = null;
            var ids = new HashSet<string>();
            var weapons = new List<Look>(slings);
            weapons.AddRange(bows);
            foreach (var w in weapons)
            {
                Assert.IsTrue(ids.Add(w.id), "duplicate " + w.id);
                Assert.IsTrue(w.id.StartsWith(w.shelf == Shelf.Bow ? "bow_" : "sl_"), w.id);
                Assert.AreEqual(w.shelf == Shelf.Bow, Looks.IsBow(w.id), w.id);
                Assert.IsTrue(Looks.IsWeaponShelf(w.shelf), w.id);
                Assert.AreEqual("weapons/" + w.id, Looks.WeaponIcon(w.id));
                if (Looks.IsBow(w.id)) { minBow = System.Math.Min(minBow, w.price); if (w.price > maxBow) { maxBow = w.price; top = w.id; } }
                else maxSling = System.Math.Max(maxSling, w.price);
            }
            Assert.Less(maxSling, minBow, "every bow costs more than every slingshot");
            Assert.AreEqual("bow_warrior", top, "the small combat bow is the top-priced");
            foreach (var a in ammo) Assert.IsTrue(a.id.StartsWith("rk_") && ids.Add(a.id), a.id);
            Assert.IsFalse(Looks.IsBow(null));
            Assert.IsFalse(Looks.IsWeaponShelf(Shelf.Ammo));
            Assert.AreEqual("weapons/" + Looks.DefaultWeapon, Looks.WeaponIcon("rk_plain"), "not a weapon: the default's picture");
            Assert.AreEqual(Looks.ShelfNames.Length, System.Enum.GetValues(typeof(Shelf)).Length, "a name for every shelf");
        }
    }
}
