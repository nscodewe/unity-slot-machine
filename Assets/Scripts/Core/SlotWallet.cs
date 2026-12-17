using System;
using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>
    /// Manages virtual credit balance, discrete bet steps, and bet/payout transactions.
    /// </summary>
    public sealed class SlotWallet
    {
        private readonly int[] _betSteps;
        private int _currentBetIndex;

        public int Credits { get; private set; }
        public int CurrentBetIndex => _currentBetIndex;
        public int CurrentBet => _betSteps[_currentBetIndex];
        public int MinimumBet => _betSteps[0];
        public IReadOnlyList<int> BetSteps => _betSteps;
        public bool CanAffordCurrentBet => Credits >= CurrentBet;
        public bool CanAffordMinimumBet => Credits >= MinimumBet;

        public event Action<int> CreditsChanged;
        public event Action<int> BetChanged;

        public SlotWallet(int startingCredits, IReadOnlyList<int> betSteps, int defaultBetIndex = 0)
        {
            if (startingCredits < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingCredits), "Starting credits cannot be negative.");
            }

            if (betSteps == null || betSteps.Count == 0)
            {
                throw new ArgumentException("At least one bet step is required.", nameof(betSteps));
            }

            _betSteps = new int[betSteps.Count];
            for (int i = 0; i < betSteps.Count; i++)
            {
                if (betSteps[i] <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(betSteps), "All bet steps must be positive.");
                }

                _betSteps[i] = betSteps[i];
            }

            Credits = startingCredits;
            _currentBetIndex = Math.Clamp(defaultBetIndex, 0, _betSteps.Length - 1);
        }

        public bool TrySelectBetIndex(int index)
        {
            if (index < 0 || index >= _betSteps.Length || index == _currentBetIndex)
            {
                return false;
            }

            _currentBetIndex = index;
            BetChanged?.Invoke(CurrentBet);
            return true;
        }

        public bool StepBet(int delta)
        {
            int targetIndex = Math.Clamp(_currentBetIndex + delta, 0, _betSteps.Length - 1);
            return TrySelectBetIndex(targetIndex);
        }

        public bool TryPlaceBet(out int placedBet)
        {
            if (!CanAffordCurrentBet)
            {
                placedBet = 0;
                return false;
            }

            placedBet = CurrentBet;
            Credits -= placedBet;
            CreditsChanged?.Invoke(Credits);
            return true;
        }

        public void AddPayout(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Payout cannot be negative.");
            }

            if (amount == 0)
            {
                return;
            }

            Credits = checked(Credits + amount);
            CreditsChanged?.Invoke(Credits);
        }

        public void Refill(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Refill amount must be positive.");
            }

            Credits = checked(Credits + amount);
            CreditsChanged?.Invoke(Credits);
        }

        public void ResetCredits(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Credits cannot be negative.");
            }

            Credits = amount;
            CreditsChanged?.Invoke(Credits);
        }
    }
}
