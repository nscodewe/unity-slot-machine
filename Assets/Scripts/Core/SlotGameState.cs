namespace SlotMachine.Core
{
    /// <summary>
    /// Explicit finite states governing the slot machine lifecycle.
    /// </summary>
    public enum SlotGameState
    {
        /// <summary>Waiting for player input (bet adjustment or spin trigger).</summary>
        Idle = 0,

        /// <summary>Reels are spinning and player spin/bet controls are locked.</summary>
        Spinning = 1,

        /// <summary>Reels have landed and the payline outcome is being resolved.</summary>
        Evaluating = 2,

        /// <summary>Winning combination feedback and virtual payout tally are active.</summary>
        PresentingWin = 3
    }
}
