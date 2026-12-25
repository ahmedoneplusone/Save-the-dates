namespace Alhaq.Core
{
    /// <summary>What a region's boss does between turns (update 1.7, "a signature move per region's boss").</summary>
    public enum BossMove
    {
        None,
        Harvest,    // الأحساء: the farmers net the strongest bunches (the old harvest day, from the level file)
        Cart,       // القصيم: the market cart shoves the lowest row one column sideways every turn
        Rocks,      // العلا: a rock tumbles onto the top row every other turn (rocks fall faster than dates)
        Towers,     // نجد: the mud towers guard one column each turn; its dates ignore their first hit, like a ضب
        Spring,     // واحة الأحساء: the spring waters the palms; every third turn small dates sprout beside the others
    }

    public static class Bosses
    {
        /// <summary>Off only for the balance comparison (with and without the moves); always on in the game.</summary>
        public static bool MovesOn = true;

        public static BossMove MoveFor(int levelId)
        {
            if (!MovesOn || !Chapters.IsBoss(levelId)) return BossMove.None;
            switch (Chapters.Of(levelId))
            {
                case 1: return BossMove.Harvest;
                case 2: return BossMove.Cart;
                case 3: return BossMove.Rocks;
                case 4: return BossMove.Towers;
                default: return BossMove.Spring;
            }
        }

        /// <summary>The harvest nets only belong to the first region's boss now; the others have their own move.</summary>
        public static bool UsesNets(int levelId) => !Chapters.IsBoss(levelId) || !MovesOn || MoveFor(levelId) == BossMove.Harvest;

        /// <summary>The column the towers guard on a turn: it walks across the board, three columns a turn.</summary>
        public static int TowerColumn(int turn, int columns) => (turn * 3 + 1) % columns;

        /// <summary>The boss's name for the move, for its tip and the level card (Arabic; Loc gives the English).</summary>
        public static string Name(BossMove m)
        {
            switch (m)
            {
                case BossMove.Harvest: return "يوم الصرام";
                case BossMove.Cart: return "عربية السوق";
                case BossMove.Rocks: return "صخور العلا";
                case BossMove.Towers: return "أبراج الطين";
                case BossMove.Spring: return "عين الماء";
                default: return "";
            }
        }

        public static string Help(BossMove m)
        {
            switch (m)
            {
                case BossMove.Harvest: return "الفلاحين يحطون شبك على أقوى العذوق";
                case BossMove.Cart: return "العربية تزحزح الصف الأخير كل دور";
                case BossMove.Rocks: return "صخرة تطيح من فوق كل دورين";
                case BossMove.Towers: return "البرج يحمي عمود: أول ضربة فيه ما تحسب";
                case BossMove.Spring: return "العين تسقي النخل: تمرات صغيرة تطلع كل ٣ أدوار";
                default: return "";
            }
        }
    }
}
