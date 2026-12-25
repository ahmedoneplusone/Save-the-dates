using System;
using System.IO;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The tips (Tips): how to play on the first levels, then one the first time each new thing shows up.</summary>
    public class TipTests
    {
        static readonly GameRules R = new GameRules();

        static Tip Next(Profile p, LevelData level, Board board, int turn) => Tips.Next(p, level, board, turn, false, out _);

        static Board BoardWithDates()
        {
            var board = new Board(R);
            board.Add(0, 3, BlockShape.Square, 20);
            board.Add(2, 2, BlockShape.Square, 13);
            return board;
        }

        [Test]
        public void TheFirstTwoLevelsTeachOneThingATurn()
        {
            var p = new Profile();
            var one = new LevelData { id = 1 };
            var board = BoardWithDates();
            Assert.IsNull(Next(p, one, board, 1), "the first aim has its own drag hint");
            var numbers = Tips.Next(p, one, board, 2, false, out Block date);
            Assert.AreEqual("numbers", numbers.id);
            Assert.AreEqual(2, date.Row, "it points at the lowest date");
            Tips.MarkRead(p, numbers);
            Assert.AreEqual("goat", Next(p, one, board, 3).id);
            Tips.MarkRead(p, Tips.Find("goat"));
            Assert.IsNull(Next(p, one, board, 4), "level 1 says two things after the drag hint");
            Assert.IsNull(Tips.Next(p, one, board, 2, true, out _), "nothing while a kick flies on level 1: تسريع waits for level 2");
            var two = new LevelData { id = 2 };
            foreach (var id in new[] { "walls", "stars" })
            {
                var t = Next(p, two, board, 3);
                Assert.AreEqual(id, t.id);
                Tips.MarkRead(p, t);
            }
            Assert.IsNull(Next(p, two, board, 4));
            var speed = Tips.Next(p, two, board, 1, true, out _);
            Assert.AreEqual("speed", speed.id, "تسريع comes while a kick is in the air");
            Assert.IsNull(Next(p, two, board, 1), "and never while aiming");
        }

        [Test]
        public void AHowToTipMissedOnItsLevelCarriesOnToLevelThreeOnly()
        {
            var p = new Profile();
            var board = BoardWithDates();
            Assert.AreEqual("numbers", Next(p, new LevelData { id = 3 }, board, 1).id, "level 1 ended before it could show");
            Assert.IsNull(Next(p, new LevelData { id = 5 }, board, 1), "past level 3 the how-to tips are dropped");
            Assert.IsNull(Next(p, new LevelData { id = 0 }, board, 2), "not in the daily challenge either");
        }

        [Test]
        public void ANewPieceGetsItsTipTheFirstTimeItIsOnTheScreen()
        {
            var p = new Profile();
            Tips.ReadUpTo(p, 3);                                   // the how-to tips and the golden date are done
            var level = new LevelData { id = 20 };
            var board = new Board(R);
            board.Add(0, 0, BlockShape.Square, 9);
            var cup = board.Add(-1, 4, PieceKind.Coffee, BlockShape.Square, 0);
            Assert.IsNull(Next(p, level, board, 1), "still above the board");
            cup.Row = 3;
            var t = Tips.Next(p, level, board, 2, false, out Block at);
            Assert.AreEqual("coffee", t.id);
            Assert.AreSame(cup, at);
            Tips.MarkRead(p, t);
            Assert.IsNull(Next(p, level, board, 3), "a tip is read once");
        }

        [Test]
        public void ABoardTipPointsAtTheLowestOfItsPieces()
        {
            var p = new Profile();
            Tips.ReadUpTo(p, 3);
            var board = new Board(R);
            board.Add(1, 3, PieceKind.Football, BlockShape.Square, 0);
            var low = board.Add(5, 0, PieceKind.Football, BlockShape.Square, 0);
            var t = Tips.Next(p, new LevelData { id = 9 }, board, 4, false, out Block at);
            Assert.AreEqual("plus", t.id);
            Assert.AreSame(low, at);
        }

        [Test]
        public void AGoldenDateAndTheFarmersNetGetTheirOwnTips()
        {
            var p = new Profile();
            Tips.ReadUpTo(p, 2);
            var board = new Board(R);
            var gold = board.Add(2, 3, BlockShape.Square, 10, true);
            var t = Tips.Next(p, new LevelData { id = 3 }, board, 1, false, out Block at);
            Assert.AreEqual("gold", t.id);
            Assert.AreSame(gold, at);
            Tips.MarkRead(p, t);
            Tips.ReadUpTo(p, 15);
            var bunch = board.Add(4, 1, BlockShape.Square, 30);
            Assert.IsNull(Next(p, new LevelData { id = 16, boss = true }, board, 2), "no net yet");
            bunch.NetHp = 10;
            Assert.AreEqual("net", Tips.Next(p, new LevelData { id = 16, boss = true }, board, 3, false, out at).id);
            Assert.AreSame(bunch, at);
        }

        [Test]
        public void ANewGoalGetsItsTipOnTheFirstLevelWithIt()
        {
            var p = new Profile();
            Tips.ReadUpTo(p, 3);
            var board = BoardWithDates();
            Assert.IsNull(Next(p, new LevelData { id = 4, goal = GoalType.ClearBoard }, board, 1));
            Assert.AreEqual("goal_break", Next(p, new LevelData { id = 4, goal = GoalType.BreakCount, goalCount = 8 }, board, 1).id);
            Assert.AreEqual("goal_survive", Next(p, new LevelData { id = 69, goal = GoalType.SurviveTurns, goalCount = 12 }, board, 1).id);
        }

        [Test]
        public void ASaveFromBeforeTheTipsHasReadWhatItAlreadyMet()
        {
            var old = new Profile();
            for (int i = 1; i <= 20; i++) old.stars[i] = 2;
            var o = Json.Obj(Json.Parse(old.ToJson()));
            o.Remove("tips");                                      // saves from before the tips have no list
            var p = Profile.FromJson(Json.Write(o, true));
            Assert.IsTrue(Tips.IsRead(p, Tips.Find("numbers")));
            Assert.IsTrue(Tips.IsRead(p, Tips.Find("plus")));
            Assert.IsTrue(Tips.IsRead(p, Tips.Find("coffee")), "the coffee cup first shows up on level 17");
            Assert.IsFalse(Tips.IsRead(p, Tips.Find("basket")), "the basket comes on level 42");

            var fresh = Profile.FromJson(new Profile().ToJson());
            Assert.AreEqual(0, fresh.tips.Count, "a new player reads them all");
        }

        [Test]
        public void ReadTipsKeepThroughTheSaveAndCanBeClearedToShowAgain()
        {
            var p = new Profile();
            for (int i = 1; i <= 50; i++) p.stars[i] = 3;
            Tips.MarkRead(p, Tips.Find("lizard"));
            var back = Profile.FromJson(p.ToJson());
            CollectionAssert.AreEqual(new[] { "lizard" }, back.tips, "a save that has the list keeps it as it is");
            back.tips.Clear();                                     // settings: show the tips again
            var again = Profile.FromJson(back.ToJson());
            Assert.AreEqual(0, again.tips.Count, "an empty list stays empty, so the tips show again");
        }

        [Test]
        public void EveryTipHasEnglish()
        {
            Assert.AreEqual(Tips.All.Length, new System.Collections.Generic.HashSet<string>(Array.ConvertAll(Tips.All, x => x.id)).Count, "ids are unique");
            bool was = Loc.En;
            Loc.En = true;
            try
            {
                foreach (var t in Tips.All)
                {
                    Assert.AreNotEqual(t.title, Loc.T(t.title), t.id + " title");
                    Assert.AreNotEqual(t.text, Loc.T(t.text), t.id + " text");
                }
            }
            finally { Loc.En = was; }
        }

        /// <summary>The board tips' levels (which a save from before the tips uses) are where each thing first shows up in the files.</summary>
        [Test]
        public void EachBoardTipIsSetAtTheLevelWhereItsThingFirstShowsUp()
        {
            string dir = FindLevels();
            if (dir == null) Assert.Ignore("no level folder found");
            foreach (var t in Tips.All)
            {
                if (t.howTo) continue;
                int first = 0;
                for (int id = 1; id <= Chapters.Levels && first == 0; id++)
                {
                    var L = LevelFile.FromJson(File.ReadAllText(Path.Combine(dir, "level_" + Chapters.Source(id).ToString("000") + ".json")));
                    bool has = t.boss != BossMove.None ? Bosses.MoveFor(id) == t.boss : t.wind ? Weather.For(id) != WeatherKind.Calm : t.goal != null ? L.goal == t.goal.Value : t.net ? L.harvestTurn > 0 : L.cells.Exists(c => t.gold ? c.gold : c.kind == t.piece);
                    if (has) first = id;
                }
                Assert.AreEqual(first, t.level, t.id);
            }
        }

        static string FindLevels()
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory());
            for (int i = 0; i < 8 && d != null; i++, d = d.Parent)
            {
                string p = Path.Combine(d.FullName, "Assets", "_Game", "Resources", "Levels");
                if (Directory.Exists(p)) return p;
            }
            return null;
        }
    }
}
