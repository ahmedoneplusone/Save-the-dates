using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alhaq.Core;
using UnityEditor;
using UnityEngine;
using Progress = Alhaq.Core.Progress;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// The level editor from the Port Plan: a 7-column grid, a palette of shapes, strengths and specials, a Play button,
    /// and the automatic tester (the same bot and ball code the level lab uses) to check the win rate and set the stars.
    /// Alhaq ▸ Level Editor.
    /// </summary>
    public sealed class LevelEditor : EditorWindow
    {
        const string LevelsDir = "Assets/_Game/Resources/Levels";
        const int FirstRow = -3, LastRow = 9;
        int _id = 1;
        LevelData _level;
        PieceKind _kind = PieceKind.Date;
        BlockShape _shape = BlockShape.Square;
        int _hp = 10, _pair = 1, _dir = 1;
        bool _gold;
        Vector2 _scroll;
        string _report = "";
        Task<TestReport> _test;
        int _plays = 200;
        bool _dirty;

        [MenuItem("Alhaq/Level Editor", priority = 10)]
        public static void Open() => GetWindow<LevelEditor>("Level Editor");

        void OnEnable()
        {
            if (_level == null) Load(_id);
            EditorApplication.update += Poll;
        }

        void OnDisable() => EditorApplication.update -= Poll;

        string PathFor(int id) => $"{LevelsDir}/level_{id:000}.json";

        void Load(int id)
        {
            _id = Mathf.Clamp(id, 1, Profile.MaxLevel);
            string path = PathFor(_id);
            _level = File.Exists(path) ? LevelFile.FromJson(File.ReadAllText(path)) : Generator.Make(Generator.FromId(_id).world, Generator.FromId(_id).index);
            _report = "";
            _dirty = false;
        }

        void Save()
        {
            Directory.CreateDirectory(LevelsDir);
            _level.id = _id;
            _level.boss = Progress.IsBoss(_id);
            File.WriteAllText(PathFor(_id), LevelFile.ToJson(_level) + "\n");
            AssetDatabase.ImportAsset(PathFor(_id));
            _dirty = false;
            ShowNotification(new GUIContent("Saved level " + _id));
        }

        void Poll()
        {
            if (_test == null || !_test.IsCompleted) return;
            var rep = _test.Result;
            _test = null;
            var (lo, hi) = Generator.TargetBand(_id, Progress.IsBoss(_id));
            string verdict = rep.WinRate < lo ? "too hard" : rep.WinRate > hi ? "too easy" : "inside the band";
            _report = $"{rep}\nTarget {lo:P0}–{hi:P0}: {verdict}.\nStars for players: two at {_playerStars.two}, three at {_playerStars.three} " +
                      $"(a casual bot's 25th and 60th percentile wins; the sharp bot's median and top quarter were {rep.TwoStars} and {rep.ThreeStars}).";
            _lastRep = rep;
            Repaint();
        }

        TestReport _lastRep;
        (int two, int three) _playerStars;

        void OnGUI()
        {
            if (_level == null) Load(_id);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Level", GUILayout.Width(40));
                int id = EditorGUILayout.IntField(_id, GUILayout.Width(50));
                if (id != _id && (!_dirty || EditorUtility.DisplayDialog("Unsaved changes", "Discard changes to level " + _id + "?", "Discard", "Keep"))) Load(id);
                if (GUILayout.Button("◀", GUILayout.Width(28))) Load(_id - 1);
                if (GUILayout.Button("▶", GUILayout.Width(28))) Load(_id + 1);
                if (GUILayout.Button("Reload")) Load(_id);
                if (GUILayout.Button(_dirty ? "Save *" : "Save")) Save();
                if (GUILayout.Button("Play")) PlayNow();
            }
            EditorGUILayout.LabelField($"World {_level.world}: {Generator.WorldNames[Mathf.Clamp(_level.world, 1, 5) - 1]}" + (Progress.IsBoss(_id) ? "  (boss: harvest day)" : ""), EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            _level.balls = EditorGUILayout.IntSlider("Balls", _level.balls, 1, 30);
            _level.launchX = EditorGUILayout.Slider("Launch x", (float)_level.launchX, 21, 369);
            _level.seed = EditorGUILayout.IntField("Seed", _level.seed);
            _level.goal = (GoalType)EditorGUILayout.EnumPopup("Goal", _level.goal);
            if (_level.goal != GoalType.ClearBoard) _level.goalCount = EditorGUILayout.IntField("Goal count", _level.goalCount);
            using (new EditorGUILayout.HorizontalScope())
            {
                _level.harvestTurn = EditorGUILayout.IntField("Harvest turn", _level.harvestTurn);
                _level.harvestCount = EditorGUILayout.IntField("Nets", _level.harvestCount);
                _level.netHp = EditorGUILayout.IntField("Net strength", _level.netHp);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _level.twoStars = EditorGUILayout.IntField("Two stars", _level.twoStars);
                _level.threeStars = EditorGUILayout.IntField("Three stars", _level.threeStars);
            }
            if (EditorGUI.EndChangeCheck()) _dirty = true;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Brush (left click paints, right click erases)", EditorStyles.boldLabel);
            _kind = (PieceKind)EditorGUILayout.EnumPopup("Piece", _kind);
            bool solid = _kind < PieceKind.Football;
            if (solid)
            {
                _shape = (BlockShape)EditorGUILayout.EnumPopup("Shape", _shape);
                _hp = EditorGUILayout.IntSlider("Strength", _hp, 1, 99);
                if (_kind == PieceKind.Date) _gold = EditorGUILayout.Toggle("Golden date", _gold);
                if (_kind == PieceKind.Basket) _dir = EditorGUILayout.IntSlider("Swing (-1 left, 1 right)", _dir, -1, 1);
            }
            if (_kind == PieceKind.Door) _pair = EditorGUILayout.IntSlider("Door pair", _pair, 1, 4);

            EditorGUILayout.Space();
            DrawGrid();
            EditorGUILayout.Space();
            DrawChecks();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Automatic tester", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _plays = EditorGUILayout.IntSlider("Plays", _plays, 20, 500);
                GUI.enabled = _test == null;
                if (GUILayout.Button(_test == null ? "Test" : "Testing…", GUILayout.Width(90)))
                {
                    var copy = LevelFile.FromJson(LevelFile.ToJson(_level));
                    int plays = _plays;
                    _report = "The bot is playing " + plays + " times…";
                    _test = Task.Run(() =>
                    {
                        var r = Tester.Run(copy, plays, 1234, BotProfile.Player, null, 45, true);
                        _playerStars = Tester.PlayerStars(copy, r.TwoStars, r.ThreeStars);
                        return r;
                    });
                }
                GUI.enabled = _lastRep != null;
                if (GUILayout.Button("Use these stars", GUILayout.Width(120)))
                {
                    (_level.twoStars, _level.threeStars) = _playerStars;
                    _dirty = true;
                }
                GUI.enabled = true;
            }
            if (!string.IsNullOrEmpty(_report)) EditorGUILayout.HelpBox(_report, MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        void DrawGrid()
        {
            var r = new GameRules();
            float cell = 46f;
            var area = GUILayoutUtility.GetRect(cell * r.Columns + 40, cell * (LastRow - FirstRow + 1) + 4);
            for (int row = FirstRow; row <= LastRow; row++)
            {
                var label = new Rect(area.x, area.y + (row - FirstRow) * cell, 36, cell);
                GUI.Label(label, row < 0 ? "wait " + row : row == r.GoatRow - 1 ? "goat" : row.ToString(), EditorStyles.miniLabel);
                for (int col = 0; col < r.Columns; col++)
                {
                    var rect = new Rect(area.x + 40 + col * cell, area.y + (row - FirstRow) * cell, cell - 2, cell - 2);
                    int idx = _level.cells.FindIndex(c => c.row == row && c.col == col);
                    Color bg = row >= r.GoatRow - 1 ? new Color(1f, 0.85f, 0.85f) : row < 0 ? new Color(0.9f, 0.93f, 1f) : new Color(1f, 0.97f, 0.9f);
                    EditorGUI.DrawRect(rect, bg);
                    if (idx >= 0)
                    {
                        var c = _level.cells[idx];
                        EditorGUI.DrawRect(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), CellColour(c));
                        string text = c.kind < PieceKind.Football ? ShapeGlyph(c.shape) + "\n" + c.hp : c.kind.ToString();
                        if (c.kind == PieceKind.Door) text = "Door " + c.pair;
                        if (c.kind != PieceKind.Date && c.kind < PieceKind.Football) text = c.kind.ToString().Substring(0, 4) + "\n" + c.hp;
                        var style = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                        style.normal.textColor = c.gold ? Color.black : Color.white;
                        GUI.Label(rect, text, style);
                    }
                    var e = Event.current;
                    if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && rect.Contains(e.mousePosition))
                    {
                        if (idx >= 0) _level.cells.RemoveAt(idx);
                        if (e.button == 0)
                        {
                            var data = _kind < PieceKind.Football
                                ? CellData.Piece(row, col, _kind, _hp, _shape, 0, _kind == PieceKind.Basket ? _dir : 0)
                                : CellData.Piece(row, col, _kind, 0, BlockShape.Square, _kind == PieceKind.Door ? _pair : 0);
                            data.gold = _kind == PieceKind.Date && _gold;
                            _level.cells.Add(data);
                        }
                        _dirty = true;
                        e.Use();
                        Repaint();
                    }
                }
            }
        }

        static Color CellColour(CellData c)
        {
            if (c.gold) return new Color(1f, 0.85f, 0.25f);
            switch (c.kind)
            {
                case PieceKind.Date:
                    float k = Mathf.Clamp01(c.hp / 50f);
                    return Color.Lerp(new Color(0.95f, 0.65f, 0.15f), new Color(0.3f, 0.15f, 0.28f), k);
                case PieceKind.Firecracker: return new Color(0.9f, 0.25f, 0.25f);
                case PieceKind.Basket: return new Color(0.7f, 0.5f, 0.25f);
                case PieceKind.Offshoot: return new Color(0.4f, 0.7f, 0.35f);
                case PieceKind.Rock: return new Color(0.5f, 0.52f, 0.55f);
                case PieceKind.Lizard: return new Color(0.65f, 0.6f, 0.25f);
                case PieceKind.Honeycomb: return new Color(0.95f, 0.7f, 0.1f);
                case PieceKind.Door: return new Color(0.2f, 0.55f, 0.5f);
                case PieceKind.Coffee: return new Color(0.45f, 0.3f, 0.2f);
                case PieceKind.Pinwheel: return new Color(0.3f, 0.5f, 0.9f);
                default: return new Color(0.25f, 0.25f, 0.33f);
            }
        }

        static string ShapeGlyph(BlockShape s)
        {
            switch (s)
            {
                case BlockShape.Circle: return "●";
                case BlockShape.Hex: return "⬢";
                case BlockShape.TriTL: return "◤";
                case BlockShape.TriTR: return "◥";
                case BlockShape.TriBL: return "◣";
                case BlockShape.TriBR: return "◢";
                default: return "■";
            }
        }

        /// <summary>The level rules from the Port Plan, checked live.</summary>
        void DrawChecks()
        {
            var r = new GameRules();
            var problems = new List<string>();
            int solids = 0, gold = 0, honey = 0;
            var doors = new Dictionary<int, int>();
            foreach (var c in _level.cells)
            {
                if (c.kind < PieceKind.Football)
                {
                    solids++;
                    if (c.row >= r.GoatRow - 1) problems.Add($"Block at row {c.row}, column {c.col} can lose the level on turn 1.");
                }
                if (c.gold) gold++;
                if (c.kind == PieceKind.Honeycomb) honey++;
                if (c.kind == PieceKind.Door) doors[c.pair] = doors.TryGetValue(c.pair, out int n) ? n + 1 : 1;
            }
            if (honey > 2) problems.Add("At most 2 honeycombs per level.");
            foreach (var kv in doors) if (kv.Value != 2) problems.Add($"Door pair {kv.Key} has {kv.Value} door(s); it needs exactly 2.");
            if (_level.goal == GoalType.BreakCount && _level.goalCount > solids) problems.Add($"The goal asks for {_level.goalCount} dates but the level has {solids}.");
            if (_level.goal == GoalType.CollectGold && _level.goalCount > gold) problems.Add($"The goal asks for {_level.goalCount} golden dates but the level has {gold}.");
            if (_level.twoStars <= 0 || _level.threeStars < _level.twoStars) problems.Add("Star scores are missing: run the tester and press \"Use these stars\".");
            if (problems.Count == 0) EditorGUILayout.HelpBox($"{solids} blocks, {gold} golden. Follows every level rule.", MessageType.None);
            else EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Warning);
        }

        void PlayNow()
        {
            if (_dirty) Save();
            EditorPrefs.SetInt("Alhaq.PlayLevel", _id);
            if (!EditorApplication.isPlaying)
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(PrototypeSetup.ScenePath);
                EditorApplication.isPlaying = true;
            }
        }
    }
}
