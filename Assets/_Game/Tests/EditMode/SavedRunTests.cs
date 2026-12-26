using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>A level kept in the middle goes on exactly as it would have; the help after two losses; the hard levels.</summary>
    public class SavedRunTests
    {
        static IEnumerable<LevelData> Samples()
        {
            foreach (var l in SampleLevels.All()) yield return l;
            yield return Endless.Make(77);
        }

        static string Look(TurnLoop l)
        {
            var s = $"{l.Phase} t{l.Turn} b{l.Balls} s{l.Score} d{l.Dates} g{l.GoldBroken} x{l.LaunchX:0.000}";
            foreach (var b in l.Board.Blocks) if (b.Alive) s += $"|{b.Id},{b.Row},{b.Col},{b.Kind},{b.Hp},{b.NetHp},{b.SwingDir},{b.ShieldUp},{b.Link}";
            return s;
        }

        [TestCaseSource(nameof(Samples))]
        public void ASavedLevelGoesOnTheSame(LevelData level)
        {
            var rules = new GameRules();
            var a = new TurnLoop(rules, level, new PlayOptions(Gear.Ember, new BoostSet(false, false, true)));
            var aims = new[] { new Vec2(0.3, -1), new Vec2(-0.45, -1), new Vec2(0.1, -1), new Vec2(-0.2, -1), new Vec2(0.6, -1), new Vec2(-0.05, -1) };
            for (int i = 0; i < aims.Length && a.Phase == Phase.Aim; i++)
            {
                var run = SavedRun.Read(rules, SavedRun.Write(a, 2, new[] { 1, 2, 3, 4 }));
                Assert.IsNotNull(run);
                Assert.AreEqual(2, run.ItemsUsed);
                CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, run.Counted);
                var b = run.Loop;
                Assert.AreEqual(a.Gear, b.Gear);
                Assert.AreEqual(Look(a), Look(b));
                a.TryFire(aims[i]); a.RunToEnd(8);
                b.TryFire(aims[i]); b.RunToEnd(8);
                Assert.AreEqual(Look(a), Look(b), level + " turn " + a.Turn);
                a = b;                                             // and again from the one that was read back
            }
        }

        [Test]
        public void ABrokenFileIsIgnored()
        {
            var rules = new GameRules();
            foreach (var bad in new[] { null, "", "{", "{\"v\":1}", "[]", "{\"v\":99,\"gear\":\"Football\"}" }) Assert.IsNull(SavedRun.Read(rules, bad));
        }

        [Test]
        public void NothingIsKeptWhileTheBallsFly()
        {
            var a = new TurnLoop(new GameRules(), SampleLevels.Tutorial());
            a.TryFire(new Vec2(0, -1));
            Assert.IsNull(SavedRun.Write(a, 0));
        }

        [Test]
        public void TwoLossesInARowBringHelp()
        {
            var p = new Profile();
            p.introduced |= 1 << (int)Item.Slipper;
            Progress.NoteResult(p, 14, false);
            Assert.IsFalse(Progress.LendsHelp(p, 14));
            Progress.NoteResult(p, 14, false);
            Assert.IsTrue(Progress.LendsHelp(p, 14));
            Assert.IsFalse(Progress.LendsHelp(p, 15));
            Assert.IsTrue(Progress.LendsHelp(Profile.FromJson(p.ToJson()), 14), "kept in the save");
            Progress.NoteResult(p, 14, true);
            Assert.IsFalse(Progress.LendsHelp(p, 14));
            Progress.NoteResult(p, 15, false);
            Progress.NoteResult(p, 14, false);
            Assert.IsFalse(Progress.LendsHelp(p, 14), "another level in between starts the count again");
        }

        [Test]
        public void AHardLevelIsFollowedByAnOrdinaryOne()
        {
            int hard = 0;
            for (int id = 1; id <= Chapters.Levels; id++)
            {
                if (!LevelData.IsHard(id)) continue;
                hard++;
                Assert.IsFalse(LevelData.IsHard(id + 1));
                Assert.IsFalse(Chapters.IsBoss(id) || Chapters.IsBoss(id + 1));
            }
            Assert.AreEqual(12, hard);
        }
    }
}
