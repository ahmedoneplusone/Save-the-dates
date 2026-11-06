using System.Collections.Generic;

namespace Alhaq.Core
{
    /// <summary>The 7-column date board. Rows above 0 are waiting off the top and come in one row per turn.</summary>
    public sealed class Board
    {
        public readonly GameRules Rules;
        public readonly List<Block> Blocks = new List<Block>();
        int _nextId;

        public Board(GameRules rules) { Rules = rules; }

        public Block Add(int row, int col, BlockShape shape, int hp, bool gold = false)
        {
            var b = new Block { Id = _nextId++, Row = row, Col = col, Shape = shape, Hp = hp, StartHp = hp, Gold = gold };
            b.Rebuild(Rules);
            Blocks.Add(b);
            return b;
        }

        /// <summary>Blocks the balls can hit: alive and already on the board (row 0 or lower).</summary>
        public bool IsActive(Block b) => b.Alive && b.Row >= 0;

        public void ShiftDown()
        {
            foreach (var b in Blocks)
            {
                if (!b.Alive) continue;
                b.Row++;
                b.Rebuild(Rules);
            }
        }

        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (var b in Blocks) if (b.Alive) n++;
                return n;
            }
        }

        /// <summary>True when a block has reached the goat's row: the goat eats the dates and the level is lost.</summary>
        public bool GoatEats
        {
            get
            {
                foreach (var b in Blocks) if (b.Alive && b.Row >= Rules.GoatRow) return true;
                return false;
            }
        }

        /// <summary>Lowest occupied row (for the goat's excitement); -1 when nothing is on the board.</summary>
        public int LowestRow
        {
            get
            {
                int lo = -1;
                foreach (var b in Blocks) if (b.Alive && b.Row > lo) lo = b.Row;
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
