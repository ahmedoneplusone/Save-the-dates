using System;

namespace Alhaq.Core
{
    /// <summary>What waits behind the map's «التحديات» button: one count for the badge, so nothing has to stand over the road.</summary>
    public static class Challenges
    {
        /// <summary>Today's challenge and the week's prize not won yet, missions to collect, the league's prize and the week's gift.</summary>
        public static int Waiting(Profile p, DateTime now)
        {
            int n = 0;
            if (Progress.DailyOpen(p) && !Progress.DailyDone(p, Progress.DayKey(now))) n++;
            if (Progress.WeeklyOpen(p) && p.weeklyWinWeek != Progress.WeekKey(now)) n++;
            if (Missions.Open(p)) n += Missions.Waiting(p);
            if (League.Open(p) && League.PrizeReady(p)) n++;
            if (Moments.Open(p) && Moments.GiftReady(p, now)) n++;
            return n;
        }
    }
}
