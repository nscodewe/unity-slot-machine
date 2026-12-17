using System;
using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>
    /// Evaluates landed reel symbols against a paytable to determine virtual payouts.
    /// </summary>
    public interface IPaylineEvaluator
    {
        WinResult Evaluate(IReadOnlyList<SymbolId> centerSymbols, int betAmount);
    }

    /// <summary>
    /// Evaluates the center horizontal payline using strict three-of-a-kind matching:
    /// all three reels must land on the exact same symbol to win.
    /// </summary>
    public sealed class CenterPaylineEvaluator : IPaylineEvaluator
    {
        private readonly IReadOnlyDictionary<SymbolId, int> _threeOfAKindMultipliers;

        public CenterPaylineEvaluator(IReadOnlyDictionary<SymbolId, int> threeOfAKindMultipliers)
        {
            _threeOfAKindMultipliers = threeOfAKindMultipliers
                ?? throw new ArgumentNullException(nameof(threeOfAKindMultipliers));
        }

        public WinResult Evaluate(IReadOnlyList<SymbolId> centerSymbols, int betAmount)
        {
            if (centerSymbols == null || centerSymbols.Count != 3)
            {
                throw new ArgumentException("CenterPaylineEvaluator requires exactly 3 center symbols.", nameof(centerSymbols));
            }

            if (betAmount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(betAmount), "Bet amount must be positive.");
            }

            SymbolId first = centerSymbols[0];
            if (centerSymbols[1] != first || centerSymbols[2] != first)
            {
                return WinResult.Loss(betAmount);
            }

            if (!_threeOfAKindMultipliers.TryGetValue(first, out int multiplier) || multiplier <= 0)
            {
                return WinResult.Loss(betAmount);
            }

            int payout = checked(betAmount * multiplier);
            return new WinResult(true, first, multiplier, betAmount, payout);
        }
    }
}
