using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Alhaq.Core;

namespace Alhaq.LevelLab
{
    /// <summary>
    /// Generates and tunes the levels with the automatic tester, then writes them as level files into
    /// Assets/_Game/Resources/Levels so the game loads them. Usage: all | world N | level ID... | test ID [plays] | waves [game level...]
    /// </summary>
    public static class Program
    {
        static string _root;

        public static int Main(string[] args)
        {
            _root = FindProjectRoot();
            string outDir = Path.Combine(_root, "Assets", "_Game", "Resources", "Levels");
            Directory.CreateDirectory(outDir);
            string mode = args.Length > 0 ? args[0] : "all";
            var sw = Stopwatch.StartNew();

            if (mode == "test")
            {
                int id = int.Parse(args[1]);
                int plays = args.Length > 2 ? int.Parse(args[2]) : 100;
                var file = Path.Combine(outDir, $"level_{id:000}.json");
                var level = LevelFile.FromJson(File.ReadAllText(file));
                var rep = Tester.Run(level, plays, 1234, BotProfile.Player, null, 45, true);
                Console.WriteLine($"L{id} {rep}  ({sw.Elapsed.TotalSeconds:0.0}s)");
                return 0;
            }

            if (mode == "daily")
            {
                // تحدي اليوم: a month of longer mid-world levels, one per day, tuned a little harder than normal levels
                int count = args.Length > 1 ? int.Parse(args[1]) : 31;
                string dailyDir = Path.Combine(_root, "Assets", "_Game", "Resources", "Daily");
                Directory.CreateDirectory(dailyDir);
                int made = 0;
                Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, k =>
                {
                    int world = 1 + k % Generator.Worlds;
                    int index = 14 + (k * 5) % 10;
                    double lo = 0.50, hi = 0.68, sLo = 0.15, sHi = 8, s = 1.0;
                    LevelData level = null;
                    TestReport rep = null;
                    for (int it = 0; it < 9; it++)
                    {
                        level = Generator.Make(world, index, s, 100 + k);
                        rep = Tester.Run(level, 48, 41 + it, BotProfile.Player, null, 45, false);
                        if (rep.WinRate > hi) sLo = s; else if (rep.WinRate < lo) sHi = s; else break;
                        s = Math.Sqrt(sLo * sHi);
                        if (sHi / sLo < 1.04) break;
                    }
                    level = Generator.Make(world, index, s, 100 + k);
                    level.balls += 2;                         // a longer level: more balls, and the goal stretched to match
                    if (level.goal == GoalType.SurviveTurns) level.goalCount += 3;
                    rep = Tester.Run(level, 120, 777, BotProfile.Player, null, 45, false);
                    level.id = 1000 + k + 1;
                    level.boss = false;
                    level.harvestTurn = 0;
                    level.name = "تحدي اليوم";
                    level.twoStars = rep.TwoStars;
                    level.threeStars = rep.ThreeStars;
                    File.WriteAllText(Path.Combine(dailyDir, $"daily_{k + 1:00}.json"), LevelFile.ToJson(level) + "\n");
                    int n = System.Threading.Interlocked.Increment(ref made);
                    Console.WriteLine($"[{n}/{count}] daily {k + 1} w{world}.{index} {level.goal} s={s:0.00} {rep}");
                });
                Console.WriteLine($"done {count} daily levels in {sw.Elapsed.TotalMinutes:0.0} min");
                return 0;
            }

            if (mode == "weekly")
            {
                // تحدي الأسبوع: a long, harder level for each week, played again and again for a better score (12 in turn)
                int count = args.Length > 1 ? int.Parse(args[1]) : 12;
                string weeklyDir = Path.Combine(_root, "Assets", "_Game", "Resources", "Weekly");
                Directory.CreateDirectory(weeklyDir);
                int made = 0;
                Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, k =>
                {
                    int world = 2 + k % 4;
                    int index = 18 + (k * 3) % 7;
                    double lo = 0.45, hi = 0.62, sLo = 0.15, sHi = 8, s = 1.0;
                    LevelData level = null;
                    TestReport rep = null;
                    for (int it = 0; it < 9; it++)
                    {
                        level = Weekly(world, index, s, k);
                        rep = Tester.Run(level, 48, 61 + it, BotProfile.Player, null, 50, false);
                        if (rep.WinRate > hi) sLo = s; else if (rep.WinRate < lo) sHi = s; else break;
                        s = Math.Sqrt(sLo * sHi);
                        if (sHi / sLo < 1.04) break;
                    }
                    level = Weekly(world, index, s, k);
                    rep = Tester.Run(level, 120, 991, BotProfile.Player, null, 50, false);
                    (level.twoStars, level.threeStars) = Tester.PlayerStars(level, rep.TwoStars, rep.ThreeStars);
                    File.WriteAllText(Path.Combine(weeklyDir, $"weekly_{k + 1:00}.json"), LevelFile.ToJson(level) + "\n");
                    int n = System.Threading.Interlocked.Increment(ref made);
                    Console.WriteLine($"[{n}/{count}] weekly {k + 1} w{world}.{index} {level.goal} s={s:0.00} {rep} player stars {level.twoStars}/{level.threeStars}");
                });
                Console.WriteLine($"done {count} weekly levels in {sw.Elapsed.TotalMinutes:0.0} min");
                return 0;
            }

            if (mode == "waves") return Waves.Run(outDir, _root, args.Skip(1).Select(int.Parse).ToArray());

            int[] ids;
            bool careful = mode == "retune";
            if (mode == "world") { int w = int.Parse(args[1]); ids = Enumerable.Range(1, Generator.LevelsPerWorld).Select(i => Generator.LevelId(w, i)).ToArray(); }
            else if (mode == "level" || mode == "retune") ids = args.Skip(1).Select(int.Parse).ToArray();
            else ids = Enumerable.Range(1, Generator.Worlds * Generator.LevelsPerWorld).ToArray();

            var lines = new ConcurrentBag<string>();
            int done = 0;
            var opts = new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount };
            Parallel.ForEach(ids.OrderByDescending(i => i), opts, id =>
            {
                var (world, index) = Generator.FromId(id);
                var t = Stopwatch.StartNew();
                var res = careful ? Tuner.TuneCareful(world, index) : Tuner.Tune(world, index);
                File.WriteAllText(Path.Combine(outDir, $"level_{id:000}.json"), LevelFile.ToJson(res.Level) + "\n");
                int n = System.Threading.Interlocked.Increment(ref done);
                string line = $"{id},{world},{index},{res.Level.goal},{res.Level.goalCount},{res.Level.balls},{res.Level.cells.Count},{res.Strength:0.000},{res.Report.WinRate:0.00},{res.Report.AvgTurnsWon:0.0},{res.Level.twoStars},{res.Level.threeStars},{res.Report.AvgDates:0},{res.Iterations}";
                lines.Add(line);
                Console.WriteLine($"[{n}/{ids.Length}] L{id} w{world}.{index} {res.Level.goal} s={res.Strength:0.00} {res.Report}  {t.Elapsed.TotalSeconds:0}s");
            });

            string report = Path.Combine(_root, "Tools", "LevelLab", "report.csv");
            var all = File.Exists(report) ? File.ReadAllLines(report).Skip(1).Where(l => !ids.Contains(int.Parse(l.Split(',')[0]))).ToList() : new System.Collections.Generic.List<string>();
            all.AddRange(lines);
            File.WriteAllLines(report, new[] { "id,world,index,goal,count,balls,cells,strength,winrate,turns,two,three,dates,iterations" }
                .Concat(all.OrderBy(l => int.Parse(l.Split(',')[0]))));
            Console.WriteLine($"done {ids.Length} levels in {sw.Elapsed.TotalMinutes:0.0} min");
            return 0;
        }

        /// <summary>A weekly level: a late level of worlds 2–5 in its own variant, three balls longer, never a harvest day.</summary>
        static LevelData Weekly(int world, int index, double strength, int k)
        {
            var level = Generator.Make(world, index, strength, 300 + k);
            level.balls += 3;
            if (level.goal == GoalType.SurviveTurns) level.goalCount += 4;
            level.id = 2000 + k + 1;
            level.boss = false;
            level.harvestTurn = 0;
            level.name = "تحدي الأسبوع";
            return level;
        }

        static string FindProjectRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets"))) dir = dir.Parent;
            return dir?.FullName ?? Directory.GetCurrentDirectory();
        }
    }
}
