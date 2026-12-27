using System;

namespace Alhaq.Core
{
    /// <summary>When the next ad is asked for, so one is waiting before a level ends and nothing is asked too often.</summary>
    public static class AdTiming
    {
        /// <summary>Google stops paying for an ad that waited an hour: one older than this is thrown away and loaded again.</summary>
        public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(55);

        /// <summary>Is an ad loaded at this moment still good now? (A clock that was set back makes it stale, never fresh for ever.)</summary>
        public static bool Fresh(DateTime loadedAt, DateTime now) => now >= loadedAt && now - loadedAt < FreshFor;

        /// <summary>Seconds to wait after this many failures in a row: 15, 30, 60 and so on, at most 10 minutes.</summary>
        public static float RetryAfter(int failures)
        {
            float wait = 15f;
            for (int i = 1; i < failures && wait < 600f; i++) wait *= 2f;
            return Math.Min(600f, wait);
        }
    }
}
