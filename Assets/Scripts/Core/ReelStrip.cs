using System;
using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>
    /// Circular ordered sequence of symbols on a single reel, supporting
    /// weighted random stop selection and wrap-around symbol lookup.
    /// </summary>
    public sealed class ReelStrip
    {
        private readonly SymbolId[] _symbols;
        private readonly int[] _stopWeights;
        private readonly int _totalWeight;

        public int Length => _symbols.Length;

        public ReelStrip(IReadOnlyList<SymbolId> orderedSymbols, IReadOnlyDictionary<SymbolId, int> symbolWeights = null)
        {
            if (orderedSymbols == null || orderedSymbols.Count == 0)
            {
                throw new ArgumentException("ReelStrip requires at least one symbol.", nameof(orderedSymbols));
            }

            _symbols = new SymbolId[orderedSymbols.Count];
            _stopWeights = new int[orderedSymbols.Count];
            int total = 0;

            for (int i = 0; i < orderedSymbols.Count; i++)
            {
                SymbolId symbol = orderedSymbols[i];
                _symbols[i] = symbol;

                int weight = 1;
                if (symbolWeights != null && symbolWeights.TryGetValue(symbol, out int configuredWeight))
                {
                    weight = Math.Max(1, configuredWeight);
                }

                _stopWeights[i] = weight;
                total += weight;
            }

            _totalWeight = total;
        }

        public SymbolId GetSymbolAt(int index)
        {
            int wrapped = ((index % _symbols.Length) + _symbols.Length) % _symbols.Length;
            return _symbols[wrapped];
        }

        /// <summary>
        /// Selects a random stop index on the reel using configured symbol weights.
        /// </summary>
        public int SelectRandomStopIndex(IRandomProvider random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            int roll = random.NextInt(0, _totalWeight);
            int cumulative = 0;

            for (int i = 0; i < _stopWeights.Length; i++)
            {
                cumulative += _stopWeights[i];
                if (roll < cumulative)
                {
                    return i;
                }
            }

            return _stopWeights.Length - 1;
        }
    }
}
