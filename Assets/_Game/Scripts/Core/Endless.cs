using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// «بلا نهاية» (update 1.7): rows never stop. Every turn a new row of dates comes in at the top, a little stronger
    /// than the last, with a +1 ball in it, so the stream of balls grows with the rows (the genre's classic mode). The run
    /// ends when the goat eats; the score is how many turns it lasted. Opens after the first region's boss.
    /// </summary>
    public static class Endless
    {
        public const int Id = 5000;
        public static int OpenAfter => Chapters.Last(1);
        public const int StartRows = 3;
        public const int StartBalls = 4;

        public static bool IsOpen(Profile p) => Progress.HighestBeaten(p) >= OpenAfter;

        public static bool Is(LevelData L) => L != null && L.endless;

        /// <summary>A new run: the first rows on the board, in one of the five regions' looks (by seed).</summary>
        public static LevelData Make(int seed)
        {
            var L = new LevelData
            {
                id = Id, name = "بلا نهاية", balls = StartBalls, launchX = 195, seed = seed, goal = GoalType.ClearBoard,
                endless = true, world = 1 + (int)((uint)seed % 5),
            };
            var rng = new SeededRandom(seed * 7 + 3);
            for (int r = 0; r < StartRows; r++) L.cells.AddRange(Row(rng, 1 + r, StartRows - 1 - r, 7));
            return L;
        }

        /// <summary>
        /// One row for a turn: 3 to 6 date blocks whose numbers grow with the turn, one +1 ball, now and then a golden
        /// date (double strength) from turn 8 and a firecracker from turn 12.
        /// </summary>
        public static List<CellData> Row(SeededRandom rng, int turn, int row, int columns)
        {
            var cells = new List<CellData>();
            var cols = new List<int>();
            for (int c = 0; c < columns; c++) cols.Add(c);
            // shuffle the columns (seeded), then take the first ones
            for (int i = cols.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (cols[i], cols[j]) = (cols[j], cols[i]); }
            int count = 3 + rng.Next(Math.Min(4, 1 + turn / 4));
            for (int i = 0; i < count && i < cols.Count - 1; i++)
            {
                int hp = Strength(rng, turn);
                bool gold = turn >= 8 && rng.Chance(0.08);
                if (gold) hp *= 2;
                if (turn >= 12 && rng.Chance(0.06))
                    cells.Add(CellData.Piece(row, cols[i], PieceKind.Firecracker, hp));
                else
                    cells.Add(new CellData(row, cols[i], rng.Chance(0.25) ? BlockShape.Circle : BlockShape.Square, hp, gold));
            }
            cells.Add(CellData.Piece(row, cols[Math.Min(count, cols.Count - 1)], PieceKind.Football));
            return cells;
        }

        /// <summary>A date's number on a turn: around the turn itself, from half of it to one and a half times it.</summary>
        public static int Strength(SeededRandom rng, int turn) => Math.Max(1, (int)Math.Round(turn * rng.Range(0.5, 1.5)));

        /// <summary>The new row at the top after the rows came down (TurnLoop); the new pieces, for the view.</summary>
        public static List<Block> AddRow(Board board, int turn)
        {
            var added = new List<Block>();
            foreach (var c in Row(board.Rng, turn, 0, board.Rules.Columns))
            {
                if (board.At(c.row, c.col) != null) continue;
                added.Add(board.Add(c.row, c.col, c.kind, c.shape, c.hp, c.gold));
            }
            return added;
        }

        /// <summary>Record a finished run: the best number of turns and score. True when it is a new best.</summary>
        public static bool Record(Profile p, int turns, int score)
        {
            p.endlessRuns++;
            bool best = turns > p.endlessBest;
            if (best) p.endlessBest = turns;
            if (score > p.endlessScore) p.endlessScore = score;
            return best;
        }
    }
}
