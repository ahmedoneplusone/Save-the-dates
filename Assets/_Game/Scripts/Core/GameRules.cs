using System;

namespace Alhaq.Core
{
    /// <summary>
    /// Every tunable rule in one place. Values follow the Gameplay Port Plan
    /// ("Ball bounce physics" table) and the concept board geometry.
    /// Units are board units: the playfield is 390 wide, y points down.
    /// </summary>
    [Serializable]
    public sealed class GameRules
    {
        // ---- clock
        public double StepHz = 240;              // fixed physics steps per second (divides 60 and 120 Hz screens)

        // ---- ball
        public double BallSpeed = 620;           // units per second, constant
        public double BallRadius = 7;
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

        public double Dt => 1.0 / StepHz;
        public double ColX(int col) => BoardLeft + CellPitch * col;
        public double RowY(int row) => BoardTop + CellPitch * row;

        public double MinLaunchX => WallLeft + BallRadius;
        public double MaxLaunchX => WallRight - BallRadius;
    }
}
