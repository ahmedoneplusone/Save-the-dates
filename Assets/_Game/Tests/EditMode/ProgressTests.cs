using System;
using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The save file, the no-purchase economy and the map's progress rules.</summary>
    public class ProgressTests
    {
        [Test]
        public void ProfileSurvivesTheRoundTripAndBadData()
        {
            var p = new Profile { coins = 1234, gear = Gear.Twin, music = false, giftDay = "2026-11-07", chests = 2, lastLevel = 40 };
            p.stars[1] = 3; p.stars[2] = 2; p.best[2] = 9876;
            p.items[(int)Item.Slipper] = 4;
            p.boosts[(int)Boost.Sack] = 1;
            p.owned.Add("thobe_navy");
            p.thobe = "thobe_navy";
            var q = Profile.FromJson(p.ToJson());
            Assert.AreEqual(1234, q.coins);
            Assert.AreEqual(Gear.Twin, q.gear);
            Assert.IsFalse(q.music);
            Assert.AreEqual(3, q.stars[1]);
            Assert.AreEqual(9876, q.best[2]);
            Assert.AreEqual(4, q.items[(int)Item.Slipper]);
            Assert.AreEqual(1, q.boosts[(int)Boost.Sack]);
            Assert.AreEqual("thobe_navy", q.thobe);
            Assert.AreEqual(40, q.lastLevel);

            // a broken or hand-edited file never crashes and never hands out what was not bought
            var bad = Profile.FromJson("{\"coins\":-5,\"stars\":[0,9,\"x\"],\"thobe\":\"thobe_green\",\"owned\":[\"nope\"]}");
            Assert.AreEqual(0, bad.coins);
            Assert.AreEqual(3, bad.stars[1]);
            Assert.AreEqual(Looks.DefaultThobe, bad.thobe, "wearing a thobe you do not own falls back to white");
            Assert.AreEqual(0, bad.owned.Count);
            Assert.AreEqual(0, Profile.FromJson("not json").coins);
        }

        [Test]
        public void TheKidStandsOnTheFirstUnbeatenLevelAndStarsNeverGate()
        {
            var p = new Profile();
            Assert.AreEqual(1, Progress.Current(p));
            p.stars[1] = 1; p.stars[2] = 1;
            Assert.AreEqual(3, Progress.Current(p));
            Assert.IsTrue(Progress.IsOpen(p, 3));
            Assert.IsFalse(Progress.IsOpen(p, 4));
            for (int i = 1; i <= Profile.MaxLevel; i++) p.stars[i] = 1;
            Assert.AreEqual(Profile.MaxLevel, Progress.Current(p));
            Assert.IsTrue(Progress.AllBeaten(p));
        }

        [Test]
        public void GearOpensWithProgressOnly()
        {
            var p = new Profile();
            Assert.AreEqual(Gear.Pebbles, Progress.GearFor(p, 1));
            for (int i = 1; i <= 3; i++) p.stars[i] = 1;
            Assert.AreEqual(Gear.Football, Progress.GearFor(p, 4));
            p.gear = Gear.Rocket;
            Assert.AreEqual(Gear.Football, Progress.GearFor(p, 4), "a ball that is not open yet falls back to the football");
            Assert.AreEqual(Gear.Pebbles, Progress.GearFor(p, 2), "replays of 1–3 keep the نبّاطة");
            for (int i = 1; i <= 66; i++) p.stars[i] = 1;          // through the boss of chapter 3
            Assert.IsTrue(Progress.GearOpen(p, Gear.Rocket));
            Assert.AreEqual(Gear.Football, Progress.GearFor(p, 67), "an open special shot with none left: the plain shot");
            p.specials[Progress.SpecialIndex(Gear.Rocket)] = 1;
            Assert.AreEqual(Gear.Rocket, Progress.GearFor(p, 67));
            Assert.AreEqual(Gear.Twin, Progress.GearUnlockedBy(16));
            Assert.AreEqual(Gear.Football, Progress.GearUnlockedBy(3));
            Assert.IsNull(Progress.GearUnlockedBy(17));
        }

        [Test]
        public void SpecialShotsAreAStockUsedOnePerLevel()
        {
            var p = new Profile();
            for (int i = 1; i <= 15; i++) p.stars[i] = 1;
            Assert.IsFalse(Progress.GearOpen(p, Gear.Twin));
            Progress.RecordWin(p, 16, 3, 9000, 30);                  // the first boss opens the twin, with a starter supply
            Assert.IsTrue(Progress.GearOpen(p, Gear.Twin));
            Assert.AreEqual(Progress.StarterSupply, Progress.SpecialsLeft(p, Gear.Twin));
            Progress.RecordWin(p, 16, 3, 9500, 30);
            Assert.AreEqual(Progress.StarterSupply, Progress.SpecialsLeft(p, Gear.Twin), "the starter supply comes once");
            p.gear = Gear.Twin;
            Assert.AreEqual(Gear.Twin, Progress.GearFor(p, 17));
            for (int k = 0; k < Progress.StarterSupply; k++) Assert.IsTrue(Progress.UseSpecial(p, Gear.Twin));
            Assert.IsFalse(Progress.UseSpecial(p, Gear.Twin));
            Assert.AreEqual(Gear.Football, Progress.GearFor(p, 17), "none left: the level card starts on the plain shot");
            p.coins = Progress.SpecialPrice - 1;
            Assert.IsFalse(Progress.Buy(p, Gear.Twin));
            p.coins = Progress.SpecialPrice;
            Assert.IsTrue(Progress.Buy(p, Gear.Twin));
            Assert.AreEqual(1, Progress.SpecialsLeft(p, Gear.Twin));
            Assert.AreEqual(0, p.coins);
            Assert.IsFalse(Progress.Buy(p, Gear.Football), "the plain shot is free");
            Assert.IsFalse(Progress.UseSpecial(p, Gear.Football));
            var q = Profile.FromJson(p.ToJson());
            Assert.AreEqual(1, Progress.SpecialsLeft(q, Gear.Twin), "the stock is saved");
        }

        [Test]
        public void SavesFromBeforeTheStockGetAStarterSupplyOfWhatIsOpen()
        {
            var p = new Profile();
            for (int i = 1; i <= 41; i++) p.stars[i] = 1;              // the twin and the ember are open, nothing given yet
            var q = Profile.FromJson(p.ToJson());
            Assert.AreEqual(Progress.StarterSupply, Progress.SpecialsLeft(q, Gear.Twin));
            Assert.AreEqual(Progress.StarterSupply, Progress.SpecialsLeft(q, Gear.Ember));
            Assert.AreEqual(0, Progress.SpecialsLeft(q, Gear.Rocket));
            Progress.UseSpecial(q, Gear.Twin);
            var again = Profile.FromJson(q.ToJson());
            Assert.AreEqual(Progress.StarterSupply - 1, Progress.SpecialsLeft(again, Gear.Twin), "given once, not on every load");
        }

        [Test]
        public void ChestsAndGiftsHoldSpecialShotsOnceOneIsOpen()
        {
            var p = new Profile();
            Assert.AreEqual(3, Progress.ChestContents(p).Count);
            Assert.IsFalse(System.Array.Exists(Progress.GiftBoxes(10, p), r => r.kind == RewardKind.Special));
            for (int i = 1; i <= 16; i++) p.stars[i] = 1;
            var chest = Progress.ChestContents(p);
            Assert.AreEqual(4, chest.Count);
            Assert.AreEqual(RewardKind.Special, chest[3].kind);
            Assert.AreEqual((int)Gear.Twin, chest[3].index);
            Assert.AreEqual(1, System.Array.FindAll(Progress.GiftBoxes(10, p), r => r.kind == RewardKind.Special).Length);
            Assert.AreEqual(9, Progress.GiftBoxes(10, p).Length);
            int before = Progress.SpecialsLeft(p, Gear.Twin);
            Progress.Apply(p, Reward.OfSpecial(Gear.Twin, 2));
            Assert.AreEqual(before + 2, Progress.SpecialsLeft(p, Gear.Twin));
        }

        [Test]
        public void BoostNamesFollowTheWeapon()
        {
            Assert.AreEqual("كيس الكور", Progress.BoostName(Boost.Sack, Weapon.Ball));
            Assert.AreEqual("كيس الحصى", Progress.BoostName(Boost.Sack, Weapon.Sling));
            Assert.AreEqual("جعبة السهام", Progress.BoostName(Boost.Sack, Weapon.Bow));
            Assert.AreEqual("الجزمة الذهبية", Progress.BoostName(Boost.Boots, Weapon.Ball));
            Assert.AreEqual("المطّاط الذهبي", Progress.BoostName(Boost.Boots, Weapon.Sling));
            Assert.AreEqual("الوتر الذهبي", Progress.BoostName(Boost.Boots, Weapon.Bow));
            Assert.AreEqual("النظارة الشمسية", Progress.BoostName(Boost.Sunglasses, Weapon.Bow));
            // the special shots too: حصى from the نبّاطة, arrows from the bow, balls from the football
            Assert.AreEqual("حصاة التوأم", Progress.GearName(Gear.Twin, Weapon.Sling));
            Assert.AreEqual("سهم التوأم", Progress.GearName(Gear.Twin, Weapon.Bow));
            Assert.AreEqual("كورة التوأم", Progress.GearName(Gear.Twin, Weapon.Ball));
            Assert.AreEqual("الحصى", Progress.GearName(Gear.Pebbles, Weapon.Bow), "the pebble levels are always the نبّاطة");
            var p = new Profile();
            p.owned.Add("bow_crescent");
            p.Equip(Looks.Find("bow_crescent"));
            Assert.AreEqual("جعبة السهام", Progress.BoostName(Boost.Sack, p), "outside a level: the weapon he plays with");
            p.weapon = Weapon.Sling;
            Assert.AreEqual("كيس الحصى", Progress.BoostName(Boost.Sack, p), "he has a bow, but plays with the نبّاطة");
        }

        [Test]
        public void HerTopNeverGetsTheBowsBoosts()
        {
            // the خذروف sits in the bow slot, but it has no bowstring and no quiver
            Assert.AreEqual("كيس الخذاريف", Progress.BoostName(Boost.Sack, Weapon.Bow, Hero.Roya));
            Assert.AreEqual("الخيط الذهبي", Progress.BoostName(Boost.Boots, Weapon.Bow, Hero.Roya));
            Assert.AreEqual("المهفّة الذهبية", Progress.BoostName(Boost.Boots, Weapon.Sling, Hero.Roya));
            Assert.AreEqual("كيس الحصى", Progress.BoostName(Boost.Sack, Weapon.Sling, Hero.Roya));
            Assert.AreEqual("الخذاريف", Progress.GearName(Gear.Football, Weapon.Bow, Hero.Roya));
            var p = new Profile { hero = Hero.Roya };
            p.owned.Add("rw_top");
            p.Equip(Looks.Find("rw_top"));
            Assert.AreEqual(Weapon.Bow, p.weapon);
            Assert.AreEqual("كيس الخذاريف", Progress.BoostName(Boost.Sack, p));
            StringAssert.DoesNotContain("سه", Progress.BoostHelp(Boost.Sack, p), "no arrows in her help text");
        }

        [Test]
        public void FirstClearsPayMoreAsLevelsGoOnAndReplaysOnlyPayForNewStars()
        {
            var p = new Profile();
            var a = Progress.RecordWin(p, 10, 1, 5000, 20);
            Assert.IsTrue(a.firstClear);
            Assert.AreEqual(Scoring.LevelReward(10, 1), a.levelCoins);
            Assert.AreEqual(20, a.dateCoins);
            int afterFirst = p.coins;
            var b = Progress.RecordWin(p, 10, 1, 4000, 10);
            Assert.AreEqual(0, b.levelCoins + b.starCoins);
            Assert.AreEqual(afterFirst + 10, p.coins);
            var c = Progress.RecordWin(p, 10, 3, 9000, 0);
            Assert.AreEqual(20, c.starCoins);
            Assert.IsTrue(c.newBest);
            Assert.IsTrue(c.hasBonus, "the first 3-star clear gives a random item");
            Assert.AreEqual(1, p.items[c.bonus.index]);
            var d = Progress.RecordWin(p, 10, 3, 100, 0);
            Assert.IsFalse(d.hasBonus);
            Assert.AreEqual(3, p.stars[10]);
            Assert.AreEqual(9000, p.best[10]);
            Assert.Greater(Scoring.LevelReward(100, 1), Scoring.LevelReward(10, 1), "coin rewards grow with the level number");
            Assert.AreEqual(7, Progress.RecordLoss(p, 7));
        }

        [Test]
        public void TheFirstWinOfEachDayPaysExtraOnce()
        {
            var p = new Profile();
            var morning = new DateTime(2026, 11, 7, 8, 30, 0);
            var a = Progress.RecordWin(p, 1, 2, 100, 5, morning);
            Assert.AreEqual(Progress.FirstWinCoins, a.dayCoins);
            Assert.AreEqual(a.levelCoins + a.dateCoins + Progress.FirstWinCoins, a.Total);
            var b = Progress.RecordWin(p, 2, 2, 100, 5, morning.AddHours(12));
            Assert.AreEqual(0, b.dayCoins, "only the first win of the day pays it");
            var c = Progress.RecordWin(p, 0, 1, 100, 0, morning.AddDays(1));
            Assert.AreEqual(Progress.FirstWinCoins, c.dayCoins, "a new day pays again, تحدي اليوم counts too");
            Assert.AreEqual(a.Total + b.Total + c.Total, p.coins);
            Assert.AreEqual(0, Progress.RecordWin(new Profile(), 1, 1, 0, 0).dayCoins, "without a date there is no day bonus");

            var q = Profile.FromJson(p.ToJson());
            Assert.AreEqual(p.winDay, q.winDay);
        }

        [Test]
        public void ItemsAndBoostsArriveWithAStarterSupplyOnce()
        {
            var p = new Profile();
            Assert.AreEqual(0, Progress.Introduce(p, 7).Count);
            var got = Progress.Introduce(p, 8);
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual(3, p.items[(int)Item.Shake]);
            Assert.AreEqual(0, Progress.Introduce(p, 8).Count, "only once");
            Progress.Introduce(p, 30);
            foreach (Item i in Enum.GetValues(typeof(Item))) Assert.IsTrue(Progress.ItemOpen(p, i));
            foreach (Boost b in Enum.GetValues(typeof(Boost))) Assert.IsTrue(Progress.BoostOpen(p, b));
            Assert.AreEqual(3, p.boosts[(int)Boost.Boots]);
        }

        [Test]
        public void ShopSpendsOnlyCoinsYouHave()
        {
            var p = new Profile { coins = 100 };
            Assert.IsFalse(Progress.Buy(p, Item.Watermelon));
            Assert.AreEqual(100, p.coins);
            p.coins = 1000;
            Assert.IsTrue(Progress.Buy(p, Item.Watermelon));
            Assert.AreEqual(1000 - Progress.Price(Item.Watermelon), p.coins);
            var navy = Looks.Find("thobe_navy");
            Assert.IsTrue(Progress.Buy(p, navy));
            int left = p.coins;
            Assert.IsTrue(Progress.Buy(p, navy), "owned looks cost nothing again");
            Assert.AreEqual(left, p.coins);
            var outfit = Array.Find(Looks.Outfits, o => o.id == "captain");
            int missing = Looks.MissingPrice(p, outfit);
            Assert.AreEqual(Looks.Find("glasses_color").price + Looks.Find("hair_spiky").price, missing, "the navy thobe is already owned");
            p.coins = missing - 1;
            Assert.IsFalse(Progress.Buy(p, outfit), "all or nothing");
            Assert.AreEqual("hair_kadash", p.hair);
            p.coins = missing;
            Assert.IsTrue(Progress.Buy(p, outfit));
            Assert.AreEqual(0, p.coins);
            Assert.AreEqual("hair_spiky", p.hair);
            Assert.IsFalse(Progress.UseItem(p, Item.Slipper));
        }

        [Test]
        public void ChestsOpenEveryTwentyStarsAndShowWhatIsInside()
        {
            var p = new Profile();
            for (int i = 1; i <= 6; i++) p.stars[i] = 3;
            Assert.IsFalse(Progress.ChestReady(p));
            Assert.AreEqual((18, 20), Progress.ChestMeter(p));
            p.stars[7] = 2;
            Assert.IsTrue(Progress.ChestReady(p));
            var shown = Progress.ChestContents(0);
            int coins = p.coins;
            var got = Progress.OpenChest(p);
            Assert.AreEqual(shown.Count, got.Count);
            for (int k = 0; k < got.Count; k++) Assert.AreEqual(shown[k].ToString(), got[k].ToString(), "what you see is what you get");
            Assert.AreEqual(coins + shown[0].amount, p.coins);
            Assert.IsFalse(Progress.ChestReady(p));
            Assert.AreEqual(0, Progress.OpenChest(p).Count);
        }

        [Test]
        public void TheDailyGiftOpensOnceADayAndIsTheSameForEveryone()
        {
            var day = new DateTime(2026, 11, 7);
            var a = Progress.GiftBoxes(Progress.DayNumber(day));
            var b = Progress.GiftBoxes(Progress.DayNumber(day));
            Assert.AreEqual(9, a.Length);
            for (int i = 0; i < 9; i++) Assert.AreEqual(a[i].ToString(), b[i].ToString());
            var p = new Profile();
            Assert.IsTrue(Progress.GiftReady(p, Progress.DayKey(day)));
            var r = Progress.ClaimGift(p, day, 4);
            Assert.AreEqual(a[4].ToString(), r.ToString());
            Assert.IsFalse(Progress.GiftReady(p, Progress.DayKey(day)));
            Assert.AreEqual(0, Progress.ClaimGift(p, day, 2).amount, "a second pick the same day gives nothing");
            Assert.IsTrue(Progress.GiftReady(p, Progress.DayKey(day.AddDays(1))));
        }

        [Test]
        public void TheDailyChallengeOpensAtLevelTwentyAndPaysOnceADay()
        {
            var p = new Profile();
            for (int i = 1; i <= 18; i++) p.stars[i] = 1;
            Assert.IsFalse(Progress.DailyOpen(p));
            p.stars[19] = 1;
            Assert.IsTrue(Progress.DailyOpen(p));
            var day = new DateTime(2026, 11, 7);
            Assert.AreEqual(3, Progress.RecordDailyWin(p, day).Count);
            Assert.AreEqual(0, Progress.RecordDailyWin(p, day).Count);
            Assert.IsTrue(Progress.DailyDone(p, Progress.DayKey(day)));
        }
    }
}
