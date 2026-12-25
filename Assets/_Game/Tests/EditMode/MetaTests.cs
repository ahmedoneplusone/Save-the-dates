using System;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>Update 1.2: the golden goat, practice replays, تحدي الأسبوع and the achievements.</summary>
    public class MetaTests
    {
        static readonly GameRules R = new GameRules();

        /// <summary>Two strong blocks one row above the goat, one far up: the next rows move brings the low ones to her.</summary>
        static LevelData Doomed()
        {
            var L = new LevelData { id = 40, balls = 1, launchX = 195, goal = GoalType.ClearBoard, twoStars = 1000, threeStars = 2000 };
            L.cells.Add(new CellData(R.GoatRow - 1, 0, BlockShape.Square, 99));
            L.cells.Add(new CellData(R.GoatRow - 1, 6, BlockShape.Square, 99));
            L.cells.Add(new CellData(1, 3, BlockShape.Square, 99));
            return L;
        }

        static void KickAndWait(TurnLoop loop)
        {
            Assert.IsTrue(loop.TryFire(Vec2.FromAngleDeg(-60)));
            loop.RunToEnd();
        }

        [Test]
        public void TheGoldenGoatEatsTheRowOnceInsteadOfEndingTheLevel()
        {
            var plain = new TurnLoop(R, Doomed(), new PlayOptions(Gear.Football));
            KickAndWait(plain);
            Assert.AreEqual(Phase.Lost, plain.Phase, "without her the dates reach the goat and the level is lost");

            var opts = new PlayOptions(Gear.Football) { goldenGoat = true };
            var golden = new TurnLoop(R, Doomed(), opts);
            Assert.IsTrue(golden.GoldenGoat);
            KickAndWait(golden);
            Assert.AreEqual(Phase.Aim, golden.Phase, "the golden goat eats the row and play goes on");
            Assert.IsFalse(golden.GoldenGoat, "she saves the level only once");
            Assert.AreEqual(2, golden.GoldenEaten.Count);
            foreach (var b in golden.GoldenEaten) Assert.IsFalse(b.Alive);
            Assert.AreEqual(1, golden.Board.AliveCount, "the far block is still there");
            Assert.AreEqual(0, golden.Broken, "eaten is not broken: the goal does not count them");
            Assert.AreEqual(plain.Score, golden.Score, "and they score nothing (the same kick scored the same)");

            golden.Restart();
            Assert.IsTrue(golden.GoldenGoat, "a retry brings her back");
        }

        [Test]
        public void TheGoldenGoatEatingTheLastDatesWinsTheLevel()
        {
            var L = new LevelData { id = 41, balls = 1, launchX = 195, goal = GoalType.ClearBoard, twoStars = 1000, threeStars = 2000 };
            L.cells.Add(new CellData(R.GoatRow - 1, 0, BlockShape.Square, 99));
            var loop = new TurnLoop(R, L, new PlayOptions(Gear.Football) { goldenGoat = true });
            KickAndWait(loop);
            Assert.AreEqual(Phase.Won, loop.Phase);
            Assert.IsTrue(loop.ClearedBoard);
        }

        [Test]
        public void GoalReachedNowIsTrueOnceTheLastBlockBreaks()
        {
            var L = new LevelData { id = 30, balls = 3, launchX = R.ColX(3) + R.CellSize / 2, goal = GoalType.ClearBoard, twoStars = 1000, threeStars = 2000 };
            L.cells.Add(new CellData(3, 3, BlockShape.Square, 2));
            var loop = new TurnLoop(R, L, new PlayOptions(Gear.Football));
            Assert.IsFalse(loop.GoalReachedNow);
            Assert.IsTrue(loop.TryFire(Vec2.FromAngleDeg(-90)));
            bool seen = false;
            for (int k = 0; k < 240 * 30 && loop.Phase == Phase.Flying; k++)
            {
                loop.Tick(R.Dt);
                if (loop.GoalReachedNow) seen = true;
                loop.ClearEvents();
            }
            Assert.IsTrue(seen, "the goal is met while the balls are still flying");
            Assert.AreEqual(Phase.Won, loop.Phase);
        }

        [Test]
        public void GoldenGoatOnlyOnOrdinaryLevelsFromEight()
        {
            Assert.AreEqual(0, Progress.GoldenGoatChance(3));
            Assert.AreEqual(0, Progress.GoldenGoatChance(16), "never on harvest day");
            Assert.AreEqual(0, Progress.GoldenGoatChance(41), "never on a boss");
            Assert.AreEqual(0, Progress.GoldenGoatChance(1005), "never on تحدي اليوم");
            Assert.AreEqual(0, Progress.GoldenGoatChance(2003), "never on تحدي الأسبوع");
            Assert.Greater(Progress.GoldenGoatChance(30), 0.0);
            Assert.Less(Progress.GoldenGoatChance(30), 0.2, "it stays rare");
        }

        [Test]
        public void PracticePaysTheDatesButLeavesStarsAndBestAlone()
        {
            var p = new Profile();
            p.stars[12] = 2;
            p.best[12] = 5000;
            int coins = p.coins;
            int paid = Progress.RecordPractice(p, 37);
            Assert.AreEqual(37, paid);
            Assert.AreEqual(coins + 37, p.coins);
            Assert.AreEqual(2, p.stars[12]);
            Assert.AreEqual(5000, p.best[12]);
            Assert.AreEqual(37, p.dates);
            Assert.AreEqual(1, p.plays);
            Assert.AreEqual(0, p.wins, "a practice win is not a level win");
        }

        [Test]
        public void WeeklyBoardKeepsTheBestFiveAndStartsOverEachWeek()
        {
            var p = new Profile();
            var sunday = new DateTime(2026, 11, 1);           // a Sunday: a new week
            Assert.AreEqual(Progress.WeekKey(sunday), Progress.WeekKey(sunday.AddDays(6)), "Sunday to Saturday is one week");
            Assert.AreNotEqual(Progress.WeekKey(sunday), Progress.WeekKey(sunday.AddDays(7)));
            Assert.AreEqual(7, Progress.WeekDaysLeft(sunday));
            Assert.AreEqual(1, Progress.WeekDaysLeft(sunday.AddDays(6)));

            int coins = p.coins;
            var first = Progress.RecordWeekly(p, sunday, 9000);
            Assert.AreEqual(1, first.rank);
            Assert.IsTrue(first.newBest);
            Assert.AreEqual(2, first.prize.Count, "the first win of the week pays a prize");
            Assert.AreEqual(coins + Progress.WeeklyCoins, p.coins);
            Assert.AreEqual(1, p.weeklyWins);
            foreach (int s in new[] { 12000, 7000, 8000, 11000, 6000 }) Progress.RecordWeekly(p, sunday.AddDays(2), s);
            CollectionAssert.AreEqual(new[] { 12000, 11000, 9000, 8000, 7000 }, p.weekScores);
            var low = Progress.RecordWeekly(p, sunday.AddDays(3), 100);
            Assert.AreEqual(0, low.rank, "too low for the board");
            Assert.AreEqual(0, low.prize.Count, "one prize a week");
            Assert.AreEqual(1, p.weeklyWins);

            var next = sunday.AddDays(8);
            Assert.AreEqual(0, Progress.WeeklyBest(p, next), "a new week starts with an empty board");
            Assert.AreEqual(12000, p.lastWeekBest);
            Assert.AreEqual(1, Progress.RecordWeekly(p, next, 500).rank);
            Assert.AreEqual(2, p.weeklyWins);

            var back = Profile.FromJson(p.ToJson());
            CollectionAssert.AreEqual(p.weekScores, back.weekScores);
            Assert.AreEqual(p.weekKey, back.weekKey);
            Assert.AreEqual(12000, back.lastWeekBest);
            Assert.AreEqual(2, back.weeklyWins);
            Assert.AreEqual(p.weeklyWinWeek, back.weeklyWinWeek);
        }

        [Test]
        public void AchievementsPayOnceWhenReached()
        {
            var p = new Profile();
            Assert.AreEqual(0, Achievements.Check(p).Count, "nothing done yet");
            p.stars[1] = 1;
            p.dates = 1200;
            int coins = p.coins;
            var got = Achievements.Check(p);
            CollectionAssert.AreEquivalent(new[] { "first_win", "dates_1000" }, got.ConvertAll(a => a.id));
            Assert.AreEqual(coins + Achievements.Find("first_win").coins + Achievements.Find("dates_1000").coins, p.coins);
            Assert.AreEqual(0, Achievements.Check(p).Count, "paid once");
            Assert.AreEqual(1000, Achievements.Count(p, Achievements.Find("dates_1000")), "progress is capped at the target");
            Assert.AreEqual(1200, Achievements.Count(p, Achievements.Find("dates_5000")));

            for (int i = 1; i <= 15; i++) p.stars[i] = 3;
            p.stars[16] = 1;
            Assert.AreEqual(15, Achievements.BestWorldThreeStars(p), "the boss of chapter 1 is missing its third star");
            for (int i = 17; i <= 41; i++) p.stars[i] = 3;
            Assert.AreEqual(25, Achievements.BestWorldThreeStars(p), "a whole chapter");
            Assert.AreEqual(2, Achievements.BossesBeaten(p), "the bosses of chapters 1 and 2 (levels 16 and 41)");
            Assert.Contains("world_3stars", Achievements.Check(p).ConvertAll(a => a.id));

            var back = Profile.FromJson(p.ToJson());
            CollectionAssert.AreEquivalent(p.achieved, back.achieved);
            Assert.AreEqual(0, Achievements.Check(back).Count, "a reloaded save does not pay again");
            foreach (var a in Achievements.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.title));
                Assert.IsFalse(string.IsNullOrEmpty(a.help));
                Assert.Greater(a.target, 0);
                Assert.Greater(a.coins, 0);
                Assert.AreSame(a, Achievements.Find(a.id), "ids are unique");
            }
        }

        [Test]
        public void NewCountersSurviveASaveAndOldSavesStillLoad()
        {
            var p = new Profile { cleanWins = 4, goldenGoats = 1, legendCombos = 2 };
            var back = Profile.FromJson(p.ToJson());
            Assert.AreEqual(4, back.cleanWins);
            Assert.AreEqual(1, back.goldenGoats);
            Assert.AreEqual(2, back.legendCombos);
            var old = Profile.FromJson("{\"coins\": 50}");
            Assert.AreEqual(50, old.coins);
            Assert.AreEqual(0, old.achieved.Count);
            Assert.AreEqual(0, old.weekScores.Count);
            Assert.AreEqual("", old.weekKey);
        }
    }
}
