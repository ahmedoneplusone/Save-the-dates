using System;
using System.Collections.Generic;
using System.IO;
using Alhaq.Core;
using Alhaq.Game;
using Alhaq.Game.Meta;
using Alhaq.Game.Play;
using Alhaq.Game.UI;
using Alhaq.Game.UI.Screens;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// Pictures of the running game without a PC (.github/workflows/shots.yml): it plays the game in batch mode, walks through
    /// its screens and a few moments of play, and writes what the player would see to Logs/Shots. Time runs at a fixed
    /// 30 frames a second however slow the machine is, so the animations come out the same.
    /// </summary>
    public static class Shots
    {
        const int W = 780, H = 1688;
        static IEnumerator<int> _script;     // each step gives the frames to wait before the next one
        static int _wait, _seen = -1;
        static double _started;
        static RenderTexture _world, _ui;
        static Camera _cam;
        static int _n, _ticks;

        public static void Run()
        {
            Directory.CreateDirectory("Logs/Shots");
            EditorSceneManager.OpenScene(PrototypeSetup.ScenePath, OpenSceneMode.Single);
            _started = EditorApplication.timeSinceStartup;
            _script = null;
            SessionState.SetBool(Key, true);
            EditorPrefs.SetInt("ApplicationIdleTime", 0);          // no waiting between frames
            EditorPrefs.SetInt("InteractionMode", 1);
            Hook();
            EditorApplication.LockReloadAssemblies();               // a reload in play mode would wipe the running game
            EditorApplication.EnterPlaymode();
        }

        const string Key = "Alhaq.Shots";

        static void Hook()
        {
            EditorApplication.update -= Step; EditorApplication.update += Step;
            App.EditorTick = Step;
            EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        }

        static void Changed(PlayModeStateChange c) => Debug.Log("[Shots] " + c);

        // in case the scripts are loaded again on the way into play mode
        [InitializeOnLoadMethod]
        static void Again()
        {
            if (!SessionState.GetBool(Key, false)) return;
            Debug.Log("[Shots] scripts loaded again");
            _started = EditorApplication.timeSinceStartup;
            Hook();
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Step;
            Debug.Log("[Shots] " + _n + " pictures");
            EditorApplication.Exit(code);
        }

        static void Step()
        {
            try
            {
                if (_ticks++ < 3) Debug.Log("[Shots] tick " + _ticks + ", frame " + Time.frameCount + ", app " + (App.I != null));
                if (EditorApplication.timeSinceStartup - _started > 2400) { Debug.LogError("[Shots] out of time"); Finish(_n > 0 ? 0 : 1); return; }
                if (EditorApplication.isPlaying && App.I == null && _ticks == 200)
                {
                    Debug.Log("[Shots] starting the scene again");
                    UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                }
                if (!EditorApplication.isPlaying || App.I == null || App.I.Session == null) return;
                if (_script == null) { Setup(); _script = Script(App.I); }
                if (Time.frameCount == _seen) return;
                _seen = Time.frameCount;
                if (_wait-- > 0) return;
                if (!_script.MoveNext()) { Finish(0); return; }
                _wait = _script.Current;
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }

        static void Setup()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 30;
            _world = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            _ui = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            _cam = Camera.main;
            _cam.targetTexture = _world;
            _cam.enabled = false;                 // drawn only when a picture is taken
            var ps = App.I.Ui.Doc.panelSettings;
            ps.targetTexture = _ui;
            ps.clearColor = true;
            ps.colorClearValue = new Color(0, 0, 0, 0);
        }

        static Color32[] Read(RenderTexture rt)
        {
            RenderTexture.active = rt;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            var px = t.GetPixels32();
            UnityEngine.Object.DestroyImmediate(t);
            return px;
        }

        static void Shot(string name)
        {
            _cam.Render();
            _cam.Render();                        // the first render in batch mode can bind the wrong textures
            var a = Read(_world);
            var b = Read(_ui);
            for (int i = 0; i < a.Length; i++)
            {
                int k = 255 - b[i].a;             // the panel's pixels are already multiplied by their alpha
                a[i] = new Color32((byte)Mathf.Min(255, b[i].r + a[i].r * k / 255), (byte)Mathf.Min(255, b[i].g + a[i].g * k / 255), (byte)Mathf.Min(255, b[i].b + a[i].b * k / 255), 255);
            }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false);
            t.SetPixels32(a);
            File.WriteAllBytes("Logs/Shots/" + (_n++).ToString("00") + "_" + name + ".jpg", t.EncodeToJPG(88));
            UnityEngine.Object.DestroyImmediate(t);
            Debug.Log("[Shots] " + name + " at " + (int)(EditorApplication.timeSinceStartup - _started) + " s, frame " + Time.frameCount);
        }

        static void Beaten(Profile p, int upTo)
        {
            for (int i = 1; i <= Profile.MaxLevel; i++) p.stars[i] = i <= upTo ? 1 + i % 3 : 0;
            p.lastLevel = Mathf.Min(Profile.MaxLevel, upTo + 1);
        }

        static void Begin(App app, int level, Theme sky, Weapon w = Weapon.Sling)
        {
            app.Ui.PopAll();
            app.Profile.weapon = w;
            app.Play(LevelLibrary.Get(level), new PlayOptions(Alhaq.Core.Progress.GearFor(app.Profile, level)) { sky = 1 + (int)sky });
        }

        static IEnumerator<int> Script(App app)
        {
            var p = app.Profile;
            p.allLevels = p.tutorialDone = p.footballScene = p.notifyAsked = true;
            p.coins = 5000;
            foreach (var t in Tips.All) p.tips.Add(t.id);
            Beaten(p, 24);
            yield return 3; Shot("title_in_1");
            yield return 6; Shot("title_in_2");
            yield return 8; Shot("title_in_3");
            yield return 60; Shot("title");
            app.ShowMap(); yield return 60; app.Ui.PopAll(); yield return 20; Shot("map_25");
            foreach (int at in new[] { 8, 48, 72, 98, 115 })
            {
                Beaten(p, at); app.ShowTitle(); yield return 5; app.ShowMap(); yield return 60; app.Ui.PopAll(); yield return 20; Shot("map_" + at);
            }
            Beaten(p, 50); app.ShowTitle(); yield return 5; app.ShowMap(); yield return 50; app.Ui.PopAll(); yield return 15;
            app.OpenLevelCard(30); yield return 30; Shot("level_card"); app.Ui.PopAll(); yield return 15;
            app.OpenGift(); yield return 40; Shot("gift"); app.Ui.PopAll(); yield return 15;
            Cards.Challenges(app); yield return 40; Shot("challenges"); app.Ui.PopAll(); yield return 15;
            app.OpenSettings(); yield return 40; Shot("settings"); app.Ui.PopAll(); yield return 15;
            app.OpenAchievements(); yield return 40; Shot("achievements"); app.Ui.PopAll(); yield return 15;
            app.OpenMissions(); yield return 40; Shot("missions"); app.Ui.PopAll(); yield return 15;
            app.OpenLeague(); yield return 40; Shot("league"); app.Ui.PopAll(); yield return 15;
            for (int page = 0; page < 4; page++) { app.OpenShop(page); yield return 45; Shot("shop_" + page); }
            // one level of each region, each at its own hour; then the harvest men
            var plan = new (int level, Theme sky, Weapon w, string name)[]
            {
                (12, Theme.Day, Weapon.Sling, "day"), (24, Theme.Asr, Weapon.Ball, "asr"), (52, Theme.Night, Weapon.Sling, "night"),
                (80, Theme.Winter, Weapon.Ball, "winter"), (100, Theme.Summer, Weapon.Sling, "summer"), (Regions.LastLevel(1), Theme.Day, Weapon.Sling, "boss"),
            };
            foreach (var (level, sky, w, name) in plan)
            {
                p.hero = level % 24 == 0 ? Hero.Roya : Hero.Hamoudi;
                Begin(app, level, sky, w); yield return 75; app.Ui.PopAll(); app.Session.Paused = false; yield return 20; Shot("play_" + name);
            }
            // a kick, picture by picture: bunches crack, sparks fly to the goal
            p.hero = Hero.Hamoudi;
            Begin(app, 24, Theme.Day); yield return 75; app.Ui.PopAll(); app.Session.Paused = false; yield return 10;
            foreach (var b in app.Session.Loop.Board.Blocks) if (b.Solid) b.Hp = 1;
            yield return 5;
            app.Session.Fire(new Vec2(0.32, -1));
            for (int i = 0; i < 40 && app.Session.Loop.Sim.Breaks == 0; i++) yield return 0;
            for (int i = 0; i < 9; i++) { yield return 1; Shot("break_" + i); }
            // the goat coming closer: the lowest dates one row lower each time
            for (int near = 4; near >= 1; near--)
            {
                Begin(app, 24, Theme.Asr); yield return 60; app.Ui.PopAll(); app.Session.Paused = false;
                var board = app.Session.Loop.Board;
                int down = app.Rules.GoatRow - near - board.LowestRow;
                foreach (var b in board.Blocks) b.Row += down;
                app.Session.Debugged(); yield return 60; Shot("goat_" + near);
            }
            // the last bunch and the win
            foreach (var hero in new[] { Hero.Hamoudi, Hero.Roya })
            {
                p.hero = hero;
                Begin(app, 12, Theme.Day); yield return 75; app.Ui.PopAll(); app.Session.Paused = false; yield return 10;
                Block keep = null;
                foreach (var b in app.Session.Loop.Board.Blocks)
                {
                    if (!b.Solid) continue;
                    if (keep == null && b.Row >= 2 && Mathf.Abs(b.Col - 3) <= 1) { keep = b; b.Hp = 1; } else b.Alive = false;
                }
                yield return 20;
                var s = app.Session;
                for (int tries = 0; tries < 6 && s.Loop.Phase != Phase.Won; tries++)
                {
                    if (keep != null) s.Fire(new Vec2(keep.Centre.X - s.Loop.LaunchX, keep.Centre.Y - app.Rules.LaunchY));
                    for (int i = 0; i < 240 && s.Loop.Phase == Phase.Flying && s.Loop.Sim.Breaks == 0; i++) yield return 0;
                    if (s.Loop.Sim.Breaks > 0) { yield return 2; Shot("last_1"); yield return 5; Shot("last_2"); }
                    for (int i = 0; i < 400 && s.Loop.Phase == Phase.Flying; i++) yield return 0;
                }
                yield return 12; Shot("win_1");
                yield return 18; Shot("win_2");
                yield return 60; Shot("win_card_1");
                yield return 60; Shot("win_card");
                app.Ui.PopAll();
            }
        }
    }
}
