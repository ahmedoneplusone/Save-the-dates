namespace Alhaq.Core
{
    /// <summary>
    /// A small seeded generator (SplitMix64) with the same sequence on every platform and runtime,
    /// so pinwheel spins, offshoot growth, shuffles and the level tester replay exactly.
    /// System.Random is not used because its algorithm is not promised across runtimes.
    /// </summary>
    public sealed class SeededRandom
    {
        ulong _state;

        public SeededRandom(int seed) { _state = unchecked((ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL); }

        SeededRandom() { }

        /// <summary>An independent copy that continues the same sequence (for the bot's look-ahead).</summary>
        public SeededRandom Clone() => new SeededRandom { _state = _state };

        /// <summary>Where the sequence is, as text (a saved level goes on with the same numbers).</summary>
        public string State => _state.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public static SeededRandom FromState(string s) =>
            new SeededRandom { _state = ulong.Parse(s, System.Globalization.CultureInfo.InvariantCulture) };

        public ulong NextULong()
        {
            unchecked
            {
                ulong z = _state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Uniform in [0, 1).</summary>
        public double NextDouble() => (NextULong() >> 11) * (1.0 / 9007199254740992.0);

        /// <summary>Uniform integer in [0, n).</summary>
        public int Next(int n) => n <= 1 ? 0 : (int)(NextULong() % (ulong)n);

        /// <summary>Uniform integer in [lo, hi] inclusive.</summary>
        public int Range(int lo, int hi) => hi <= lo ? lo : lo + Next(hi - lo + 1);

        /// <summary>Uniform in [lo, hi).</summary>
        public double Range(double lo, double hi) => lo + (hi - lo) * NextDouble();

        public bool Chance(double p) => NextDouble() < p;
    }
}
