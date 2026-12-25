using System.Linq;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The map's regions (update 1.2): names, art sets, borders and the 3-level time-of-day cycle.</summary>
    public class RegionsTests
    {
        [Test]
        public void RegionsRunAlAhsaToNajdAndBack()
        {
            Assert.AreEqual(new[] { "الأحساء", "القصيم", "العلا", "نجد", "واحة الأحساء" }, Regions.Names);
            Assert.AreSame(Regions.Names, Generator.WorldNames);
        }

        [Test]
        public void EachRegionUsesItsOwnArtSet()
        {
            Assert.AreEqual(Regions.Farm, Regions.Look(1));
            Assert.AreEqual(Regions.Market, Regions.Look(2));
            Assert.AreEqual(Regions.Ula, Regions.Look(3));
            Assert.AreEqual(Regions.Hara, Regions.Look(4));
            Assert.AreEqual(Regions.Oasis, Regions.Look(5));
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, Enumerable.Range(1, 5).Select(Regions.Look));
            Assert.IsTrue(Regions.IsGreen(1) && Regions.IsGreen(5));
            Assert.IsFalse(Regions.IsGreen(2) || Regions.IsGreen(3) || Regions.IsGreen(4));
        }

        [Test]
        public void ABorderStartsEveryRegionAfterTheFirst()
        {
            foreach (int id in new[] { 17, 42, 67, 92 }) Assert.IsTrue(Regions.IsRegionStart(id), id.ToString());
            foreach (int id in new[] { 1, 2, 16, 18, 41, 116, 117 }) Assert.IsFalse(Regions.IsRegionStart(id), id.ToString());
            Assert.AreEqual(17, Regions.FirstLevel(2));
            Assert.AreEqual(41, Regions.LastLevel(2));
        }

        [Test]
        public void TimeOfDayChangesEveryThreeLevelsWithNightAtSeven()
        {
            int[] expected = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 0 };
            for (int world = 1; world <= 5; world++)
                for (int local = 1; local <= Chapters.Size(world); local++)
                {
                    int id = Chapters.First(world) + local - 1;
                    // the boss is always in daylight, wherever its chapter ends (chapter 1 is 16 levels)
                    Assert.AreEqual(Chapters.IsBoss(id) ? 0 : expected[local - 1], Regions.TimeSlot(id), $"world {world} level {local}");
                }
        }
    }
}
