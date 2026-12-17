using System;
using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>
    /// Pure C# state machine coordinating a 3-reel slot machine session:
    /// bet placement, RNG outcome generation, win evaluation, and virtual payouts.
    /// </summary>
    public sealed class SlotGameSession
    {
        private readonly ReelStrip[] _reelStrips;
        private readonly IRandomProvider _random;
        private readonly IPaylineEvaluator _evaluator;
        private readonly int _freeRefillAmount;

        private int _activeBet;

        public SlotGameState State { get; private set; } = SlotGameState.Idle;
        public SlotWallet Wallet { get; }
        public SpinOutcome LastOutcome { get; private set; }
        public WinResult LastWinResult { get; private set; }
        public IReadOnlyList<ReelStrip> ReelStrips => _reelStrips;

        public bool CanSpin => State == SlotGameState.Idle && Wallet.CanAffordCurrentBet;
        public bool NeedsRefill => State == SlotGameState.Idle && !Wallet.CanAffordMinimumBet;

        public event Action<SlotGameState> StateChanged;
        public event Action<SpinOutcome, int> SpinStarted;
        public event Action<WinResult> SpinEvaluated;

        public SlotGameSession(
            SlotWallet wallet,
            ReelStrip[] reelStrips,
            IRandomProvider random,
            IPaylineEvaluator evaluator,
            int freeRefillAmount = 500)
        {
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));

            if (reelStrips == null || reelStrips.Length != 3)
            {
                throw new ArgumentException("SlotGameSession requires exactly 3 reel strips.", nameof(reelStrips));
            }

            _reelStrips = new ReelStrip[3];
            for (int i = 0; i < 3; i++)
            {
                _reelStrips[i] = reelStrips[i] ?? throw new ArgumentNullException(nameof(reelStrips));
            }

            _freeRefillAmount = Math.Max(1, freeRefillAmount);
        }

        public static SlotGameSession FromConfig(SlotMachineConfig config, IRandomProvider random = null)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var weights = new Dictionary<SymbolId, int>(config.Symbols.Count);
            for (int i = 0; i < config.Symbols.Count; i++)
            {
                SymbolDefinition def = config.Symbols[i];
                if (def != null)
                {
                    weights[def.Id] = def.Weight;
                }
            }

            var strips = new ReelStrip[3];
            for (int i = 0; i < 3; i++)
            {
                strips[i] = new ReelStrip(config.ReelStripOrder, weights);
            }

            var wallet = new SlotWallet(config.StartingCredits, config.BetSteps, config.DefaultBetIndex);
            var evaluator = new CenterPaylineEvaluator(config.BuildMultiplierLookup());

            return new SlotGameSession(
                wallet,
                strips,
                random ?? new SystemRandomProvider(),
                evaluator,
                config.FreeRefillAmount);
        }

        public bool TryAdjustBet(int delta)
        {
            if (State != SlotGameState.Idle)
            {
                return false;
            }

            return Wallet.StepBet(delta);
        }

        /// <summary>
        /// Validates state and credits, deducts the current bet, generates all 3 RNG reel stops,
        /// and transitions to <see cref="SlotGameState.Spinning"/>.
        /// </summary>
        public bool TryBeginSpin(out SpinOutcome outcome)
        {
            if (State != SlotGameState.Idle || !Wallet.TryPlaceBet(out _activeBet))
            {
                outcome = default;
                return false;
            }

            var stopIndices = new int[3];
            var centerSymbols = new SymbolId[3];

            for (int i = 0; i < 3; i++)
            {
                int stopIndex = _reelStrips[i].SelectRandomStopIndex(_random);
                stopIndices[i] = stopIndex;
                centerSymbols[i] = _reelStrips[i].GetSymbolAt(stopIndex);
            }

            outcome = new SpinOutcome(stopIndices, centerSymbols);
            LastOutcome = outcome;

            SetState(SlotGameState.Spinning);
            SpinStarted?.Invoke(outcome, _activeBet);
            return true;
        }

        /// <summary>
        /// Transitions from <see cref="SlotGameState.Spinning"/> through <see cref="SlotGameState.Evaluating"/>,
        /// resolves the payline, credits any virtual payout, and moves to <see cref="SlotGameState.PresentingWin"/>
        /// on wins or directly back to <see cref="SlotGameState.Idle"/> on losses.
        /// </summary>
        public WinResult CompleteSpinAnimation()
        {
            if (State != SlotGameState.Spinning)
            {
                throw new InvalidOperationException($"Cannot complete spin animation while in state {State}.");
            }

            SetState(SlotGameState.Evaluating);

            WinResult result = _evaluator.Evaluate(LastOutcome.CenterSymbols, _activeBet);
            LastWinResult = result;

            if (result.IsWin)
            {
                Wallet.AddPayout(result.Payout);
                SetState(SlotGameState.PresentingWin);
            }
            else
            {
                SetState(SlotGameState.Idle);
            }

            SpinEvaluated?.Invoke(result);
            return result;
        }

        /// <summary>
        /// Completes win celebration presentation and returns the session to <see cref="SlotGameState.Idle"/>.
        /// </summary>
        public void FinishWinPresentation()
        {
            if (State != SlotGameState.PresentingWin)
            {
                return;
            }

            SetState(SlotGameState.Idle);
        }

        public bool TryGrantFreeRefill()
        {
            if (!NeedsRefill)
            {
                return false;
            }

            Wallet.Refill(_freeRefillAmount);
            return true;
        }

        public bool TryResetCredits(int targetCredits)
        {
            if (State != SlotGameState.Idle)
            {
                return false;
            }

            Wallet.ResetCredits(targetCredits);
            return true;
        }

        private void SetState(SlotGameState nextState)
        {
            if (State == nextState)
            {
                return;
            }

            State = nextState;
            StateChanged?.Invoke(nextState);
        }
    }
}
