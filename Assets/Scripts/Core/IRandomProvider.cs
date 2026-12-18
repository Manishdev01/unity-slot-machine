using System;

namespace SlotGame.Core
{
    /// <summary>Abstraction over the random source so outcomes can be seeded in tests and the RTP simulator.</summary>
    public interface IRandomProvider
    {
        /// <summary>Returns a uniformly distributed integer in [0, maxExclusive).</summary>
        int Next(int maxExclusive);
    }

    /// <summary>
    /// Default RNG. System.Random.Next(n) is unbiased over [0, n) and works on every platform
    /// (including WebGL, where the cryptographic RNG is not available). Each machine gets its own
    /// instance seeded from a GUID, so sessions are unpredictable.
    /// </summary>
    public sealed class SystemRandomProvider : IRandomProvider
    {
        private readonly Random random;

        public SystemRandomProvider() : this(Guid.NewGuid().GetHashCode()) { }

        public SystemRandomProvider(int seed)
        {
            random = new Random(seed);
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            return random.Next(maxExclusive);
        }
    }
}
