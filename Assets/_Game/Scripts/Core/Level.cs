using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>One cell in a level file. Row 0 is the top of the board; negative rows wait above it and come in later.</summary>
    [Serializable]
    public struct CellData
    {
        public int row;
        public int col;
        public BlockShape shape;
        public int hp;
        public bool gold;
        public PieceKind kind;
        public int pair;      // Door: the two doors with the same pair number are linked
        public int dir;       // Basket: starting swing direction, -1 left or +1 right (0 = right)

        public CellData(int row, int col, BlockShape shape, int hp, bool gold = false)
        {
            this.row = row; this.col = col; this.shape = shape; this.hp = hp; this.gold = gold;
            kind = PieceKind.Date; pair = 0; dir = 0;
        }

        /// <summary>A special piece. Pass-through pieces ignore hp and shape.</summary>
        public static CellData Piece(int row, int col, PieceKind kind, int hp = 0, BlockShape shape = BlockShape.Square, int pair = 0, int dir = 0)
        {
            return new CellData(row, col, shape, hp) { kind = kind, pair = pair, dir = dir };
        }
    }

    public enum GoalType
    {
        ClearBoard,     // break every date block
        BreakCount,     // break goalCount date blocks
        CollectGold,    // break goalCount golden dates
        SurviveTurns,   // keep the goat hungry for goalCount turns
    }

    /// <summary>A hand-made level: a fixed layout, the starting ball count and a goal. Small enough to keep one per file.</summary>
    [Serializable]
    public sealed class LevelData
    {
        public int id = 1;
        public string name = "";
        public int balls = 9;
        public double launchX = 213.6;
        public int seed = 1;                   // pinwheels and offshoots draw from this, so every replay matches
        public GoalType goal = GoalType.ClearBoard;
        public int goalCount;                  // BreakCount, CollectGold, SurviveTurns
        public int harvestTurn;                // boss levels: the turn the farmers net the strongest blocks (0 = never)
        public int harvestCount = 3;
        public int netHp = 10;
        public int world = 1;                  // 1 الحارة, 2 مزرعة النخل, 3 سوق التمور, 4 الواحة, 5 العلا
        public int twoStars;                   // score for 2 stars (a casual bot's 25th percentile win)
        public int threeStars;                 // score for 3 stars (a casual bot's 60th percentile win)
        public bool boss;                      // the 25th level of a world: harvest day
        public bool endless;                   // «بلا نهاية»: a new row every turn, no goal but lasting (Endless); never in a file
        public List<CellData> cells = new List<CellData>();

        /// <summary>
        /// The hard levels, marked «صعب» on the map and the level card: the 10th, 15th and 20th of every region after the
        /// first. The next one is always an easy one (Tools/LevelLab, "waves").
        /// </summary>
        public static bool IsHard(int levelId)
        {
            if (levelId <= Chapters.Last(1) || levelId > Chapters.Levels || Chapters.IsBoss(levelId)) return false;
            int k = Chapters.Local(levelId);
            return k == 10 || k == 15 || k == 20;
        }

        /// <summary>Short and unique, so each sample gets its own row in the Test Runner.</summary>
        public override string ToString() => "Level" + id;

        public Board BuildBoard(GameRules rules)
        {
            var board = new Board(rules, seed) { HpScale = GearRules.ScoreWeight(GearRules.ForLevel(id)) };
            var waitingDoor = new Dictionary<int, Block>();
            foreach (var c in cells)
            {
                Block b = board.Add(c.row, c.col, c.kind, c.shape, c.hp, c.gold);
                if (c.kind == PieceKind.Basket && c.dir < 0) b.SwingDir = -1;
                if (c.kind == PieceKind.Door)
                {
                    if (waitingDoor.TryGetValue(c.pair, out Block other))
                    {
                        board.LinkDoors(other, b);
                        waitingDoor.Remove(c.pair);
                    }
                    else waitingDoor[c.pair] = b;
                }
            }
            return board;
        }
    }

    /// <summary>Hand-made sample levels: the concept board, a tutorial, and one level per world showing that world's new pieces.</summary>
    public static class SampleLevels
    {
        /// <summary>Every sample, in the order the N key steps through them.</summary>
        public static List<LevelData> All() => new List<LevelData>
        {
            Tutorial(), Village(), VillageBoss(), PalmFarm(), DateMarket(), Oasis(), AlUla(), Concept(),
        };

        static void Row(LevelData L, int r, params (int col, BlockShape shape, int hp)[] cs)
        {
            foreach (var c in cs) L.cells.Add(new CellData(r, c.col, c.shape, c.hp));
        }

        static void Put(LevelData L, int r, int col, PieceKind kind, int hp = 0, BlockShape shape = BlockShape.Square, int pair = 0, int dir = 0)
        {
            L.cells.Add(CellData.Piece(r, col, kind, hp, shape, pair, dir));
        }

        /// <summary>The concept board from the gameplay screenshot, with two more rows waiting above it.</summary>
        public static LevelData Concept()
        {
            var L = new LevelData { id = 12, name = "Concept board", balls = 9, launchX = 213.6, goal = GoalType.ClearBoard };
            Row(L, -2, (1, BlockShape.Circle, 20), (3, BlockShape.Square, 16), (5, BlockShape.Hex, 22));
            Row(L, -1, (0, BlockShape.TriTL, 12), (2, BlockShape.Square, 14), (4, BlockShape.Circle, 11), (6, BlockShape.TriTR, 13));
            Row(L, 0, (0, BlockShape.Square, 48), (1, BlockShape.Hex, 52), (2, BlockShape.Square, 45), (4, BlockShape.Square, 50), (5, BlockShape.Hex, 44), (6, BlockShape.Square, 47));
            Row(L, 1, (3, BlockShape.TriTR, 38), (5, BlockShape.Circle, 33), (6, BlockShape.Square, 39));
            Row(L, 2, (0, BlockShape.Square, 27), (1, BlockShape.Circle, 24), (3, BlockShape.TriTL, 29));
            Row(L, 3, (4, BlockShape.Hex, 18), (6, BlockShape.Square, 15));
            L.cells.Add(new CellData(3, 5, BlockShape.Circle, 12, gold: true));
            Row(L, 4, (0, BlockShape.TriBL, 9), (2, BlockShape.Square, 6));
            Row(L, 8, (1, BlockShape.Circle, 3));     // two rows above the goat: it peeks from the start, but turn 1 can't be lost
            return L;
        }

        /// <summary>A short first level for testing a full win: three easy rows, shot with the نبّاطة.</summary>
        public static LevelData Tutorial()
        {
            var L = new LevelData { id = 1, name = "Tutorial", balls = 5, launchX = 195, goal = GoalType.ClearBoard };
            L.cells.Add(new CellData(0, 1, BlockShape.Square, 3));
            L.cells.Add(new CellData(0, 3, BlockShape.Circle, 4));
            L.cells.Add(new CellData(0, 5, BlockShape.Square, 3));
            L.cells.Add(new CellData(1, 2, BlockShape.Hex, 5));
            L.cells.Add(new CellData(1, 4, BlockShape.Hex, 5));
            L.cells.Add(new CellData(-1, 0, BlockShape.TriTL, 4));
            L.cells.Add(new CellData(-1, 6, BlockShape.TriTR, 4));
            L.cells.Add(new CellData(-1, 3, BlockShape.Square, 6, gold: true));
            return L;
        }

        /// <summary>World 1, الحارة: squares, circles and loose footballs.</summary>
        public static LevelData Village()
        {
            var L = new LevelData { id = 6, name = "World 1 · Village", balls = 6, launchX = 195, goal = GoalType.BreakCount, goalCount = 12, seed = 6 };
            Row(L, -2, (0, BlockShape.Square, 10), (2, BlockShape.Circle, 12), (4, BlockShape.Square, 10), (6, BlockShape.Circle, 8));
            Put(L, -1, 1, PieceKind.Football); Row(L, -1, (3, BlockShape.Square, 14)); Put(L, -1, 5, PieceKind.Football);
            Row(L, 0, (0, BlockShape.Circle, 8), (1, BlockShape.Square, 12), (5, BlockShape.Square, 12), (6, BlockShape.Circle, 8));
            Put(L, 0, 3, PieceKind.Football);
            Row(L, 1, (2, BlockShape.Square, 6), (4, BlockShape.Square, 6));
            Put(L, 2, 1, PieceKind.Football); Row(L, 2, (3, BlockShape.Circle, 10)); Put(L, 2, 5, PieceKind.Football);
            Row(L, 3, (0, BlockShape.Square, 4), (6, BlockShape.Square, 4));
            return L;
        }

        /// <summary>World 1 boss: harvest day. On turn 3 the farmers net the three strongest blocks.</summary>
        public static LevelData VillageBoss()
        {
            var L = new LevelData { id = 25, name = "World 1 boss · Harvest day", balls = 8, launchX = 195, goal = GoalType.BreakCount, goalCount = 15, seed = 25, harvestTurn = 3, harvestCount = 3, netHp = 10 };
            Row(L, -2, (0, BlockShape.Square, 16), (2, BlockShape.Circle, 18), (4, BlockShape.Circle, 18), (6, BlockShape.Square, 16));
            Row(L, -1, (1, BlockShape.Square, 20), (5, BlockShape.Square, 20)); Put(L, -1, 3, PieceKind.Football);
            Row(L, 0, (0, BlockShape.Circle, 14), (2, BlockShape.Square, 24), (3, BlockShape.Square, 26), (4, BlockShape.Square, 24), (6, BlockShape.Circle, 14));
            Put(L, 1, 1, PieceKind.Football); Put(L, 1, 5, PieceKind.Football);
            Row(L, 2, (1, BlockShape.Square, 12), (3, BlockShape.Circle, 16), (5, BlockShape.Square, 12));
            Row(L, 3, (0, BlockShape.Square, 8), (6, BlockShape.Square, 8));
            return L;
        }

        /// <summary>World 2, مزرعة النخل: hexagons and the coffee cup, with firecracker boxes.</summary>
        public static LevelData PalmFarm()
        {
            var L = new LevelData { id = 31, name = "World 2 · Palm farm", balls = 8, launchX = 195, goal = GoalType.BreakCount, goalCount = 16, seed = 31 };
            Row(L, -1, (0, BlockShape.Hex, 14), (2, BlockShape.Hex, 16), (4, BlockShape.Hex, 16), (6, BlockShape.Hex, 14));
            Row(L, 0, (0, BlockShape.Hex, 18), (2, BlockShape.Hex, 20), (4, BlockShape.Hex, 20), (6, BlockShape.Hex, 18));
            Put(L, 0, 1, PieceKind.Firecracker, 6); Put(L, 0, 3, PieceKind.Coffee); Put(L, 0, 5, PieceKind.Firecracker, 6);
            Row(L, 1, (1, BlockShape.Hex, 12), (3, BlockShape.Square, 22), (5, BlockShape.Hex, 12));
            Put(L, 2, 0, PieceKind.Coffee); Put(L, 2, 2, PieceKind.Firecracker, 6); Put(L, 2, 4, PieceKind.Firecracker, 6); Put(L, 2, 6, PieceKind.Coffee);
            Row(L, 3, (1, BlockShape.Hex, 8), (5, BlockShape.Hex, 8)); Put(L, 3, 3, PieceKind.Football);
            Row(L, 4, (3, BlockShape.Hex, 10));
            return L;
        }

        /// <summary>World 3, سوق التمور: hanging baskets and a golden-date goal, with pinwheels.</summary>
        public static LevelData DateMarket()
        {
            var L = new LevelData { id = 56, name = "World 3 · Date market", balls = 7, launchX = 195, goal = GoalType.CollectGold, goalCount = 3, seed = 56 };
            L.cells.Add(new CellData(-1, 1, BlockShape.Square, 16, gold: true)); Row(L, -1, (5, BlockShape.Square, 16));
            Put(L, 0, 0, PieceKind.Basket, 12, BlockShape.Square, dir: 1); Row(L, 0, (3, BlockShape.Square, 18)); Put(L, 0, 6, PieceKind.Basket, 12, BlockShape.Circle, dir: -1);
            Row(L, 1, (1, BlockShape.Circle, 14)); Put(L, 1, 2, PieceKind.Pinwheel); Put(L, 1, 4, PieceKind.Pinwheel);
            L.cells.Add(new CellData(1, 5, BlockShape.Circle, 14, gold: true));
            Put(L, 2, 3, PieceKind.Basket, 10, BlockShape.Square, dir: -1);
            Row(L, 3, (0, BlockShape.Square, 8), (4, BlockShape.Square, 8), (6, BlockShape.Square, 8));
            L.cells.Add(new CellData(3, 2, BlockShape.Circle, 12, gold: true));
            Put(L, 4, 1, PieceKind.Football); Put(L, 4, 5, PieceKind.Football);
            return L;
        }

        /// <summary>World 4, الواحة: honeycombs (two at most) and palm offshoots. Keep the goat hungry for 8 turns.</summary>
        public static LevelData Oasis()
        {
            var L = new LevelData { id = 81, name = "World 4 · Oasis", balls = 7, launchX = 195, goal = GoalType.SurviveTurns, goalCount = 8, seed = 81 };
            Row(L, -2, (1, BlockShape.Square, 10), (3, BlockShape.Square, 12), (5, BlockShape.Square, 10));
            Row(L, -1, (0, BlockShape.Circle, 8), (4, BlockShape.Circle, 8), (6, BlockShape.Circle, 8)); Put(L, -1, 2, PieceKind.Offshoot, 10);
            Put(L, 0, 1, PieceKind.Honeycomb, 16, BlockShape.Hex); Row(L, 0, (3, BlockShape.Square, 14)); Put(L, 0, 5, PieceKind.Honeycomb, 16, BlockShape.Hex);
            Row(L, 1, (0, BlockShape.Square, 10), (2, BlockShape.Circle, 12), (6, BlockShape.Square, 10)); Put(L, 1, 4, PieceKind.Offshoot, 8);
            Put(L, 2, 3, PieceKind.Football);
            Row(L, 3, (1, BlockShape.Square, 6), (5, BlockShape.Square, 6));
            return L;
        }

        /// <summary>World 5, العلا: falling rocks, Najdi doors and the spiny-tailed lizard.</summary>
        public static LevelData AlUla()
        {
            var L = new LevelData { id = 106, name = "World 5 · AlUla", balls = 8, launchX = 195, goal = GoalType.BreakCount, goalCount = 11, seed = 106 };
            Put(L, -1, 0, PieceKind.Rock, 12); Put(L, -1, 3, PieceKind.Lizard, 14, BlockShape.Circle); Put(L, -1, 6, PieceKind.Rock, 12);
            Row(L, 0, (1, BlockShape.Square, 16), (5, BlockShape.Square, 16));
            Put(L, 0, 2, PieceKind.Door, pair: 1); Put(L, 0, 4, PieceKind.Door, pair: 2);
            Put(L, 1, 0, PieceKind.Lizard, 10, BlockShape.Circle); Row(L, 1, (3, BlockShape.Square, 20)); Put(L, 1, 6, PieceKind.Lizard, 10, BlockShape.Circle);
            Put(L, 2, 1, PieceKind.Rock, 8); Put(L, 2, 5, PieceKind.Rock, 8);
            Row(L, 3, (2, BlockShape.Square, 10), (4, BlockShape.Square, 10));
            Put(L, 4, 0, PieceKind.Door, pair: 2); Put(L, 4, 6, PieceKind.Door, pair: 1);
            Put(L, 5, 3, PieceKind.Football);
            return L;
        }
    }
}
