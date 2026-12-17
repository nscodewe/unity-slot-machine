using System;

namespace SlotMachine.Core
{
    /// <summary>
    /// Abstraction over random integer generation so gameplay RNG can be injected
    /// and deterministically verified in automated tests.
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>
        /// Returns a random integer in [minInclusive, maxExclusive).
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);
    }

    /// <summary>
    /// Default RNG implementation backed by <see cref="System.Random"/>.
    /// </summary>
    public sealed class SystemRandomProvider : IRandomProvider
    {
        private readonly Random _random;

        public SystemRandomProvider()
        {
            _random = new Random();
        }

        public SystemRandomProvider(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
