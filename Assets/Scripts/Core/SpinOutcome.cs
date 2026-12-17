using System;

namespace SlotMachine.Core
{
    /// <summary>
    /// Immutable RNG outcome for a 3-reel spin, storing both the stop index
    /// and resolved center-payline symbol for each reel.
    /// </summary>
    public readonly struct SpinOutcome
    {
        public int[] StopIndices { get; }
        public SymbolId[] CenterSymbols { get; }

        public SpinOutcome(int[] stopIndices, SymbolId[] centerSymbols)
        {
            if (stopIndices == null || stopIndices.Length != 3)
            {
                throw new ArgumentException("SpinOutcome requires exactly 3 stop indices.", nameof(stopIndices));
            }

            if (centerSymbols == null || centerSymbols.Length != 3)
            {
                throw new ArgumentException("SpinOutcome requires exactly 3 center symbols.", nameof(centerSymbols));
            }

            StopIndices = (int[])stopIndices.Clone();
            CenterSymbols = (SymbolId[])centerSymbols.Clone();
        }
    }
}
