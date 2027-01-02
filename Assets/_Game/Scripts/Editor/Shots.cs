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
        const int W = 585, H = 1266;
        static IEnumerator<int> _script;     // each step gives the frames to wait before the next one
        static int _wait, _seen = -1;
        const int Idle = -1;                 // one frame of play that nobody looks at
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
            Hud.InsetForShots = 58.5f;                             // an iPhone 15 Pro: the island is painted on each picture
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
                // the panel is drawn only for the frames around a picture: drawing is all the time there is here (no graphics card)
                var root = App.I.Ui.Doc.rootVisualElement;
                root.style.visibility = _wait >= 0 && _wait <= 3 ? StyleKeyword.Null : new StyleEnum<Visibility>(Visibility.Hidden);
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
            // the Dynamic Island: 126 x 37 points, 11 from the top, on a screen 393 points wide
            float u = W / 393f, cy = 29.5f * u, r = 18.5f * u, half = 63f * u - r;
            for (int y = (int)(cy - r) - 1; y <= cy + r + 1; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - W / 2f) - half), dy = y - cy;
                    if (dx * dx + dy * dy < r * r) a[(H - 1 - y) * W + x] = new Color32(0, 0, 0, 255);
                }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false);
            t.SetPixels32(a);
            File.WriteAllBytes("Logs/Shots/" + (_n++).ToString("000") + "_" + name + ".jpg", t.EncodeToJPG(88));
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

        /// <summary>The script in parts, so several machines can share it: -part 1 to 7 on the command line, all of them without.</summary>
        static IEnumerator<int> Script(App app)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-part");
            int part = at >= 0 && at + 1 < args.Length ? int.Parse(args[at + 1]) : 0;
            _n = part * 100;
            foreach (int w in Common(app)) yield return w;
            var parts = new Func<App, IEnumerable<int>>[] { Pages, Maps, Levels, Kick, Wins, Shop, FullGame };
            for (int i = 0; i < parts.Length; i++)
                if (part == 0 || part == i + 1) foreach (int w in parts[i](app)) yield return w;
        }

        static IEnumerable<int> Common(App app)
        {
            var p = app.Profile;
            p.allLevels = p.tutorialDone = p.footballScene = p.notifyAsked = true;
            p.coins = 5000;
            foreach (var t in Tips.All) p.tips.Add(t.id);
            Beaten(p, 24);
            yield return 3;
        }

        static IEnumerable<int> Pages(App app)
        {
            var p = app.Profile;
            Shot("title_in_1");
            yield return 6; Shot("title_in_2");
            yield return 8; Shot("title_in_3");
            yield return 60; Shot("title");
            Beaten(p, 50); app.ShowTitle(); yield return 5; app.ShowMap(); yield return 50; app.Ui.PopAll(); yield return 15;
            app.OpenLevelCard(30); yield return 30; Shot("level_card"); app.Ui.PopAll(); yield return 15;
            app.OpenGift(); yield return 40; Shot("gift"); app.Ui.PopAll(); yield return 15;
            Cards.Challenges(app); yield return 40; Shot("challenges"); app.Ui.PopAll(); yield return 15;
            app.OpenSettings(); yield return 40; Shot("settings"); app.Ui.PopAll(); yield return 15;
            app.OpenAchievements(); yield return 40; Shot("achievements"); app.Ui.PopAll(); yield return 15;
            app.OpenMissions(); yield return 40; Shot("missions"); app.Ui.PopAll(); yield return 15;
            app.OpenLeague(); yield return 40; Shot("league"); app.Ui.PopAll(); yield return 15;
            for (int page = 0; page < 3; page++) { app.OpenShop(page); yield return 45; Shot("shop_" + page); }
        }

        /// <summary>
        /// The page that sells the full game, then Unity's pretend store: its sheet closed, the game bought, the purchase
        /// restored. The whole path but the real stores.
        /// </summary>
        static IEnumerable<int> FullGame(App app)
        {
            var p = app.Profile;
            Beaten(p, 25); app.ShowTitle(); yield return 5; app.ShowMap(); yield return 50; app.Ui.PopAll(); yield return 12;
            Cards.Privacy(app); yield return 40; Shot("privacy"); app.Ui.PopAll(); yield return 15;
            p.allLevels = false;
            app.OpenSettings(); yield return 40; Shot("settings_with_ads"); app.Ui.PopAll(); yield return 15;
            AdMail.Seen("TEMP-first"); AdMail.Seen("TEMP-second"); AdMail.NotSeen(); AdMail.Seen("TEMP-third");
            Cards.ReportAd(app); yield return 40; Shot("report_ad"); AdMail.Copy(); Debug.Log("[Shots] COPIED\n" + GUIUtility.systemCopyBuffer + "\n[Shots] END"); app.Ui.Toast("انتسخ البلاغ، الصقه في أي إيميل"); yield return 12; Shot("report_toast");
            p.allLevels = true; Debug.Log("[Shots] offer bought with a code: " + AdMail.Offer(true)); PlayerPrefs.DeleteKey("ads.seen"); Debug.Log("[Shots] offer bought without: " + AdMail.Offer(true) + ", not bought: " + AdMail.Offer(false)); p.allLevels = false; app.Ui.PopAll(); yield return 15;
            for (int i = 0; i < 300 && !Purchases.Available; i++) yield return Idle;
            Cards.UnlockAll(app); yield return 40; Shot("unlock");
            Debug.Log("[Shots] store: " + (Purchases.Available ? "gave the product at " + Purchases.Price(Purchases.UnlockAllId) : "no answer"));
            string answer = null;
            void Heard(StoreAnswer a) => answer = a.ToString();
            if (Application.isBatchMode) yield break;

            Purchases.Buy(Purchases.UnlockAllId, Heard);
            for (int i = 0; i < 60 && answer == null; i++) { PressStore(false); yield return Idle; }
            Debug.Log("[Shots] sheet closed: " + (answer ?? "no answer") + ", full game open: " + p.allLevels);

            answer = null;
            Purchases.Buy(Purchases.UnlockAllId, Heard);
            for (int i = 0; i < 60 && answer == null; i++) { PressStore(true); yield return Idle; }
            yield return 40; Shot("unlock_after");
            Debug.Log("[Shots] purchase: " + (answer ?? "no answer") + ", full game open: " + p.allLevels + ", page closed: " + !app.Ui.HasPopup);

            answer = null;
            p.allLevels = false;
            Purchases.Restore(Heard);
            for (int i = 0; i < 60 && answer == null; i++) yield return Idle;
            Debug.Log("[Shots] restore: " + (answer ?? "no answer") + ", full game open: " + p.allLevels);
        }

        /// <summary>Press Buy or Cancel on the pretend store's sheet, once it is up (Unity IAP's own window, UIFakeStoreWindow).</summary>
        static void PressStore(bool buy)
        {
            var sheet = GameObject.Find("UIFakeStoreWindow");
            if (sheet != null) sheet.SendMessage(buy ? "OnOkClicked" : "OnCancelClicked", SendMessageOptions.DontRequireReceiver);
        }

        /// <summary>Each kid's head pieces and ready looks.</summary>
        static IEnumerable<int> Shop(App app)
        {
            foreach (var hero in new[] { Hero.Hamoudi, Hero.Roya })
            {
                app.Profile.hero = hero;
                app.OpenShop(0); yield return 45; Shot("head_" + hero);
                app.ShopForShots.ShowOutfits(); yield return 20; Shot("ready_" + hero);
                app.ShowMap(); yield return 30;
            }
        }

        static IEnumerable<int> Maps(App app)
        {
            var p = app.Profile;
            foreach (int at in new[] { 6, 9, 22, 47, 71, 97, 115 })
            {
                Beaten(p, at); app.ShowTitle(); yield return 5; app.ShowMap(); yield return 50; app.Ui.PopAll(); yield return 12; Shot("map_" + at);
            }
        }

        static IEnumerable<int> Levels(App app)
        {
            var p = app.Profile;
            Beaten(p, 115);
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
        }

        static IEnumerable<int> Kick(App app)
        {
            var p = app.Profile;
            Beaten(p, 115);
            // a kick, picture by picture: bunches crack, sparks fly to the goal
            p.hero = Hero.Hamoudi;
            Begin(app, 24, Theme.Day); yield return 75; app.Ui.PopAll(); app.Session.Paused = false; yield return 10;
            foreach (var b in app.Session.Loop.Board.Blocks) if (b.Solid) b.Hp = 1;
            yield return 5;
            app.Session.Fire(new Vec2(0.32, -1));
            for (int i = 0; i < 40 && app.Session.Loop.Sim.Breaks == 0; i++) yield return Idle;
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
        }

        static IEnumerable<int> Wins(App app)
        {
            var p = app.Profile;
            Beaten(p, 30);
            // the last bunch and the win
            foreach (var hero in new[] { Hero.Hamoudi, Hero.Roya })
            {
                p.hero = hero;
                Begin(app, 12, hero == Hero.Roya ? Theme.Night : Theme.Day); yield return 75; app.Ui.PopAll(); app.Session.Paused = false; yield return 10;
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
                    for (int i = 0; i < 240 && s.Loop.Phase == Phase.Flying && s.Loop.Sim.Breaks == 0; i++) yield return Idle;
                    if (s.Loop.Sim.Breaks > 0) { yield return 2; Shot("last_1"); yield return 5; Shot("last_2"); }
                    for (int i = 0; i < 400 && s.Loop.Phase == Phase.Flying; i++) yield return Idle;
                }
                yield return 12; Shot("win_1");
                yield return 18; Shot("win_2");
                yield return 60; Shot("win_card_1");
                yield return 60; Shot("win_card");
                app.Ui.PopAll();
            }
            // the goat gets the dates
            Begin(app, 24, Theme.Winter); yield return 60; app.Ui.PopAll(); app.Session.Paused = false; yield return 5;
            int down = app.Rules.GoatRow - 1 - app.Session.Loop.Board.LowestRow;
            foreach (var b in app.Session.Loop.Board.Blocks) b.Row += down;
            app.Session.Debugged(); yield return 20;
            app.Session.Fire(new Vec2(-1, -0.2));
            for (int i = 0; i < 700 && app.Session.Loop.Phase == Phase.Flying; i++) yield return Idle;
            yield return 10; Shot("lose_1");
            yield return 14; Shot("lose_2");
            yield return 110; Shot("lose_card");
        }
    }
}
