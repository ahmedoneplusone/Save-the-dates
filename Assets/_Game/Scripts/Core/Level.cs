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

        public CellData(int row, int col, BlockShape shape, int hp, bool gold = false)
        {
            this.row = row; this.col = col; this.shape = shape; this.hp = hp; this.gold = gold;
        }
    }

    public enum GoalType { ClearBoard, BreakCount }

    /// <summary>A hand-made level: a fixed layout, the starting ball count and a goal. Small enough to keep one per file.</summary>
    [Serializable]
    public sealed class LevelData
    {
        public int id = 1;
        public int balls = 9;
        public double launchX = 213.6;
        public GoalType goal = GoalType.ClearBoard;
        public int goalCount;                  // for BreakCount
        public List<CellData> cells = new List<CellData>();

        public Board BuildBoard(GameRules rules)
        {
            var board = new Board(rules);
            foreach (var c in cells) board.Add(c.row, c.col, c.shape, c.hp, c.gold);
            return board;
        }
    }

    public static class SampleLevels
    {
        /// <summary>The concept board from the gameplay screenshot, with two more rows waiting above it.</summary>
        public static LevelData Concept()
        {
            var L = new LevelData { id = 12, balls = 9, launchX = 213.6, goal = GoalType.ClearBoard };
            void Row(int r, params (int col, BlockShape shape, int hp)[] cs)
            {
                foreach (var c in cs) L.cells.Add(new CellData(r, c.col, c.shape, c.hp));
            }
            Row(-2, (1, BlockShape.Circle, 20), (3, BlockShape.Square, 16), (5, BlockShape.Hex, 22));
            Row(-1, (0, BlockShape.TriTL, 12), (2, BlockShape.Square, 14), (4, BlockShape.Circle, 11), (6, BlockShape.TriTR, 13));
            Row(0, (0, BlockShape.Square, 48), (1, BlockShape.Hex, 52), (2, BlockShape.Square, 45), (4, BlockShape.Square, 50), (5, BlockShape.Hex, 44), (6, BlockShape.Square, 47));
            Row(1, (3, BlockShape.TriTR, 38), (5, BlockShape.Circle, 33), (6, BlockShape.Square, 39));
            Row(2, (0, BlockShape.Square, 27), (1, BlockShape.Circle, 24), (3, BlockShape.TriTL, 29));
            Row(3, (4, BlockShape.Hex, 18), (6, BlockShape.Square, 15));
            L.cells.Add(new CellData(3, 5, BlockShape.Circle, 12, gold: true));
            Row(4, (0, BlockShape.TriBL, 9), (2, BlockShape.Square, 6));
            Row(9, (1, BlockShape.Circle, 3));
            return L;
        }

        /// <summary>A short first level for testing a full win: three easy rows.</summary>
        public static LevelData Tutorial()
        {
            var L = new LevelData { id = 1, balls = 5, launchX = 195, goal = GoalType.ClearBoard };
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
    }
}
