using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The chapters: a short free first one (15 levels and its boss), then four of 24 levels and a boss.</summary>
    public class ChaptersTests
    {
        [Test]
        public void TheFirstChapterIsFifteenLevelsAndABoss()
        {
            Assert.AreEqual(116, Chapters.Levels);
            Assert.AreEqual(116, Profile.MaxLevel);
            for (int id = 1; id <= 16; id++) Assert.AreEqual(1, Chapters.Of(id));
            Assert.IsFalse(Chapters.IsBoss(15));
            Assert.IsTrue(Chapters.IsBoss(16));
            Assert.AreEqual(2, Chapters.Of(17));
            Assert.AreEqual(17, Chapters.First(2));
            Assert.AreEqual(41, Chapters.Last(2));
            Assert.IsTrue(Chapters.IsBoss(41));
            Assert.IsTrue(Chapters.IsBoss(116));
            Assert.AreEqual(5, Chapters.Of(116));
            Assert.AreEqual(1, Chapters.Local(17));
            Assert.AreEqual(25, Chapters.Local(41));
        }

        [Test]
        public void EveryLevelPlaysItsOwnFileAndBossesPlayBossFiles()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int id = 1; id <= Chapters.Levels; id++)
            {
                int file = Chapters.Source(id);
                Assert.IsTrue(file >= 1 && file <= 125);
                Assert.IsTrue(seen.Add(file), "two levels play file " + file);
                Assert.AreEqual(Chapters.IsBoss(id), file % 25 == 0, "level " + id);
                Assert.AreEqual(id, Chapters.FromOld(file));
            }
            Assert.AreEqual(0, Chapters.FromOld(20));
        }

        [Test]
        public void TheRestOfTheGameNeedsTheUnlock()
        {
            var p = new Profile();
            for (int id = 1; id <= 16; id++) p.stars[id] = 1;
            Assert.AreEqual(17, Progress.Current(p));
            Assert.IsTrue(Progress.IsOpen(p, 16));
            Assert.IsFalse(Progress.IsOpen(p, 17));
            p.allLevels = true;
            Assert.IsTrue(Progress.IsOpen(p, 17), "the unlock lets play continue past chapter 1");
            Assert.IsFalse(Progress.IsOpen(p, 18), "but still one level at a time, in order");
            Assert.IsFalse(Progress.IsOpen(p, 116), "no jumping ahead");
        }

        [Test]
        public void AnOldSaveKeepsItsStarsWhereTheLevelsAreNow()
        {
            var old = new Profile { version = 1 };
            string json = old.ToJson();
            // an old save: levels 1-30 beaten in the 25-a-world layout, three stars on the old boss (25)
            var list = new System.Text.StringBuilder("[0");
            for (int i = 1; i <= 125; i++) list.Append(i <= 30 ? (i == 25 ? ",3" : ",1") : ",0");
            list.Append("]");
            int a = json.IndexOf("\"stars\""); int b = json.IndexOf("]", a);
            json = json.Substring(0, a) + "\"stars\":" + list + json.Substring(b + 1);
            var p = Profile.FromJson(json);
            Assert.AreEqual(2, p.version);
            Assert.AreEqual(3, p.stars[16], "the boss moved from 25 to 16");
            Assert.AreEqual(1, p.stars[15]);
            Assert.AreEqual(1, p.stars[21], "old 30 is now 21");
            Assert.AreEqual(0, p.stars[22]);
            Assert.AreEqual(21, Progress.HighestBeaten(p));
        }
    }
}
