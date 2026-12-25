namespace Alhaq.Core
{
    /// <summary>
    /// The 14 November 2026 change from 2 off per hit to 1 (GearRules.Damage), for the developer: "10 stones knock down
    /// a 20" read wrong. A level made for 2 per hit gets every number halved, rounded up, so each piece still takes
    /// exactly the hits it took before: a 20 becomes a 10, and a 7 (4 hits at 2 each) becomes a 4. Nets too. Levels 1–3
    /// were always 1 per hit and keep their numbers. The level files were converted once with this; nothing in the game
    /// calls it.
    /// </summary>
    public static class LevelScale
    {
        /// <summary>Half, rounded up: the hits a number needed at 2 per hit.</summary>
        public static int Half(int n) => n <= 0 ? n : (n + 1) / 2;

        /// <summary>Halves every number in a level made for 2 per hit; returns how many values changed.</summary>
        public static int Halve(LevelData L)
        {
            int changed = 0;
            for (int i = 0; i < L.cells.Count; i++)
            {
                var c = L.cells[i];
                if (c.hp <= 0) continue;
                int h = Half(c.hp);
                if (h != c.hp) changed++;
                c.hp = h;
                L.cells[i] = c;
            }
            if (L.harvestTurn > 0 && L.netHp > 0)
            {
                int h = Half(L.netHp);
                if (h != L.netHp) changed++;
                L.netHp = h;
            }
            return changed;
        }
    }
}
