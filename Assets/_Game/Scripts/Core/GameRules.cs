using System;

namespace Alhaq.Core
{
    /// <summary>
    /// Every tunable rule in one place. Values follow the Gameplay Port Plan
    /// ("Ball bounce physics", "Board pieces", "Power-ups" and "Gear" tables) and the concept board geometry.
    /// Units are board units: the playfield is 390 wide, y points down.
    /// </summary>
    [Serializable]
    public sealed class GameRules
    {
        // ---- clock
        public double StepHz = 240;              // fixed physics steps per second (divides 60 and 120 Hz screens)

        // ---- ball
        public double BallSpeed = 620;           // units per second, constant
        public double BallRadius = 9.45;         // 7 until update 1.2, when the balls were drawn 35% bigger (BallsView.Size)
        public double StreamGap = 0.08;          // seconds between balls in a stream
        public double MinLaunchAngleDeg = 8;     // no shot starts flatter than this
        public double AntiLoopDeg = 3;           // a path this close to horizontal after a bounce tilts down by this much
        public int MaxContactsPerStep = 4;
        public double RecallAfter = 8;           // the recall button appears after this many seconds in the air
        public double PullAfter = 15;            // after this, a gentle downward pull ends long turns
        public double PullDegPerSecond = 40;

        // ---- field
        public double WallLeft = 14;
        public double WallRight = 376;
        public double Ceiling = 112;
        public double Ground = 706;              // ball centre stops here
        public double LaunchY = 683.6;           // where the kid's foot meets the ball

        // ---- board
        public int Columns = 7;
        public double CellSize = 46;
        public double CellPitch = 52;
        public double BoardLeft = 16;
        public double BoardTop = 124;
        public int GoatRow = 10;                 // a block that reaches this row is eaten and the level is lost

        // ---- special pieces (Port Plan "Board pieces"; starting values to tune)
        public int FirecrackerBlast = 2;         // علبة فرقيع: taken off each of the 8 neighbours when it bursts (3 when hits took 2; halved, rounded up)
        public double HoneyHold = 0.3;           // شهد: seconds a ball is held before it drops straight down
        public int BasketFastRow = 5;            // زنبيل معلّق: from this row down it swings two columns a turn
        public int SproutHp = 1;                 // فسيلة: strength of the block it grows each turn
        public double NetPad = 4;                // شبكة: the bounce outline grows by this while the net is on
        public double PickupRadius = 14;         // فنجال, فرّارة: a ball centre this close takes the piece
        public double FootballRadius = 24;       // كورة (+1): a ball touching its gold ring takes it (the ring's 15.5 plus the ball's 9.45, less a hair). At 14, balls crossing the ring's edge went through without taking it (the developer's phone test of 1.6.1)
        public double DoorRadius = 16;           // باب نجدي: a ball centre this close goes through the door

        // ---- gear (Port Plan "Gear")
        public double TwinSplitDeg = 30;         // كورة التوأم: the twin leaves at this angle from the bounce
        public double CandySpreadDeg = 7;        // حفنة القرقيعان: the two outer sweets leave this far either side of the aim
        public int HennaRow = 1;                 // نقش الحناء: taken off every block in a marked row, at the end of the turn. It marked only
                                                 // the first block it hit until the developer asked for her shots to match his (bot: 54% -> 70%)
        public int IncenseSmoke = 1;             // المبخرة: taken off every block above the first one hit, in its column
        public int TopSpin = 1;                  // الدوّامة: taken off each of the 8 blocks round the first one hit
        public int EmberBurn = 1;                // كورة الجمر: taken off every block it touched, at the end of the turn (one more hit; it was half a hit when hits took 2)

        // ---- score (star lines come from a casual bot's winning scores: 2 at its 25th percentile, 3 at its 60th)
        public int ScorePerDamage = 10;          // per point of a number, times GearRules.ScoreWeight
        public int ScorePerBreak = 50;
        public int ScorePerGold = 200;
        public int WinBonus = 1000;
        public int TurnBonus = 100;              // per turn under ParTurns when the level is won
        public int ParTurns = 20;
        public int ClearBonus = 1500;            // clearing the whole board

        // ---- saves and items
        public int ReviveRows = 2;               // one save per level: every block goes back up this many rows

        public double Dt => 1.0 / StepHz;
        public double ColX(int col) => BoardLeft + CellPitch * col;
        public double RowY(int row) => BoardTop + CellPitch * row;

        public double MinLaunchX => WallLeft + BallRadius;
        public double MaxLaunchX => WallRight - BallRadius;
    }

    /// <summary>
    /// What the kid shoots (Port Plan "Gear"). The plain shot is free; each special shot opens after a boss and is then a
    /// stock, like Piffle's super balls: a level played with one uses one (Profile.specials, Progress.UseSpecial).
    /// </summary>
    public enum Gear
    {
        Pebbles,     // levels 1–3, always the نبّاطة
        Football,    // the plain shot from level 4, from the نبّاطة, a bow or the football alike
        Twin,        // كورة التوأم (world 1 boss): splits in two on its first block hit
        Ember,       // كورة الجمر (world 2 boss): every block it touches loses 1 more at the end of the turn
        Rocket,      // الكورة الصاروخية (world 3 boss): passes through the first block it hits
        // رؤيا's special shots (update 1.7), opened by the same bosses as his, and الدوّامة for both kids from world 4
        Candy,       // حفنة القرقيعان: leaves as three sweets in a fan; each crumbles on the first block it hits
        Henna,       // نقش الحناء: marks every block it touches; at the end of the turn each marked row loses 1 (each block once)
        Incense,     // المبخرة: the first block it hits sends smoke up its column: every block above loses 1
        Top,         // الدوّامة: the first block it hits, it spins on: each of the 8 blocks round it loses 1
    }

    /// <summary>
    /// What the kid shoots with, from level 4 the player's choice on the level card: the نبّاطة, the bow (once one is
    /// bought from السلاح) or the football. Looks and feel only: all three take the same off a block. The نبّاطة and the
    /// bow are two weapons, each with its own look (Profile.sling, Profile.bow), and both shoot the حصى style picked in
    /// السلاح (arrows from the bow). Until update 1.6 a bow was a look of the نبّاطة; Bow is last so the others keep their numbers.
    /// </summary>
    public enum Weapon { Sling, Ball, Bow }

    public static class GearRules
    {
        /// <summary>The weapon a level is played with: the نبّاطة in the pebble levels (1–3), the player's choice after that.</summary>
        public static Weapon WeaponFor(Gear gear, Weapon chosen) => gear == Gear.Pebbles ? Weapon.Sling : chosen;

        /// <summary>The level card's weapon button: the نبّاطة, then the bow (once he has one), then the football, and round again.</summary>
        public static Weapon NextWeapon(Weapon w, bool hasBow) =>
            w == Weapon.Sling ? (hasBow ? Weapon.Bow : Weapon.Ball) : w == Weapon.Bow ? Weapon.Ball : Weapon.Sling;

        /// <summary>
        /// How much one hit takes off a block: always 1, so the number on a date is the hits it needs. Until 14 November
        /// 2026 every shot from level 4 took 2; the numbers in the level files from level 4 on were halved (rounded up)
        /// when that changed, so each level needs exactly the hits it needed before (<see cref="LevelScale"/>).
        /// </summary>
        public static int Damage(Gear g) => 1;

        /// <summary>
        /// Points per point of a number, as a multiple of ScorePerDamage. From level 4 the numbers were halved, so each
        /// point counts double there: a hit scores what it did before, and the star lines in the level files still fit.
        /// </summary>
        public static int ScoreWeight(Gear g) => g == Gear.Pebbles ? 1 : 2;

        /// <summary>The kid uses the نبّاطة in levels 1 to 3 and gets his football at level 4.</summary>
        public static Gear ForLevel(int levelId) => levelId <= 3 ? Gear.Pebbles : Gear.Football;

        /// <summary>The first level each ball can be used on: special balls open after beating a chapter's boss (levels 16, 41, 66).</summary>
        public static int UnlockLevel(Gear g)
        {
            switch (g)
            {
                case Gear.Pebbles: return 1;
                case Gear.Football: return 4;
                case Gear.Twin: return Chapters.Last(1) + 1;
                case Gear.Ember: return Chapters.Last(2) + 1;
                case Gear.Rocket: return Chapters.Last(3) + 1;
                case Gear.Candy: return Chapters.Last(1) + 1;
                case Gear.Henna: return Chapters.Last(2) + 1;
                case Gear.Incense: return Chapters.Last(3) + 1;
                case Gear.Top: return Chapters.Last(4) + 1;
                default: return int.MaxValue;
            }
        }

        /// <summary>The ball a level is played with: levels 1–3 always use pebbles; later levels use the chosen ball if it is open.</summary>
        public static Gear Resolve(int levelId, Gear chosen, int highestBeaten)
        {
            if (levelId <= 3) return Gear.Pebbles;
            if (chosen == Gear.Pebbles) return Gear.Football;
            return highestBeaten + 1 >= UnlockLevel(chosen) ? chosen : Gear.Football;
        }
    }

    /// <summary>Chosen before a level and active for all of it (Port Plan "Power-ups").</summary>
    public enum Boost
    {
        Boots,       // الجزمة الذهبية / المطّاط الذهبي / الوتر الذهبي: every shot does double damage
        Sunglasses,  // النظارة الشمسية: the aim guide also shows the second bounce
        Sack,        // كيس الكور / كيس الحصى / جعبة السهام: +3 shots at the start
    }

    /// <summary>Used once during a level (Port Plan "Power-ups").</summary>
    public enum Item
    {
        Shake,       // هزّ النخلة: the smallest numbers drop to the rows nearest the kid and the dates go up a row
        Faz3a,       // فزعة: no rows come down for one turn
        Slipper,     // النعال الطاير: breaks one block you tap
        Watermelon,  // الحبحبة: splats a 3 x 3 area, whatever the numbers
    }

    /// <summary>The boosts picked on the level card.</summary>
    [Serializable]
    public struct BoostSet
    {
        public bool boots, sunglasses, sack;
        public BoostSet(bool boots, bool sunglasses, bool sack) { this.boots = boots; this.sunglasses = sunglasses; this.sack = sack; }
        public bool Has(Boost b) => b == Boost.Boots ? boots : b == Boost.Sunglasses ? sunglasses : sack;
    }
}
