using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Merging the phone's save with the cloud copy (CloudSave): progress from both, the wallet from the newer.</summary>
    public class CloudSaveTests
    {
        [Test]
        public void ProgressFromBothPhonesIsKept()
        {
            var phone = new Profile { savedAt = 200 };
            phone.stars[1] = 3; phone.stars[2] = 1; phone.best[2] = 900;
            phone.owned.Add("thobe_navy"); phone.achieved.Add("first_win"); phone.tips.Add("numbers");
            var cloud = new Profile { savedAt = 100, allLevels = true, wins = 40, footballScene = true };
            cloud.stars[2] = 3; cloud.stars[5] = 2; cloud.best[2] = 1200;
            cloud.owned.Add("head_taqiyah"); cloud.achieved.Add("first_win"); cloud.tips.Add("goat");

            Assert.IsTrue(CloudSave.Merge(phone, cloud));
            Assert.AreEqual(3, phone.stars[1]);
            Assert.AreEqual(3, phone.stars[2], "the better of the two");
            Assert.AreEqual(2, phone.stars[5], "a level only beaten on the other phone");
            Assert.AreEqual(1200, phone.best[2]);
            CollectionAssert.AreEquivalent(new[] { "thobe_navy", "head_taqiyah" }, phone.owned);
            Assert.AreEqual(1, phone.achieved.Count, "an achievement on both phones is paid once");
            CollectionAssert.AreEquivalent(new[] { "numbers", "goat" }, phone.tips);
            Assert.IsTrue(phone.allLevels);
            Assert.IsTrue(phone.footballScene);
            Assert.AreEqual(40, phone.wins);
        }

        [Test]
        public void TheWalletAndOutfitComeWholeFromTheNewerCopy()
        {
            var phone = new Profile { savedAt = 100, coins = 500, thobe = "thobe_white" };
            phone.items[0] = 5;
            var cloud = new Profile { savedAt = 300, coins = 120, thobe = "thobe_navy" };
            cloud.items[0] = 1;
            CloudSave.Merge(phone, cloud);
            Assert.AreEqual(120, phone.coins, "the newer copy spent them: not paid twice");
            Assert.AreEqual(1, phone.items[0]);
            Assert.AreEqual("thobe_navy", phone.thobe);
            Assert.AreEqual(300, phone.savedAt);

            var older = new Profile { savedAt = 50, coins = 9999 };
            CloudSave.Merge(phone, older);
            Assert.AreEqual(120, phone.coins, "an older copy leaves the wallet alone");
        }

        [Test]
        public void EachPhoneKeepsItsOwnSettings()
        {
            var phone = new Profile { savedAt = 1, music = false, english = true };
            var cloud = new Profile { savedAt = 9, music = true, english = false };
            CloudSave.Merge(phone, cloud);
            Assert.IsFalse(phone.music);
            Assert.IsTrue(phone.english);
        }

        [Test]
        public void TheLaterDaysAndTheSameWeeksScoresAreKept()
        {
            var phone = new Profile { giftDay = "2026-11-14", giftStreak = 3, dailyDay = "2026-11-15", weekKey = "w46" };
            phone.weekScores.AddRange(new[] { 900, 500 });
            var cloud = new Profile { giftDay = "2026-11-15", giftStreak = 4, dailyDay = "2026-11-10", weekKey = "w46" };
            cloud.weekScores.AddRange(new[] { 700, 650, 600, 550 });
            CloudSave.Merge(phone, cloud);
            Assert.AreEqual("2026-11-15", phone.giftDay);
            Assert.AreEqual(4, phone.giftStreak, "the streak goes with its day");
            Assert.AreEqual("2026-11-15", phone.dailyDay);
            CollectionAssert.AreEqual(new[] { 900, 700, 650, 600, 550 }, phone.weekScores, "the same week: the top five of both");
        }

        [Test]
        public void NothingOrRubbishFromTheCloudChangesNothing()
        {
            var phone = new Profile { coins = 77 };
            phone.stars[1] = 2;
            Assert.IsFalse(CloudSave.Merge(phone, (string)null));
            Assert.IsFalse(CloudSave.Merge(phone, "not json"));
            Assert.IsFalse(CloudSave.Merge(phone, phone.ToJson()), "the same copy back changes nothing");
            Assert.AreEqual(77, phone.coins);
        }

        [Test]
        public void TheTimeOfTheLastChangeKeepsThroughTheSave()
        {
            var p = new Profile { savedAt = 1794700000 };
            Assert.AreEqual(1794700000, Profile.FromJson(p.ToJson()).savedAt);
        }
    }
}
