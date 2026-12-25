using System;
using System.Collections.Generic;
using System.Linq;

namespace Alhaq.Core
{
    /// <summary>
    /// Builds the hand-made-feeling levels of the five worlds (Port Plan "Level design"): fixed layouts from a seed,
    /// each world teaching its new piece in its first three levels, a sawtooth difficulty curve, and a harvest-day boss
    /// as level 25. The Tuner then sets every level's strength with the automatic tester.
    /// </summary>
    public static class Generator
    {
        public const int LevelsPerWorld = 25;
        public const int Worlds = 5;
        public static int LevelId(int world, int index) => (world - 1) * LevelsPerWorld + index;
        public static (int world, int index) FromId(int id) => ((id - 1) / LevelsPerWorld + 1, (id - 1) % LevelsPerWorld + 1);

        /// <summary>Each world is a region of Saudi Arabia (see <see cref="Regions"/>).</summary>
        public static readonly string[] WorldNames = Regions.Names;

        static readonly double[] WorldBase = { 0.0, 0.17, 0.32, 0.46, 0.6 };

        /// <summary>The pieces each world brings in (Port Plan "Level design" table; firecrackers and pinwheels placed in worlds 2 and 3).</summary>
        public static PieceKind[] NewPieces(int world)
        {
            switch (world)
            {
                case 1: return new[] { PieceKind.Football };
                case 2: return new[] { PieceKind.Coffee, PieceKind.Firecracker };
                case 3: return new[] { PieceKind.Basket, PieceKind.Pinwheel };
                case 4: return new[] { PieceKind.Honeycomb, PieceKind.Offshoot };
                default: return new[] { PieceKind.Rock, PieceKind.Door, PieceKind.Lizard };
            }
        }

        public static bool Allows(int world, PieceKind k)
        {
            for (int w = 1; w <= world; w++) if (Array.IndexOf(NewPieces(w), k) >= 0) return true;
            return false;
        }

        /// <summary>Difficulty 0..1: each world starts a little easier than the last one ended, then ramps up to its boss.</summary>
        public static double Difficulty(int world, int index)
        {
            double p = (index - 1) / (double)(LevelsPerWorld - 1);
            double d = WorldBase[world - 1] + 0.42 * p;
            if (index == LevelsPerWorld) d += 0.06;
            return Math.Min(1.0, d);
        }

        /// <summary>First-try win-rate targets for the tester: levels 1–10 over 90%, normal levels 60–75%, bosses 40–50%.</summary>
        public static (double lo, double hi) TargetBand(int id, bool boss)
        {
            if (id <= 10) return (0.90, 0.985);
            if (boss) return (0.40, 0.52);
            return (0.60, 0.76);
        }

        public static LevelData Make(int world, int index, double strength = 1.0, int variant = 0)
        {
            int id = LevelId(world, index);
            var rng = new SeededRandom(id * 7727 + variant * 31 + 11);
            bool boss = index == LevelsPerWorld;
            double d = Difficulty(world, index);
            var L = new LevelData { id = id, world = world, seed = id * 31 + 7, launchX = 195, boss = boss };
            if (id <= 3) return Tutorial(L, id, strength);

            Gear gear = GearRules.ForLevel(id);
            int damage = GearRules.Damage(gear);
            L.balls = 5 + (int)Math.Round(d * 9.5) + (rng.Chance(0.3) ? 1 : 0);
            int visible = Math.Min(6, 3 + (int)Math.Round(d * 2.2) + rng.Range(0, 1));
            int waiting = 2 + (int)Math.Round(d * 6) + rng.Range(0, 2);
            if (boss) { visible = Math.Max(visible, 5); waiting += 2; }
            int firstRow = -waiting;
            int lastRow = visible - 1;
            bool symmetric = !rng.Chance(0.25);
            double hpBase = strength * L.balls * damage * (0.55 + 0.9 * d);

            // ---- rows of date blocks
            var grid = new Dictionary<(int r, int c), CellData>();
            for (int r = firstRow; r <= lastRow; r++)
            {
                if (r != lastRow && r > firstRow && rng.Chance(0.16 - 0.08 * d)) continue;     // breathing rows
                int[] cols = RowPattern(rng, d, symmetric);
                double rowScale = r >= 0 ? 0.85 : 1.0 + 0.04 * Math.Min(6, -r);                  // the board starts softer, waiting rows tougher
                foreach (int c in cols)
                {
                    if (symmetric && c > 3) continue;
                    var shape = PickShape(rng, world, c, r);
                    int hp = Math.Max(1, (int)Math.Round(hpBase * rowScale * rng.Range(0.55, 1.45) * (rng.Chance(0.14) ? 1.6 : 1.0)));
                    Place(grid, new CellData(r, c, shape, hp), symmetric);
                }
            }
            if (grid.Count < 6) Place(grid, new CellData(0, 3, BlockShape.Square, Math.Max(1, (int)hpBase)), false);

            // ---- special pieces: the world's new pieces lead in its first three levels
            bool teaching = index <= 3;
            AddSpecials(L, grid, rng, world, d, teaching, symmetric, hpBase);

            // ---- goal
            int solid = grid.Values.Count(c => c.kind < PieceKind.Football);
            if (boss)
            {
                L.goal = GoalType.BreakCount;
                L.goalCount = Math.Max(4, (int)Math.Round(solid * 0.85));
                L.harvestTurn = 3 + Math.Min(3, world / 2) + rng.Range(0, 1);
                L.harvestCount = world <= 1 ? 3 : world <= 3 ? 4 : 5;
                L.netHp = Math.Max(2, (int)Math.Round(hpBase * 0.7));
            }
            else
            {
                double roll = rng.NextDouble();
                if (world >= 3 && roll < 0.24)
                {
                    int gold = MakeGold(grid, rng, world >= 4 ? rng.Range(3, 5) : 3);
                    L.goal = GoalType.CollectGold;
                    L.goalCount = gold;
                }
                else if (world >= 4 && roll < 0.38)
                {
                    L.goal = GoalType.SurviveTurns;
                    L.goalCount = 6 + (int)Math.Round(d * 5);
                }
                else if (roll < 0.62)
                {
                    L.goal = GoalType.BreakCount;
                    L.goalCount = Math.Max(4, (int)Math.Round(solid * rng.Range(0.68, 0.86)));
                }
                else L.goal = GoalType.ClearBoard;
                if (L.goal != GoalType.CollectGold && rng.Chance(0.35)) MakeGold(grid, rng, 1);    // a bonus golden date
            }

            L.cells = grid.Values.OrderBy(c => c.row).ThenBy(c => c.col).ToList();
            return L;
        }

        static LevelData Tutorial(LevelData L, int id, double strength)
        {
            // levels 1–3: the نبّاطة and pebbles, small boards that teach aiming and bouncing
            L.balls = 3 + id;
            L.goal = GoalType.ClearBoard;
            int H(double x) => Math.Max(1, (int)Math.Round(x * strength));
            if (id == 1)
            {
                L.cells.Add(new CellData(0, 2, BlockShape.Square, H(2)));
                L.cells.Add(new CellData(0, 4, BlockShape.Square, H(2)));
                L.cells.Add(new CellData(1, 3, BlockShape.Circle, H(3)));
                L.cells.Add(new CellData(-1, 3, BlockShape.Square, H(3)));
            }
            else if (id == 2)
            {
                foreach (int c in new[] { 1, 3, 5 }) L.cells.Add(new CellData(0, c, BlockShape.Circle, H(3)));
                foreach (int c in new[] { 2, 4 }) L.cells.Add(new CellData(1, c, BlockShape.Square, H(3)));
                L.cells.Add(new CellData(-1, 0, BlockShape.Square, H(4)));
                L.cells.Add(new CellData(-1, 6, BlockShape.Square, H(4)));
                L.cells.Add(new CellData(-2, 3, BlockShape.Circle, H(5)));
            }
            else
            {
                foreach (int c in new[] { 0, 2, 4, 6 }) L.cells.Add(new CellData(0, c, BlockShape.Square, H(3)));
                foreach (int c in new[] { 1, 5 }) L.cells.Add(new CellData(1, c, BlockShape.Circle, H(4)));
                L.cells.Add(new CellData(2, 3, BlockShape.Square, H(2)));
                foreach (int c in new[] { 1, 3, 5 }) L.cells.Add(new CellData(-1, c, BlockShape.Square, H(5)));
                L.cells.Add(new CellData(-2, 3, BlockShape.Circle, H(6), gold: true));
            }
            return L;
        }

        static int[] RowPattern(SeededRandom rng, double d, bool symmetric)
        {
            // column sets that read as designed rows; denser ones come in as the difficulty rises
            int[][] light = { new[] { 0, 3, 6 }, new[] { 1, 5 }, new[] { 2, 3, 4 }, new[] { 0, 6 }, new[] { 1, 3, 5 }, new[] { 3 } };
            int[][] mid = { new[] { 0, 1, 5, 6 }, new[] { 1, 2, 4, 5 }, new[] { 0, 2, 4, 6 }, new[] { 0, 1, 3, 5, 6 }, new[] { 2, 3, 4 }, new[] { 1, 3, 5 } };
            int[][] heavy = { new[] { 0, 1, 2, 3, 4, 5, 6 }, new[] { 0, 1, 2, 4, 5, 6 }, new[] { 0, 2, 3, 4, 6 }, new[] { 1, 2, 3, 4, 5 } };
            double roll = rng.NextDouble();
            int[][] set = roll < 0.45 - 0.3 * d ? light : roll < 0.85 - 0.25 * d ? mid : heavy;
            int[] cols = set[rng.Next(set.Length)];
            if (!symmetric && rng.Chance(0.5))
            {
                // an off-balance row: drop or add a column
                var list = cols.ToList();
                int c = rng.Range(0, 6);
                if (list.Contains(c) && list.Count > 1) list.Remove(c); else if (!list.Contains(c)) list.Add(c);
                cols = list.ToArray();
            }
            return cols;
        }

        static BlockShape PickShape(SeededRandom rng, int world, int col, int row)
        {
            double roll = rng.NextDouble();
            if (world >= 2)
            {
                if (roll < 0.18) return BlockShape.Hex;
                if (roll < 0.30)
                {
                    // triangles lean outward at the edges, inward in the middle
                    bool left = col < 3;
                    bool top = rng.Chance(0.5);
                    if (left) return top ? BlockShape.TriTL : BlockShape.TriBL;
                    return top ? BlockShape.TriTR : BlockShape.TriBR;
                }
            }
            return roll < 0.66 ? BlockShape.Square : BlockShape.Circle;
        }

        static BlockShape Mirror(BlockShape s)
        {
            switch (s)
            {
                case BlockShape.TriTL: return BlockShape.TriTR;
                case BlockShape.TriTR: return BlockShape.TriTL;
                case BlockShape.TriBL: return BlockShape.TriBR;
                case BlockShape.TriBR: return BlockShape.TriBL;
                default: return s;
            }
        }

        static void Place(Dictionary<(int, int), CellData> grid, CellData c, bool symmetric)
        {
            grid[(c.row, c.col)] = c;
            if (!symmetric || c.col == 3) return;
            var m = c;
            m.col = 6 - c.col;
            m.shape = Mirror(c.shape);
            if (m.kind == PieceKind.Basket) m.dir = -c.dir;
            grid[(m.row, m.col)] = m;
        }

        static List<(int r, int c)> FreeCells(Dictionary<(int, int), CellData> grid, int minRow, int maxRow)
        {
            var free = new List<(int, int)>();
            for (int r = minRow; r <= maxRow; r++)
                for (int c = 0; c < 7; c++)
                    if (!grid.ContainsKey((r, c))) free.Add((r, c));
            return free;
        }

        static List<(int r, int c)> Solids(Dictionary<(int, int), CellData> grid, Func<CellData, bool> where = null)
            => grid.Where(kv => kv.Value.kind == PieceKind.Date && (where == null || where(kv.Value))).Select(kv => kv.Key).OrderBy(k => k.Item1).ThenBy(k => k.Item2).ToList();

        static void AddSpecials(LevelData L, Dictionary<(int, int), CellData> grid, SeededRandom rng, int world, double d, bool teaching, bool symmetric, double hpBase)
        {
            int minRow = grid.Keys.Min(k => k.Item1), maxRow = grid.Keys.Max(k => k.Item1);
            int Count(PieceKind k, int lo, int hi)
            {
                bool isNew = Array.IndexOf(NewPieces(world), k) >= 0;
                if (!Allows(world, k)) return 0;
                if (teaching && isNew) return Math.Max(2, hi);
                if (!isNew && rng.Chance(0.45)) return 0;                     // older pieces show up in about half the levels
                return rng.Range(lo, hi);
            }
            void Pickup(PieceKind k, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    var free = FreeCells(grid, Math.Max(minRow, -3), Math.Min(maxRow + 1, 6));
                    if (symmetric) free = free.Where(f => f.c <= 3).ToList();
                    if (free.Count == 0) return;
                    var (r, c) = free[rng.Next(free.Count)];
                    Place(grid, CellData.Piece(r, c, k), symmetric);
                    if (symmetric && c != 3) i++;
                }
            }
            void Convert(PieceKind k, int n, double hpMul, Func<CellData, bool> where = null)
            {
                for (int i = 0; i < n; i++)
                {
                    var pool = Solids(grid, where);
                    if (symmetric) pool = pool.Where(p => p.c <= 3).ToList();
                    if (pool.Count == 0) return;
                    var key = pool[rng.Next(pool.Count)];
                    var cell = grid[key];
                    cell.kind = k;
                    if (k == PieceKind.Firecracker) { cell.hp = Math.Max(1, (int)Math.Round(hpBase * 0.35)); cell.shape = BlockShape.Square; }
                    else cell.hp = Math.Max(1, (int)Math.Round(cell.hp * hpMul));
                    if (k == PieceKind.Basket) { cell.shape = rng.Chance(0.5) ? BlockShape.Square : BlockShape.Circle; cell.dir = rng.Chance(0.5) ? 1 : -1; }
                    if (k == PieceKind.Honeycomb) cell.shape = BlockShape.Hex;
                    if (k == PieceKind.Lizard) cell.shape = BlockShape.Circle;
                    if (k == PieceKind.Rock || k == PieceKind.Offshoot) cell.shape = BlockShape.Square;
                    Place(grid, cell, symmetric);
                    if (symmetric && key.c != 3) i++;
                }
            }

            Pickup(PieceKind.Football, Count(PieceKind.Football, 1, 3) + (d < 0.25 ? 1 : 0));
            Pickup(PieceKind.Coffee, Count(PieceKind.Coffee, 1, 2));
            Convert(PieceKind.Firecracker, Count(PieceKind.Firecracker, 1, 2), 1);
            Convert(PieceKind.Basket, Count(PieceKind.Basket, 1, 2), 1.0, c => c.row >= 0);
            Pickup(PieceKind.Pinwheel, Count(PieceKind.Pinwheel, 1, 2));
            Convert(PieceKind.Honeycomb, Math.Min(2, Count(PieceKind.Honeycomb, 0, 2)), 1.2);
            Convert(PieceKind.Offshoot, Count(PieceKind.Offshoot, 1, 2), 1.2, c => c.row <= 2);
            Convert(PieceKind.Rock, Count(PieceKind.Rock, 1, 2), 1.3, c => c.row <= 1);
            Convert(PieceKind.Lizard, Count(PieceKind.Lizard, 1, 3), 0.9);
            if (Allows(world, PieceKind.Door) && (teaching || rng.Chance(0.55))) AddDoors(grid, rng, minRow, maxRow, symmetric);
            // keep the honeycomb rule even when mirrored
            var honey = grid.Where(kv => kv.Value.kind == PieceKind.Honeycomb).Select(kv => kv.Key).ToList();
            for (int i = 2; i < honey.Count; i++) { var c = grid[honey[i]]; c.kind = PieceKind.Date; grid[honey[i]] = c; }
        }

        static void AddDoors(Dictionary<(int, int), CellData> grid, SeededRandom rng, int minRow, int maxRow, bool symmetric)
        {
            var free = FreeCells(grid, Math.Max(0, minRow), Math.Min(6, maxRow + 2));
            var left = free.Where(f => f.c <= 2).ToList();
            var right = free.Where(f => f.c >= 4).ToList();
            if (left.Count == 0 || right.Count == 0) return;
            var a = left[rng.Next(left.Count)];
            var b = symmetric && !grid.ContainsKey((a.r + 2 > 6 ? a.r : a.r + 2, 6 - a.c)) ? (a.r + 2 > 6 ? a.r : a.r + 2, 6 - a.c) : right[rng.Next(right.Count)];
            int pair = 1 + grid.Values.Count(c => c.kind == PieceKind.Door) / 2;
            grid[a] = CellData.Piece(a.r, a.c, PieceKind.Door, 0, BlockShape.Square, pair);
            grid[b] = CellData.Piece(b.Item1, b.Item2, PieceKind.Door, 0, BlockShape.Square, pair);
        }

        static int MakeGold(Dictionary<(int, int), CellData> grid, SeededRandom rng, int n)
        {
            int made = 0;
            for (int i = 0; i < n; i++)
            {
                var pool = Solids(grid, c => !c.gold);
                if (pool.Count == 0) break;
                var key = pool[rng.Next(pool.Count)];
                var cell = grid[key];
                cell.gold = true;
                cell.hp = Math.Max(1, (int)Math.Round(cell.hp * 0.8));
                grid[key] = cell;
                made++;
            }
            return made;
        }
    }

    /// <summary>Sets each level's strength so the tester's win rate lands in the target band, then sets its star scores.</summary>
    public static class Tuner
    {
        public sealed class Result
        {
            public LevelData Level;
            public TestReport Report;
            public double Strength;
            public int Iterations;
        }

        public static Result Tune(int world, int index, int searchPlays = 32, int finalPlays = 80, Action<string> log = null, bool parallel = false)
        {
            int id = Generator.LevelId(world, index);
            bool boss = index == Generator.LevelsPerWorld;
            var (lo, hi) = Generator.TargetBand(id, boss);
            double sLo = 0.15, sHi = 8, s = 1.0;
            LevelData level = null;
            TestReport rep = null;
            int it = 0;
            for (; it < 9; it++)
            {
                level = Generator.Make(world, index, s);
                rep = Tester.Run(level, searchPlays, 17 + it, BotProfile.Player, null, 45, parallel);
                log?.Invoke($"L{id} s={s:0.000} {rep}");
                if (rep.WinRate > hi) sLo = s;
                else if (rep.WinRate < lo) sHi = s;
                else break;
                s = Math.Sqrt(sLo * sHi);
                if (sHi / sLo < 1.04) break;
            }
            level = Generator.Make(world, index, s);
            rep = Tester.Run(level, finalPlays, 99, BotProfile.Player, null, 45, parallel);
            (level.twoStars, level.threeStars) = Tester.PlayerStars(level, rep.TwoStars, rep.ThreeStars);
            return new Result { Level = level, Report = rep, Strength = s, Iterations = it + 1 };
        }

        /// <summary>
        /// A slower, steadier pass for levels the first pass left outside their band: twice the plays,
        /// then up to five corrective steps on strength, keeping whichever version lands nearest the band's middle.
        /// </summary>
        public static Result TuneCareful(int world, int index, Action<string> log = null, bool parallel = false)
        {
            int id = Generator.LevelId(world, index);
            bool boss = index == Generator.LevelsPerWorld;
            var (lo, hi) = Generator.TargetBand(id, boss);
            double mid = (lo + hi) / 2;
            var best = Tune(world, index, 64, 200, log, parallel);
            double s = best.Strength;
            for (int k = 0; k < 5 && (best.Report.WinRate < lo || best.Report.WinRate > hi); k++)
            {
                // win rate falls as strength rises: step in log space by how far off the middle the last try was
                double miss = best.Report.WinRate - mid;
                s = Math.Max(0.1, Math.Min(12, s * Math.Exp(miss * 3.0)));
                var level = Generator.Make(world, index, s);
                var rep = Tester.Run(level, 200, 300 + k, BotProfile.Player, null, 45, parallel);
                log?.Invoke($"L{id} careful s={s:0.000} {rep}");
                if (Math.Abs(rep.WinRate - mid) < Math.Abs(best.Report.WinRate - mid))
                {
                    (level.twoStars, level.threeStars) = Tester.PlayerStars(level, rep.TwoStars, rep.ThreeStars);
                    best = new Result { Level = level, Report = rep, Strength = s, Iterations = best.Iterations + 1 };
                }
                else s = best.Strength;
            }
            return best;
        }
    }
}
