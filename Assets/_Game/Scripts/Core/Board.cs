using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>
    /// The 7-column date board. Rows above 0 are waiting off the top and come in one row per turn.
    /// Also runs the between-turn moves of the special pieces, in a fixed order so replays match.
    /// </summary>
    public sealed partial class Board
    {
        public readonly GameRules Rules;
        public readonly List<Block> Blocks = new List<Block>();
        /// <summary>2 from level 4, where the numbers were halved when every hit became 1 (GearRules.Damage); 1 in levels 1–3.</summary>
        public int HpScale = 1;
        public SeededRandom Rng;
        int _nextId;

        public Board(GameRules rules, int seed = 1)
        {
            Rules = rules;
            Rng = new SeededRandom(seed);
        }

        public Block Add(int row, int col, BlockShape shape, int hp, bool gold = false) => Add(row, col, PieceKind.Date, shape, hp, gold);

        public Block Add(int row, int col, PieceKind kind, BlockShape shape, int hp, bool gold = false)
        {
            var b = new Block { Id = _nextId++, Row = row, Col = col, Kind = kind, Shape = shape, Hp = hp, StartHp = hp, Scale = HpScale, Gold = gold };
            if (b.PassThrough) { b.Hp = b.StartHp = 0; b.Gold = false; }
            if (kind == PieceKind.Lizard) b.ShieldUp = true;
            b.Rebuild(Rules);
            Blocks.Add(b);
            return b;
        }

        /// <summary>A deep copy, including the random sequence, for planning shots without touching the real board.</summary>
        public Board Clone()
        {
            var b = new Board(Rules) { Rng = Rng.Clone(), _nextId = _nextId, HpScale = HpScale };
            foreach (var blk in Blocks) b.Blocks.Add(blk.Clone(Rules));
            return b;
        }

        /// <summary>
        /// هزّ النخلة: the dates on the board fall into a kinder order. Every number stays, but the smallest go to the
        /// rows nearest the kid and the biggest to the top (each row's columns mixed, seeded); the other pieces keep their
        /// cells. Then everything goes up a row. Returns every piece, since all of them moved.
        /// </summary>
        public List<Block> Shuffle()
        {
            var dates = Blocks.FindAll(b => b.Alive && b.Solid && b.Row >= 0 && b.Kind == PieceKind.Date);
            var cells = new List<(int r, int c, int key)>(dates.Count);
            foreach (var b in dates) cells.Add((b.Row, b.Col, Rng.Next(1 << 20)));
            cells.Sort((a, b) => a.r != b.r ? b.r.CompareTo(a.r) : a.key.CompareTo(b.key));      // nearest the kid first
            var order = new List<(Block b, int key)>(dates.Count);
            foreach (var b in dates) order.Add((b, Rng.Next(1 << 20)));
            order.Sort((a, b) => a.b.Hp != b.b.Hp ? a.b.Hp.CompareTo(b.b.Hp) : a.key.CompareTo(b.key));   // smallest first
            for (int i = 0; i < order.Count; i++)
            {
                var b = order[i].b;
                if (b.Row == cells[i].r && b.Col == cells[i].c) continue;
                b.Row = cells[i].r;
                b.Col = cells[i].c;
                b.Rebuild(Rules);
            }
            PushUp(1);
            return Blocks.FindAll(b => b.Alive);
        }

        /// <summary>The one save per level: every piece goes back up a number of rows.</summary>
        public void PushUp(int rows)
        {
            foreach (var b in Blocks)
            {
                if (!b.Alive) continue;
                b.Row -= rows;
                b.Rebuild(Rules);
            }
        }

        /// <summary>Solid pieces in a square of cells around (row, col), already on the board.</summary>
        public List<Block> SolidAround(int row, int col, int radius)
        {
            var list = new List<Block>();
            foreach (var b in Blocks)
                if (b.Alive && b.Solid && b.Row >= 0 && System.Math.Abs(b.Row - row) <= radius && System.Math.Abs(b.Col - col) <= radius) list.Add(b);
            return list;
        }

        /// <summary>Turns left until the dates reach the goat if nothing more breaks (a rock comes down twice as fast); 0 with nothing to come.</summary>
        public int TurnsToGoat()
        {
            int best = int.MaxValue;
            foreach (var b in Blocks)
            {
                if (!b.Alive || !b.Solid) continue;
                int left = Rules.GoatRow - b.Row;
                if (b.Kind == PieceKind.Rock && b.Row >= 0) left = (left + 1) / 2;
                if (left < best) best = left;
            }
            return best == int.MaxValue ? 0 : System.Math.Max(1, best);
        }

        /// <summary>Link two doors into a pair.</summary>
        public void LinkDoors(Block a, Block b)
        {
            a.Link = b.Id;
            b.Link = a.Id;
        }

        /// <summary>Pieces the balls can meet: alive and already on the board (row 0 or lower).</summary>
        public bool IsActive(Block b) => b.Alive && b.Row >= 0;

        /// <summary>The alive piece in a cell, or null.</summary>
        public Block At(int row, int col)
        {
            foreach (var b in Blocks) if (b.Alive && b.Row == row && b.Col == col) return b;
            return null;
        }

        public bool InColumns(int col) => col >= 0 && col < Rules.Columns;

        public void ShiftDown()
        {
            foreach (var b in Blocks)
            {
                if (!b.Alive) continue;
                b.Row++;
                b.Rebuild(Rules);
            }
        }

        /// <summary>صخرة: after the rows come down, each rock falls one more row when the cell below it is free. Lowest rocks first.</summary>
        public void DropRocks()
        {
            var rocks = Blocks.FindAll(b => b.Alive && b.Kind == PieceKind.Rock);
            rocks.Sort((a, b) => b.Row != a.Row ? b.Row.CompareTo(a.Row) : a.Id.CompareTo(b.Id));
            foreach (var r in rocks)
            {
                // rocks still waiting above the board keep pace with their row
                if (r.Row < 0 || At(r.Row + 1, r.Col) != null) continue;
                r.Row++;
                r.Rebuild(Rules);
            }
        }

        /// <summary>زنبيل معلّق: each basket on the board swings one column (two from BasketFastRow down), turning back at an edge or a filled cell.</summary>
        public void SwingBaskets()
        {
            var baskets = Blocks.FindAll(b => b.Alive && b.Kind == PieceKind.Basket && b.Row >= 0);
            baskets.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var k in baskets)
            {
                int steps = k.Row >= Rules.BasketFastRow ? 2 : 1;
                for (int s = 0; s < steps; s++)
                {
                    if (!TrySwing(k, k.SwingDir))
                    {
                        k.SwingDir = -k.SwingDir;
                        if (!TrySwing(k, k.SwingDir)) break;
                    }
                }
                k.Rebuild(Rules);
            }
        }

        bool TrySwing(Block k, int dir)
        {
            int c = k.Col + dir;
            if (!InColumns(c) || At(k.Row, c) != null) return false;
            k.Col = c;
            return true;
        }

        /// <summary>فسيلة: each offshoot on the board grows a small date block in a free cell beside it (seeded choice). Returns the new blocks.</summary>
        public List<Block> GrowOffshoots()
        {
            var grown = new List<Block>();
            var shoots = Blocks.FindAll(b => b.Alive && b.Kind == PieceKind.Offshoot && b.Row >= 0);
            shoots.Sort((a, b) => a.Id.CompareTo(b.Id));
            var free = new List<(int r, int c)>(4);
            foreach (var o in shoots)
            {
                free.Clear();
                Consider(free, o.Row, o.Col - 1);
                Consider(free, o.Row, o.Col + 1);
                Consider(free, o.Row - 1, o.Col);
                Consider(free, o.Row + 1, o.Col);
                if (free.Count == 0) continue;
                var (r, c) = free[Rng.Next(free.Count)];
                grown.Add(Add(r, c, PieceKind.Date, BlockShape.Circle, Rules.SproutHp));
            }
            return grown;
        }

        void Consider(List<(int r, int c)> free, int row, int col)
        {
            // never into the goat's row: a sprout must not lose the level by itself
            if (row < 0 || row >= Rules.GoatRow - 1 || !InColumns(col) || At(row, col) != null) return;
            free.Add((row, col));
        }

        /// <summary>Pass-through pieces that reach the goat's row are simply eaten; only date blocks lose the level.</summary>
        public List<Block> RemovePickupsAtGoat()
        {
            var eaten = new List<Block>();
            foreach (var b in Blocks)
            {
                if (b.Alive && b.PassThrough && b.Row >= Rules.GoatRow)
                {
                    b.Alive = false;
                    eaten.Add(b);
                }
            }
            return eaten;
        }

        /// <summary>The golden goat: every date block that reached her row is eaten (gone, not broken). Returns them.</summary>
        public List<Block> EatAtGoat()
        {
            var eaten = new List<Block>();
            foreach (var b in Blocks)
            {
                if (b.Alive && b.Solid && b.Row >= Rules.GoatRow)
                {
                    b.Alive = false;
                    eaten.Add(b);
                }
            }
            return eaten;
        }

        /// <summary>The coffee cups and pinwheels touched this turn go; the rest stay.</summary>
        public List<Block> RemoveUsedPickups()
        {
            var gone = new List<Block>();
            foreach (var b in Blocks)
            {
                if (b.Alive && b.Used && (b.Kind == PieceKind.Coffee || b.Kind == PieceKind.Pinwheel))
                {
                    b.Alive = false;
                    gone.Add(b);
                }
                b.Used = false;
            }
            return gone;
        }

        /// <summary>ضب: every lizard raises its guard again for the next turn.</summary>
        public void RaiseShields()
        {
            foreach (var b in Blocks) if (b.Alive && b.Kind == PieceKind.Lizard) b.ShieldUp = true;
        }

        // ------------------------------------------------------------------ the region bosses' moves (Bosses)

        /// <summary>القصيم: every piece in the lowest row holding dates slides one column (dir); off one edge, on at the other.</summary>
        public List<Block> SlideLowestRow(int dir)
        {
            int row = -1;
            foreach (var b in Blocks) if (b.Alive && b.Solid && b.Row >= 0 && b.Row < Rules.GoatRow && b.Row > row) row = b.Row;
            var moved = new List<Block>();
            if (row < 0) return moved;
            int n = Rules.Columns;
            foreach (var b in Blocks)
            {
                if (!b.Alive || b.Row != row) continue;
                b.Col = ((b.Col + dir) % n + n) % n;
                b.Rebuild(Rules);
                moved.Add(b);
            }
            return moved;
        }

        /// <summary>العلا: a rock lands in a free cell of the top row (seeded). Its number is half the average date's.</summary>
        public Block DropBossRock()
        {
            var free = new List<int>();
            for (int c = 0; c < Rules.Columns; c++) if (At(0, c) == null) free.Add(c);
            if (free.Count == 0) return null;
            int sum = 0, count = 0;
            foreach (var b in Blocks) if (b.Alive && b.Solid && b.Kind == PieceKind.Date && b.Row >= 0) { sum += b.Hp; count++; }
            int hp = System.Math.Max(2, count > 0 ? sum / count / 2 : 2);
            return Add(0, free[Rng.Next(free.Count)], PieceKind.Rock, BlockShape.Square, hp);
        }

        /// <summary>نجد: the date blocks in one column are guarded this turn (their first hit is ignored); the rest are not.</summary>
        public void GuardColumn(int col)
        {
            foreach (var b in Blocks)
            {
                if (!b.Alive || b.Kind != PieceKind.Date) continue;
                bool on = b.Col == col && b.Row >= 0;
                if (on) { b.Guarded = true; b.ShieldUp = true; }
                else if (b.Guarded) { b.Guarded = false; b.ShieldUp = false; }
            }
        }

        /// <summary>واحة الأحساء: up to count small dates sprout in free cells beside dates already on the board (seeded).</summary>
        public List<Block> SpringSprouts(int count, int hp)
        {
            var grown = new List<Block>();
            var free = new List<(int r, int c)>();
            var dates = Blocks.FindAll(b => b.Alive && b.Solid && b.Kind == PieceKind.Date && b.Row >= 0);
            dates.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var d in dates)
            {
                // never in the two rows nearest the goat: the spring must not lose the level by itself
                foreach (var (r, c) in new[] { (d.Row, d.Col - 1), (d.Row, d.Col + 1), (d.Row - 1, d.Col) })
                    if (r >= 0 && r < Rules.GoatRow - 2 && InColumns(c) && At(r, c) == null && !free.Contains((r, c))) free.Add((r, c));
            }
            for (int i = 0; i < count && free.Count > 0; i++)
            {
                int k = Rng.Next(free.Count);
                var (r, c) = free[k];
                free.RemoveAt(k);
                grown.Add(Add(r, c, PieceKind.Date, BlockShape.Circle, hp));
            }
            return grown;
        }

        /// <summary>شبكة: net the strongest date blocks on the board (harvest day on boss levels). Returns the netted blocks.</summary>
        public List<Block> NetStrongest(int count, int netHp)
        {
            var pool = Blocks.FindAll(b => b.Alive && b.Solid && b.Row >= 0 && !b.Netted);
            pool.Sort((a, b) => b.Hp != a.Hp ? b.Hp.CompareTo(a.Hp) : a.Id.CompareTo(b.Id));
            var netted = new List<Block>();
            for (int i = 0; i < pool.Count && i < count; i++)
            {
                pool[i].NetHp = pool[i].NetStartHp = netHp;
                pool[i].Rebuild(Rules);
                netted.Add(pool[i]);
            }
            return netted;
        }

        /// <summary>Date blocks still standing (every solid piece counts; pass-through pieces don't).</summary>
        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (var b in Blocks) if (b.Alive && b.Solid) n++;
                return n;
            }
        }

        public int GoldLeft
        {
            get
            {
                int n = 0;
                foreach (var b in Blocks) if (b.Alive && b.Solid && b.Gold) n++;
                return n;
            }
        }

        /// <summary>True when a date block has reached the goat's row: the goat eats the dates and the level is lost.</summary>
        public bool GoatEats
        {
            get
            {
                foreach (var b in Blocks) if (b.Alive && b.Solid && b.Row >= Rules.GoatRow) return true;
                return false;
            }
        }

        /// <summary>Lowest row holding a date block (for the goat's excitement); -1 when none is on the board.</summary>
        public int LowestRow
        {
            get
            {
                int lo = -1;
                foreach (var b in Blocks) if (b.Alive && b.Solid && b.Row > lo) lo = b.Row;
                return lo;
            }
        }

        public Block Find(int id)
        {
            foreach (var b in Blocks) if (b.Id == id) return b;
            return null;
        }
    }
}
