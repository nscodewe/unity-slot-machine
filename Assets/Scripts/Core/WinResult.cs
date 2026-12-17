namespace SlotMachine.Core
{
    /// <summary>
    /// Immutable evaluation result for a completed spin on the center payline.
    /// </summary>
    public readonly struct WinResult
    {
        public bool IsWin { get; }
        public SymbolId MatchedSymbol { get; }
        public int Multiplier { get; }
        public int BetAmount { get; }
        public int Payout { get; }

        public WinResult(bool isWin, SymbolId matchedSymbol, int multiplier, int betAmount, int payout)
        {
            IsWin = isWin;
            MatchedSymbol = matchedSymbol;
            Multiplier = multiplier;
            BetAmount = betAmount;
            Payout = payout;
        }

        public static WinResult Loss(int betAmount)
        {
            return new WinResult(false, default, 0, betAmount, 0);
        }
    }
}
