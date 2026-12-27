using System;
using System.Collections.Generic;
using System.IO;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// The save file in Application.persistentDataPath: written to a temporary file first and then swapped in,
    /// with the previous save kept as a backup, so a crash mid-write never loses progress.
    /// </summary>
    public static class ProfileStore
    {
        static string Dir => Application.persistentDataPath;
        static string MainPath => Path.Combine(Dir, "profile.json");
        static string TempPath => Path.Combine(Dir, "profile.tmp");
        static string BackupPath => Path.Combine(Dir, "profile.bak");

        public static Profile Load()
        {
            foreach (var path in new[] { MainPath, BackupPath })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    string text = File.ReadAllText(path);
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    return Profile.FromJson(text);
                }
                catch (Exception e) { Debug.LogWarning("[Alhaq] could not read " + path + ": " + e.Message); }
            }
            return new Profile();
        }

        /// <summary>True when the file is written: a purchase is only closed at the store after that (Purchases).</summary>
        public static bool Save(Profile p)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(TempPath, p.ToJson());
                if (File.Exists(MainPath)) File.Copy(MainPath, BackupPath, true);
                if (File.Exists(MainPath)) File.Delete(MainPath);
                File.Move(TempPath, MainPath);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[Alhaq] could not save: " + e.Message); return false; }
        }

        static string RunPath => Path.Combine(Dir, "run.json");

        /// <summary>The level in progress (SavedRun), next to the save; null text removes it.</summary>
        public static void SaveRun(string json)
        {
            try
            {
                if (json == null) { if (File.Exists(RunPath)) File.Delete(RunPath); return; }
                File.WriteAllText(RunPath + ".tmp", json);
                if (File.Exists(RunPath)) File.Delete(RunPath);
                File.Move(RunPath + ".tmp", RunPath);
            }
            catch (Exception e) { Debug.LogWarning("[Alhaq] could not keep the level in progress: " + e.Message); }
        }

        public static SavedRun LoadRun(GameRules rules)
        {
            try { return File.Exists(RunPath) ? SavedRun.Read(rules, File.ReadAllText(RunPath)) : null; }
            catch (Exception e) { Debug.LogWarning("[Alhaq] could not read the level in progress: " + e.Message); return null; }
        }

        public static void Wipe()
        {
            SaveRun(null);
            foreach (var path in new[] { MainPath, TempPath, BackupPath })
                try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }

    /// <summary>The level files (125 made, 116 played: see Chapters) and the daily challenge files under Resources, loaded on demand.</summary>
    public static class LevelLibrary
    {
        static readonly Dictionary<int, LevelData> Cache = new Dictionary<int, LevelData>();
        static int _dailyCount = -1;

        public static LevelData Get(int id)
        {
            if (Cache.TryGetValue(id, out var L)) return L;
            // the files are numbered 25 to a world; the game's chapter 1 is shorter (Chapters.Source)
            int file = id >= 1 && id <= Profile.MaxLevel ? Chapters.Source(id) : id;
            var asset = Resources.Load<TextAsset>("Levels/level_" + file.ToString("000"));
            if (asset != null) L = LevelFile.FromJson(asset.text);
            if (L == null || L.cells.Count == 0)
            {
                // a missing file never blocks play: generate the same level the tools would
                var (w, i) = Generator.FromId(Chapters.Source(Mathf.Clamp(id, 1, Profile.MaxLevel)));
                L = Generator.Make(w, i);
                Debug.LogWarning("[Alhaq] level file " + id + " missing; generated it");
            }
            if (id >= 1 && id <= Profile.MaxLevel) L.id = id;          // the game's number, not the file's
            L.world = Progress.WorldOf(Mathf.Clamp(L.id, 1, Profile.MaxLevel));
            Cache[id] = L;
            return L;
        }

        /// <summary>تحدي اليوم for a given day: the month's files in turn.</summary>
        public static LevelData Daily(DateTime localDate)
        {
            if (_dailyCount < 0)
            {
                _dailyCount = 0;
                while (Resources.Load<TextAsset>("Daily/daily_" + (_dailyCount + 1).ToString("00")) != null) _dailyCount++;
            }
            int day = Progress.DayNumber(localDate);
            if (_dailyCount == 0) return Get(Mathf.Clamp(20 + ((day % 100) + 100) % 100, 20, Profile.MaxLevel));
            int k = ((day % _dailyCount) + _dailyCount) % _dailyCount + 1;
            var asset = Resources.Load<TextAsset>("Daily/daily_" + k.ToString("00"));
            var L = LevelFile.FromJson(asset.text);
            if (L.id <= Profile.MaxLevel) L.id = 1000 + k;
            if (string.IsNullOrEmpty(L.name)) L.name = "تحدي اليوم";
            return L;
        }

        /// <summary>تحدي الأسبوع for the week of a given day: the weekly files in turn (ids 2001 and up).</summary>
        public static LevelData Weekly(DateTime localDate)
        {
            if (_weeklyCount < 0)
            {
                _weeklyCount = 0;
                while (Resources.Load<TextAsset>("Weekly/weekly_" + (_weeklyCount + 1).ToString("00")) != null) _weeklyCount++;
            }
            int week = Progress.WeekNumber(localDate);
            LevelData L;
            int k;
            if (_weeklyCount == 0)
            {
                // no weekly files: a daily level stands in, three balls longer
                L = Daily(localDate.AddDays(3));
                L.balls += 3;
                k = ((week % 50) + 50) % 50 + 1;
            }
            else
            {
                k = ((week % _weeklyCount) + _weeklyCount) % _weeklyCount + 1;
                L = LevelFile.FromJson(Resources.Load<TextAsset>("Weekly/weekly_" + k.ToString("00")).text);
            }
            L.id = WeeklyBase + k;
            L.boss = false;
            L.harvestTurn = 0;
            L.name = "تحدي الأسبوع";
            return L;
        }

        static int _weeklyCount = -1;
        public const int WeeklyBase = 2000;

        public static bool IsDaily(LevelData L) => L.id > Profile.MaxLevel && L.id < WeeklyBase && !L.endless;
        public static bool IsWeekly(LevelData L) => L.id > WeeklyBase && !L.endless;
        /// <summary>تحدي اليوم or تحدي الأسبوع: not on the map, no stars kept.</summary>
        public static bool IsSpecial(LevelData L) => L.id > Profile.MaxLevel;
    }
}
