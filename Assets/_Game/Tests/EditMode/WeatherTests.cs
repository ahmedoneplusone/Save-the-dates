using System.Collections.Generic;
using Alhaq.Core;
using NUnit.Framework;

namespace Alhaq.Tests
{
    /// <summary>The sandy wind (Weather): which levels have it, and that it curves a shot and its guide alike.</summary>
    public class WeatherTests
    {
        static readonly GameRules R = new GameRules();

        [Test]
        public void OnlySomeLevelsAfterTheFirstRegionAndNeverABoss()
        {
            int windy = 0;
            for (int id = 1; id <= Chapters.Levels; id++)
            {
                var w = Weather.For(id);
                if (w == WeatherKind.Calm) continue;
                windy++;
                Assert.Greater(id, Chapters.Last(1));
                Assert.IsFalse(Chapters.IsBoss(id));
                Assert.Greater(Chapters.Local(id), 3);
            }
            Assert.That(windy, Is.InRange(6, 16), "a twist now and then");
            Assert.AreEqual(0, Weather.Wind(5));
        }

        [Test]
        public void TheWindCurvesTheBallAndTheGuideFollows()
        {
            var L = new LevelData { id = 40, balls = 1, launchX = R.ColX(3) + R.CellSize / 2, goal = GoalType.ClearBoard, twoStars = 1, threeStars = 2 };
            L.cells.Add(new CellData(0, 0, BlockShape.Square, 99));
            var calm = new BallSim(R, L.BuildBoard(R));
            var windy = new BallSim(R, L.BuildBoard(R)) { Wind = Weather.Strength };
            Vec2 start = new Vec2(R.ColX(3), R.Ground), up = Vec2.FromAngleDeg(-90);
            var a = calm.TraceGuide(start, up, 0);
            var b = windy.TraceGuide(start, up, 0);
            Vec2 endA = a[a.Count - 1], endB = b[b.Count - 1];
            Assert.Greater(endB.X, endA.X + 3, "a wind to the right bends the shot right");
            windy.Shoot(start, up, 1);
            double firstX = double.NaN;
            for (int i = 0; i < 2400 && double.IsNaN(firstX); i++)
            {
                windy.Step();
                foreach (var e in windy.Events) if (e.Type == SimEventType.Bounce) { firstX = e.Pos.X; break; }
            }
            Assert.AreEqual(endB.X, firstX, 2.5, "the ball meets the ceiling where the guide said");
        }
    }
}
