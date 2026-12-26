using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alhaq.Core;

namespace Alhaq.LevelLab
{
    /// <summary>
    /// Reshapes the finished level files without laying them out again (25 December 2026): the difficulty comes in waves
    /// (an easy level after every hard one) instead of a flat 65 to 69%, levels 11 to 15 climb gently, a few levels between 19 and
    /// 49 become golden-date and survival levels, and 2 stars sit clearly under 3. Only the dates' numbers, the goal and
    /// the star scores change. The levels are the game's own numbers (Chapters), 1 to 116.
    /// </summary>
    static class Waves
    {
        static readonly int[] Gold = { 19, 24, 31, 38, 46 };
        static readonly int[] Survive = { 28, 35, 43, 49 };

        /// <summary>The win rate the automatic player should have.</summary>
        public static double Target(int id)
        {
            double[] climb = { 0.92, 0.88, 0.85, 0.80, 0.76 };          // 11 to 15
            if (id <= 10) return 0;                                     // as they are
            if (id <= 15) return climb[id - 11];
            if (Chapters.IsBoss(id)) return id == Chapters.Last(1) ? 0.55 : 0.46;
            if (LevelData.IsHard(id)) return 0.52;
            int k = Chapters.Local(id) % 5;                             // 1 after a hard one: the breather
            double[] wave = { 0.64, 0.84, 0.77, 0.72, 0.67 };
            return wave[k] - 0.01 * (Chapters.Of(id) - 2);
        }

        public static int Run(string dir, string root, int[] only)
        {
            var rows = new List<string>();
            foreach (int id in only.Length > 0 ? only : Enumerable.Range(1, Chapters.Levels).ToArray())
            {
                string file = Path.Combine(dir, $"level_{Chapters.Source(id):000}.json");
                var L = LevelFile.FromJson(File.ReadAllText(file));
                int fileId = L.id;
                L.id = id;
                Convert(L);
                double want = Target(id);
                double s = 1;
                var baseCells = L.cells.ToList();
                TestReport rep = null;
                if (want > 0)
                {
                    double lo = 0.3, hi = 3.2, bestMiss = 9, best = 1;
                    for (int it = 0; it < 8; it++)
                    {
                        L.cells = Scaled(baseCells, s);
                        rep = Tester.Run(L, 160, 17 + it, BotProfile.Player, null, 45, true);
                        double miss = Math.Abs(rep.WinRate - want);
                        if (miss < bestMiss) { bestMiss = miss; best = s; }
                        if (miss < 0.025) break;
                        if (rep.WinRate > want) lo = s; else hi = s;
                        s = Math.Sqrt(lo * hi);
                    }
                    s = best;
                    L.cells = Scaled(baseCells, s);
                }
                rep = Tester.Run(L, 240, 99, BotProfile.Player, null, 45, true);
                (int two, int three) = Stars(L, rep);
                L.twoStars = two; L.threeStars = three;
                L.id = fileId;
                File.WriteAllText(file, LevelFile.ToJson(L) + "\n");
                string line = $"{id},{L.goal},{L.goalCount},{s:0.00},{want:0.00},{rep.WinRate:0.00},{rep.AvgTurnsWon:0.0},{two},{three}";
                rows.Add(line);
                Console.WriteLine(line);
            }
            if (only.Length == 0) File.WriteAllLines(Path.Combine(root, "Tools", "LevelLab", "waves.csv"), new[] { "level,goal,count,scale,target,winrate,turns,two,three" }.Concat(rows));
            return 0;
        }

        static List<CellData> Scaled(List<CellData> cells, double s) => cells.Select(c =>
        {
            if (c.kind < PieceKind.Football) c.hp = Math.Max(1, (int)Math.Round(c.hp * s));
            return c;
        }).ToList();

        /// <summary>The levels that change their goal: three golden dates among the middle rows, or a number of turns to last.</summary>
        static void Convert(LevelData L)
        {
            if (Array.IndexOf(Gold, L.id) >= 0 && L.goal != GoalType.CollectGold)
            {
                var pool = Enumerable.Range(0, L.cells.Count).Where(i => L.cells[i].kind == PieceKind.Date && L.cells[i].row >= -2 && L.cells[i].row <= 2 && !L.cells[i].gold)
                    .OrderBy(i => L.cells[i].row).ThenBy(i => L.cells[i].col).ToList();
                int have = L.cells.Count(c => c.gold);
                for (int k = 0; have < 3 && pool.Count > 0; k++, have++)
                {
                    int at = pool[(int)((k + 0.5) * pool.Count / 3) % pool.Count];
                    pool.Remove(at);
                    var c = L.cells[at]; c.gold = true; L.cells[at] = c;
                }
                L.goal = GoalType.CollectGold;
                L.goalCount = have;
            }
            else if (Array.IndexOf(Survive, L.id) >= 0 && L.goal != GoalType.SurviveTurns)
            {
                L.goal = GoalType.SurviveTurns;
                L.goalCount = 7 + (L.id - 28) / 7;
            }
        }

        /// <summary>3 stars at a casual player's 60th percentile winning score; 2 at the 20th, and never closer than 300 points or 5%.</summary>
        static (int, int) Stars(LevelData L, TestReport sharp)
        {
            var (two, three) = Tester.PlayerStars(L, sharp.TwoStars, sharp.ThreeStars, 160);
            int gap = Math.Max(300, (int)(three * 0.05));
            two = Math.Min(two, three - gap);
            two = Math.Max(two, 1);
            return (two / 10 * 10, three / 10 * 10);
        }
    }
}
