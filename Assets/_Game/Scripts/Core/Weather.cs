namespace Alhaq.Core
{
    /// <summary>A level's weather that changes play (update 1.7, "weather that affects play").</summary>
    public enum WeatherKind { Calm, WindLeft, WindRight }

    /// <summary>
    /// Some levels from the second region on have a sandy wind (عجاج) that pushes every shot gently sideways: the ball's
    /// direction leans toward the wind a little each moment (BallSim.Wind), so a shot curves, and the aim guide curves with
    /// it. It is gentle on purpose (bot tested: see WeatherTests) and never on a boss, the first levels of a region or the
    /// levels that introduce something new, so it is a twist, not a wall.
    /// </summary>
    public static class Weather
    {
        /// <summary>How hard the wind leans a shot: added to its unit direction per second (sideways).</summary>
        public const double Strength = 0.16;

        public static WeatherKind For(int levelId)
        {
            if (levelId <= Chapters.Last(1) || levelId > Chapters.Levels || Chapters.IsBoss(levelId)) return WeatherKind.Calm;
            if (Chapters.Local(levelId) <= 3) return WeatherKind.Calm;
            if (levelId % 9 != 4) return WeatherKind.Calm;
            return (levelId / 9) % 2 == 0 ? WeatherKind.WindLeft : WeatherKind.WindRight;
        }

        /// <summary>The sideways push for BallSim.Wind (negative: toward the left).</summary>
        public static double Wind(int levelId)
        {
            var w = For(levelId);
            return w == WeatherKind.WindLeft ? -Strength : w == WeatherKind.WindRight ? Strength : 0;
        }
    }
}
