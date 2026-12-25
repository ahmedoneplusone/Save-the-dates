using System;
using System.Collections.Generic;
using System.Linq;

namespace Alhaq.Core
{
    /// <summary>
    /// The level file format from the Port Plan ("Each level is one small file"):
    /// { "id", "world", "columns", "startBalls", "seed", "goal": {type, count}, "stars": {two, three},
    ///   "harvest": {turn, count, netHp}, "firstRow", "rows": [ { "cells": [null | cell, ...7] } ] }.
    /// rows[0] is board row firstRow (negative rows wait above the board); each next entry is one row lower.
    /// A cell is {shape, hp, gold?} for a date block, {special, hp, shape?} for a solid special piece,
    /// or {pickup, pair?} for a pass-through piece.
    /// </summary>
    public static class LevelFile
    {
        static readonly Dictionary<BlockShape, string> ShapeNames = new Dictionary<BlockShape, string>
        {
            { BlockShape.Square, "square" }, { BlockShape.Circle, "circle" }, { BlockShape.Hex, "hex" },
            { BlockShape.TriTL, "tri-tl" }, { BlockShape.TriTR, "tri-tr" }, { BlockShape.TriBL, "tri-bl" }, { BlockShape.TriBR, "tri-br" },
        };

        static readonly Dictionary<PieceKind, string> PieceNames = new Dictionary<PieceKind, string>
        {
            { PieceKind.Firecracker, "firecracker" }, { PieceKind.Basket, "basket" }, { PieceKind.Offshoot, "offshoot" },
            { PieceKind.Rock, "rock" }, { PieceKind.Lizard, "lizard" }, { PieceKind.Honeycomb, "honeycomb" },
            { PieceKind.Football, "ball" }, { PieceKind.Coffee, "coffee" }, { PieceKind.Door, "door" }, { PieceKind.Pinwheel, "pinwheel" },
        };

        static readonly Dictionary<GoalType, string> GoalNames = new Dictionary<GoalType, string>
        {
            { GoalType.ClearBoard, "clear" }, { GoalType.BreakCount, "break" }, { GoalType.CollectGold, "gold" }, { GoalType.SurviveTurns, "survive" },
        };

        static T Lookup<T>(Dictionary<T, string> map, string name, T fallback)
        {
            foreach (var kv in map) if (kv.Value == name) return kv.Key;
            return fallback;
        }

        public static string ToJson(LevelData L, bool pretty = true)
        {
            int first = L.cells.Count == 0 ? 0 : L.cells.Min(c => c.row);
            int last = L.cells.Count == 0 ? 0 : L.cells.Max(c => c.row);
            var rows = new List<object>();
            for (int r = first; r <= last; r++)
            {
                var cells = new List<object>();
                for (int c = 0; c < 7; c++)
                {
                    int idx = L.cells.FindIndex(x => x.row == r && x.col == c);
                    cells.Add(idx < 0 ? null : CellToJson(L.cells[idx]));
                }
                rows.Add(new Dictionary<string, object> { { "cells", cells } });
            }
            var d = new Dictionary<string, object>
            {
                { "id", L.id }, { "world", L.world }, { "columns", 7 }, { "startBalls", L.balls }, { "seed", L.seed },
                { "launchX", Math.Round(L.launchX, 1) },
                { "goal", new Dictionary<string, object> { { "type", GoalNames[L.goal] }, { "count", L.goalCount } } },
                { "stars", new Dictionary<string, object> { { "two", L.twoStars }, { "three", L.threeStars } } },
            };
            if (!string.IsNullOrEmpty(L.name)) d["name"] = L.name;
            if (L.boss) d["boss"] = true;
            if (L.harvestTurn > 0) d["harvest"] = new Dictionary<string, object> { { "turn", L.harvestTurn }, { "count", L.harvestCount }, { "netHp", L.netHp } };
            d["firstRow"] = first;
            d["rows"] = rows;
            return Json.Write(d, pretty);
        }

        static Dictionary<string, object> CellToJson(CellData c)
        {
            var d = new Dictionary<string, object>();
            if (c.kind >= PieceKind.Football)
            {
                d["pickup"] = PieceNames[c.kind];
                if (c.kind == PieceKind.Door) d["pair"] = c.pair;
                return d;
            }
            if (c.kind != PieceKind.Date) d["special"] = PieceNames[c.kind];
            d["shape"] = ShapeNames[c.shape];
            d["hp"] = c.hp;
            if (c.gold) d["gold"] = true;
            if (c.kind == PieceKind.Basket && c.dir < 0) d["dir"] = -1;
            return d;
        }

        public static LevelData FromJson(string text)
        {
            var d = Json.Obj(Json.Parse(text)) ?? throw new FormatException("Level file is not a JSON object");
            var L = new LevelData
            {
                id = d.Int("id", 1),
                world = d.Int("world", 1),
                name = d.Str("name", ""),
                balls = d.Int("startBalls", 9),
                seed = d.Int("seed", 1),
                launchX = d.Num("launchX", 195),
                boss = d.Bool("boss"),
            };
            var goal = Json.Obj(d.Get("goal"));
            if (goal != null)
            {
                L.goal = Lookup(GoalNames, goal.Str("type", "clear"), GoalType.ClearBoard);
                L.goalCount = goal.Int("count");
            }
            var stars = Json.Obj(d.Get("stars"));
            if (stars != null) { L.twoStars = stars.Int("two"); L.threeStars = stars.Int("three"); }
            var harvest = Json.Obj(d.Get("harvest"));
            if (harvest != null) { L.harvestTurn = harvest.Int("turn"); L.harvestCount = harvest.Int("count", 3); L.netHp = harvest.Int("netHp", 10); }
            int row = d.Int("firstRow", 0);
            foreach (var r in Json.Arr(d.Get("rows")) ?? new List<object>())
            {
                var cells = Json.Arr(Json.Obj(r).Get("cells")) ?? new List<object>();
                for (int col = 0; col < cells.Count && col < 7; col++)
                {
                    var c = Json.Obj(cells[col]);
                    if (c == null) continue;
                    L.cells.Add(CellFromJson(c, row, col));
                }
                row++;
            }
            return L;
        }

        static CellData CellFromJson(Dictionary<string, object> c, int row, int col)
        {
            string pickup = c.Str("pickup");
            if (pickup != null)
                return CellData.Piece(row, col, Lookup(PieceNames, pickup, PieceKind.Football), 0, BlockShape.Square, c.Int("pair"));
            var cell = new CellData(row, col, Lookup(ShapeNames, c.Str("shape", "square"), BlockShape.Square), c.Int("hp", 1), c.Bool("gold"));
            string special = c.Str("special");
            if (special != null) cell.kind = Lookup(PieceNames, special, PieceKind.Date);
            cell.dir = c.Int("dir", 1);
            return cell;
        }
    }
}
