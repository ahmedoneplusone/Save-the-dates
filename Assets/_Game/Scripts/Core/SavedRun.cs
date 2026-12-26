using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// A level in progress, kept after every turn so it can go on when the phone closes the game in the middle
    /// (December 2026): the level itself, every piece on the board, the balls, the counts and what the level was started with
    /// (a boost or a special shot is paid for once). Only between shots: a kick in the air is played again.
    /// </summary>
    public sealed class SavedRun
    {
        public TurnLoop Loop;
        public int ItemsUsed;
        /// <summary>Dates, broken, gold and +1s already paid (a level that went on after the paid save).</summary>
        public int[] Counted = new int[4];

        const int Version = 1;

        public static string Write(TurnLoop loop, int itemsUsed, int[] counted = null)
        {
            if (loop == null || loop.Phase != Phase.Aim) return null;
            var o = loop.Options;
            return Json.Write(new Dictionary<string, object>
            {
                ["v"] = Version,
                ["level"] = Json.Parse(LevelFile.ToJson(loop.Level, false)),
                ["endless"] = loop.Level.endless,
                ["gear"] = o.gear.ToString(), ["practice"] = o.practice, ["sky"] = o.sky, ["golden"] = o.goldenGoat,
                ["boots"] = o.boosts.boots, ["sunglasses"] = o.boosts.sunglasses, ["sack"] = o.boosts.sack,
                ["state"] = loop.WriteState(),
                ["items"] = itemsUsed,
                ["counted"] = Ints(counted ?? new int[4]),
            });
        }

        /// <summary>The level as it was, or null when the text is missing, broken or from another version.</summary>
        public static SavedRun Read(GameRules rules, string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var d = Json.Obj(Json.Parse(json));
                if (d == null || d.Int("v") != Version || !Enum.TryParse(d.Str("gear", ""), out Gear gear)) return null;
                var level = LevelFile.FromJson(Json.Write(d.Get("level")));
                level.endless = d.Bool("endless");
                var opts = new PlayOptions(gear, new BoostSet(d.Bool("boots"), d.Bool("sunglasses"), d.Bool("sack")))
                { practice = d.Bool("practice"), sky = d.Int("sky"), goldenGoat = d.Bool("golden") };
                var loop = new TurnLoop(rules, level, opts);
                if (!loop.ReadState(Json.Obj(d.Get("state")))) return null;
                var run = new SavedRun { Loop = loop, ItemsUsed = d.Int("items") };
                var c = Json.Arr(d.Get("counted"));
                for (int i = 0; c != null && i < c.Count && i < 4; i++) run.Counted[i] = (int)(double)c[i];
                return run;
            }
            catch (Exception) { return null; }                     // never let a broken file stop the game from opening
        }

        internal static List<object> Ints(params int[] a)
        {
            var l = new List<object>(a.Length);
            foreach (int x in a) l.Add(x);
            return l;
        }
    }

    public sealed partial class TurnLoop
    {
        internal Dictionary<string, object> WriteState() => new Dictionary<string, object>
        {
            ["turn"] = Turn, ["balls"] = Balls, ["x"] = LaunchX, ["revived"] = Revived, ["holding"] = HoldingRows, ["goat"] = GoldenGoat,
            ["broken"] = Broken, ["gold"] = GoldBroken, ["score"] = Score, ["dates"] = Dates, ["pickups"] = Pickups,
            ["board"] = Board.WriteState(),
        };

        internal bool ReadState(Dictionary<string, object> d)
        {
            if (d == null || !Board.ReadState(Json.Obj(d.Get("board")))) return false;
            Sim = new BallSim(R, Board, GearRules.ScoreWeight(Gear)) { Wind = Weather.Wind(Level.id) };
            Turn = d.Int("turn", 1);
            Balls = d.Int("balls", Balls);
            LaunchX = Math.Max(R.MinLaunchX, Math.Min(R.MaxLaunchX, d.Num("x", LaunchX)));
            Revived = d.Bool("revived");
            HoldingRows = d.Bool("holding");
            GoldenGoat = d.Bool("goat");
            _brokenBefore = d.Int("broken");
            _goldBefore = d.Int("gold");
            _scoreBefore = d.Int("score");
            _datesBefore = d.Int("dates");
            _pickupsBefore = d.Int("pickups");
            Netted.Clear();
            return Turn >= 1 && Balls >= 1 && !Board.GoatEats && (Level.endless || Board.AliveCount > 0);
        }
    }

    public sealed partial class Board
    {
        internal Dictionary<string, object> WriteState()
        {
            var list = new List<object>();
            foreach (var b in Blocks)
            {
                if (!b.Alive) continue;
                list.Add(SavedRun.Ints(b.Id, b.Row, b.Col, (int)b.Kind, (int)b.Shape, b.Hp, b.StartHp, b.Gold ? 1 : 0, b.Link,
                                       b.NetHp, b.NetStartHp, b.ShieldUp ? 1 : 0, b.Guarded ? 1 : 0, b.SwingDir, b.Used ? 1 : 0));
            }
            return new Dictionary<string, object> { ["next"] = _nextId, ["rng"] = Rng.State, ["scale"] = HpScale, ["blocks"] = list };
        }

        internal bool ReadState(Dictionary<string, object> d)
        {
            var list = Json.Arr(d.Get("blocks"));
            if (list == null) return false;
            Blocks.Clear();
            HpScale = d.Int("scale", 1);
            Rng = SeededRandom.FromState(d.Str("rng"));
            _nextId = d.Int("next");
            foreach (var o in list)
            {
                var a = Json.Arr(o);
                int N(int i) => (int)(double)a[i];
                var b = new Block
                {
                    Id = N(0), Row = N(1), Col = N(2), Kind = (PieceKind)N(3), Shape = (BlockShape)N(4), Hp = N(5), StartHp = N(6), Scale = HpScale,
                    Gold = N(7) != 0, Link = N(8), NetHp = N(9), NetStartHp = N(10), ShieldUp = N(11) != 0, Guarded = N(12) != 0, SwingDir = N(13), Used = N(14) != 0,
                };
                b.Rebuild(Rules);
                Blocks.Add(b);
            }
            return true;
        }
    }
}
