using System;

namespace Alhaq.Core
{
    /// <summary>What a tip points at on the play screen.</summary>
    public enum TipTarget { None, Block, Goat, LevelPill, StarBar, SpeedButton }

    /// <summary>One tip: a title and a line or two (Arabic; Loc gives the English), and when it shows.</summary>
    public sealed class Tip
    {
        public string id;                // kept in Profile.tips once it has been read
        public string title, text;
        public bool howTo;               // how to play: shown on the first levels only
        public int level;                // how-to tips: the level they start on; the rest: the level where the thing first
                                         // shows up (a save from before the tips counts it as read once that level is beaten)
        public int turn;                 // how-to tips: the earliest turn on their own level
        public GoalType? goal;           // the first level played with this goal
        public PieceKind? piece;         // the first time one of these is on the board
        public bool gold, net, anyDate;  // the first golden date; the first bunch in the farmers' net; a plain date (its number)
        public bool whileFlying;         // shown while a kick is in the air (تسريع works then), not while aiming
        public bool wind;                // the first windy level (Weather)
        public BossMove boss;            // the first time this region boss's move is met (Bosses)
        public TipTarget target;
    }

    /// <summary>
    /// The tips that teach the game as it is played (the developer's request, 15 November 2026). The very first aim keeps
    /// its own drag hint (Hud.ShowAimHint); from the next turn the first levels say how the game works, one tip a turn,
    /// and every new piece, the golden date, the farmers' nets and each new kind of goal gets a short tip the first time it
    /// is on the screen, pointing at it. A tip shows until it has been read once (Profile.tips).
    /// </summary>
    public static class Tips
    {
        /// <summary>How-to tips still unread by the end of this level are dropped: by then the player knows.</summary>
        public const int HowToLastLevel = 3;

        // In the order they are offered. The levels of the board tips are where each thing first shows up in the level
        // files (Chapters.Source); TipTests checks them against the files.
        public static readonly Tip[] All =
        {
            // ---- how to play: levels 1 and 2 (an unread one carries on to the next level, up to level 3)
            new Tip { id = "numbers", howTo = true, level = 1, turn = 2, anyDate = true, target = TipTarget.Block,
                title = "الأرقام", text = "الرقم على التمرة: كم ضربة تبي عشان تطيح" },
            new Tip { id = "goat", howTo = true, level = 1, turn = 3, target = TipTarget.Goat,
                title = "انتبه للعنز", text = "كل دور ينزل التمر صف. طيّحه كله قبل ما يوصل العنز!" },
            new Tip { id = "walls", howTo = true, level = 2, turn = 1, target = TipTarget.None,
                title = "الارتداد", text = "الحصى ترتد من الجدار والسقف: صوّب على جنب وتوصل للتمر اللي ورا" },
            new Tip { id = "stars", howTo = true, level = 2, turn = 2, target = TipTarget.StarBar,
                title = "النجوم", text = "كل ضربة تعطيك نقاط تعبّي النجوم فوق. جيب ٣ نجوم وتاخذ هدية!" },
            new Tip { id = "speed", howTo = true, level = 2, turn = 1, whileFlying = true, target = TipTarget.SpeedButton,
                title = "تسريع", text = "والحصى طايرة، اضغط تسريع وتمشي أسرع" },

            // ---- a new kind of goal: pointing at the level pill, where its count is
            new Tip { id = "goal_break", goal = GoalType.BreakCount, level = 4, target = TipTarget.LevelPill,
                title = "الهدف", text = "مو لازم تطيّح كل التمر: اكسر العدد اللي هنا وتفوز" },
            new Tip { id = "goal_gold", goal = GoalType.CollectGold, level = 50, target = TipTarget.LevelPill,
                title = "الهدف", text = "طيّح التمر الذهبي بالعدد اللي هنا وتفوز" },
            new Tip { id = "goal_survive", goal = GoalType.SurviveTurns, level = 69, target = TipTarget.LevelPill,
                title = "الهدف", text = "خلّ العنز جوعانة هالعدد من الأدوار وتفوز" },

            // ---- the region bosses' moves (update 1.7): on the boss level itself
            new Tip { id = "boss_cart", boss = BossMove.Cart, level = Chapters.Last(2), target = TipTarget.None,
                title = "عربية السوق", text = "العربية تزحزح الصف الأخير كل دور: مرة يمين ومرة يسار" },
            new Tip { id = "boss_rocks", boss = BossMove.Rocks, level = Chapters.Last(3), target = TipTarget.None,
                title = "صخور العلا", text = "كل دورين تطيح صخرة من فوق، والصخر ينزل أسرع من التمر" },
            new Tip { id = "boss_towers", boss = BossMove.Towers, level = Chapters.Last(4), target = TipTarget.None,
                title = "أبراج الطين", text = "البرج يحمي عمود كل دور: أول ضربة على تمراته ما تحسب" },
            new Tip { id = "boss_spring", boss = BossMove.Spring, level = Chapters.Last(5), target = TipTarget.None,
                title = "عين الماء", text = "العين تسقي النخل: كل ٣ أدوار تطلع تمرات صغيرة جنب التمر" },

            // ---- the sandy wind (update 1.7): the first windy level
            new Tip { id = "wind", wind = true, level = 22, target = TipTarget.None,
                title = "عجاج", text = "الهوا يميّل الحصى على جنب، والخط يوريك وين بتروح بالضبط" },

            // ---- the first time something new is on the board, pointing at it
            new Tip { id = "gold", gold = true, level = 3, target = TipTarget.Block,
                title = "التمرة الذهبية", text = "طيّحها وتاخذ نقاط كثيرة" },
            new Tip { id = "plus", piece = PieceKind.Football, level = 4, target = TipTarget.Block,
                title = "شوتة زيادة", text = "اضربها وتزيد عندك وحدة من الدور الجاي" },
            new Tip { id = "net", net = true, level = 16, target = TipTarget.Block,
                title = "شبك المزارعين", text = "الشبكة تحمي العذق: قطّعها بالضربات أول، وبعدين يطيح التمر" },
            new Tip { id = "coffee", piece = PieceKind.Coffee, level = 17, target = TipTarget.Block,
                title = "فنجال قهوة", text = "اللي يمر فيه يضرب ضربتين لين ينزل" },
            new Tip { id = "firecracker", piece = PieceKind.Firecracker, level = 17, target = TipTarget.Block,
                title = "علبة فرقيع", text = "إذا طاحت تنفجر وتضرب كل اللي حولها" },
            new Tip { id = "basket", piece = PieceKind.Basket, level = 42, target = TipTarget.Block,
                title = "زنبيل معلّق", text = "يتمرجح عمود كل دور، وكل ما نزل صار أسرع" },
            new Tip { id = "pinwheel", piece = PieceKind.Pinwheel, level = 42, target = TipTarget.Block,
                title = "فرّارة", text = "اللي يمر فيها تطيّره على أي جهة" },
            new Tip { id = "honeycomb", piece = PieceKind.Honeycomb, level = 67, target = TipTarget.Block,
                title = "شهد", text = "يمسك اللي يضربه شوي، وبعدين يطيّحه على طول تحت" },
            new Tip { id = "offshoot", piece = PieceKind.Offshoot, level = 67, target = TipTarget.Block,
                title = "فسيلة", text = "كل دور تطلّع تمرة جنبها. طيّحها بسرعة!" },
            new Tip { id = "lizard", piece = PieceKind.Lizard, level = 92, target = TipTarget.Block,
                title = "ضب", text = "أول ضربة كل دور ما تأثر فيه" },
            new Tip { id = "rock", piece = PieceKind.Rock, level = 92, target = TipTarget.Block,
                title = "صخرة", text = "تطيح صف زيادة كل دور إذا تحتها فاضي" },
            new Tip { id = "door", piece = PieceKind.Door, level = 92, target = TipTarget.Block,
                title = "باب نجدي", text = "اللي يدخل باب يطلع من الباب الثاني" },
        };

        public static Tip Find(string id) => Array.Find(All, t => t.id == id);

        public static bool IsRead(Profile p, Tip t) => p.tips.Contains(t.id);

        public static void MarkRead(Profile p, Tip t)
        {
            if (t != null && !p.tips.Contains(t.id)) p.tips.Add(t.id);
        }

        /// <summary>
        /// The tip for this turn of a level, or null: the first unread one whose moment it is, while aiming or (flying) while
        /// the kick is in the air. A board tip points at the lowest of its pieces on the screen (the nearest the middle on a
        /// tie), given back in block; the numbers tip at the lowest plain date.
        /// </summary>
        public static Tip Next(Profile p, LevelData level, Board board, int turn, bool flying, out Block block)
        {
            foreach (var t in All)
            {
                block = null;
                if (IsRead(p, t) || t.whileFlying != flying) continue;
                if (t.howTo)
                {
                    // only on the first levels (not the daily or weekly challenge), from its turn on its own level
                    if (level.id < t.level || level.id > HowToLastLevel || (level.id == t.level && turn < t.turn)) continue;
                    if (t.target == TipTarget.Block && (block = Lowest(board, t)) == null) continue;
                    return t;
                }
                if (t.boss != BossMove.None)
                {
                    if (Bosses.MoveFor(level.id) == t.boss) return t;
                    continue;
                }
                if (t.wind)
                {
                    if (Weather.For(level.id) != WeatherKind.Calm) return t;
                    continue;
                }
                if (t.goal != null)
                {
                    if (level.goal == t.goal.Value) return t;
                    continue;
                }
                if ((block = Lowest(board, t)) != null) return t;
            }
            block = null;
            return null;
        }

        /// <summary>Does a block on the board call for this tip?</summary>
        public static bool Matches(Block b, Tip t)
        {
            if (t.gold) return b.Gold && b.Solid;
            if (t.net) return b.Netted;
            if (t.anyDate) return b.Kind == PieceKind.Date && !b.Gold;
            return t.piece != null && b.Kind == t.piece.Value;
        }

        static Block Lowest(Board board, Tip t)
        {
            Block best = null;
            int mid = board.Rules.Columns / 2;
            foreach (var b in board.Blocks)
            {
                if (!b.Alive || b.Row < 0 || !Matches(b, t)) continue;
                if (best == null || b.Row > best.Row || (b.Row == best.Row && Math.Abs(b.Col - mid) < Math.Abs(best.Col - mid))) best = b;
            }
            return best;
        }

        /// <summary>
        /// A save from before the tips: what the player has already met counts as read, so they only see tips about what
        /// is new to them. Something is met once the level where it first shows up is beaten.
        /// </summary>
        public static void ReadUpTo(Profile p, int beaten)
        {
            foreach (var t in All) if (t.level <= beaten) MarkRead(p, t);
        }
    }
}
