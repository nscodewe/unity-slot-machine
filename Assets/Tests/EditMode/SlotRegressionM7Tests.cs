using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Tests.EditMode
{
    [TestFixture]
    public sealed class SlotRegressionM7Tests
    {
        [Test]
        public void MonteCarlo_10000Spins_ProducesFairWeightedDistributionAndValidCredits()
        {
            SlotMachineConfig config = ScriptableObject.CreateInstance<SlotMachineConfig>();
            try
            {
                var rng = new SystemRandomProvider(20261218);
                SlotGameSession session = SlotGameSession.FromConfig(config, rng);
                var counts = new Dictionary<SymbolId, int>
                {
                    { SymbolId.Seven, 0 },
                    { SymbolId.TripleBar, 0 },
                    { SymbolId.Bell, 0 },
                    { SymbolId.Cherry, 0 }
                };

                int wins = 0;
                for (int i = 0; i < 10000; i++)
                {
                    if (session.NeedsRefill)
                    {
                        Assert.That(session.TryGrantFreeRefill(), Is.True);
                    }

                    Assert.That(session.TryBeginSpin(out SpinOutcome outcome), Is.True);
                    for (int r = 0; r < 3; r++)
                    {
                        counts[outcome.CenterSymbols[r]]++;
                    }

                    WinResult result = session.CompleteSpinAnimation();
                    if (result.IsWin)
                    {
                        wins++;
                        session.FinishWinPresentation();
                    }

                    Assert.That(session.Wallet.Credits, Is.GreaterThanOrEqualTo(0));
                    Assert.That(session.State, Is.EqualTo(SlotGameState.Idle));
                }

                // Weights: Cherry(4) > Bell(3) > TripleBar(2) > Seven(1) across 30,000 symbol stops.
                Assert.That(counts[SymbolId.Cherry], Is.GreaterThan(counts[SymbolId.Bell]));
                Assert.That(counts[SymbolId.Bell], Is.GreaterThan(counts[SymbolId.TripleBar]));
                Assert.That(counts[SymbolId.TripleBar], Is.GreaterThan(counts[SymbolId.Seven]));
                Assert.That(counts[SymbolId.Seven], Is.GreaterThan(2000));
                Assert.That(wins, Is.GreaterThan(500));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void InsufficientForHighBet_ButAffordableAtMinimumBet_DoesNotTriggerRefill()
        {
            var wallet = new SlotWallet(20, new[] { 10, 50, 100 }, defaultBetIndex: 1);
            var strip = new ReelStrip(new[] { SymbolId.Seven, SymbolId.Cherry });
            var evaluator = new CenterPaylineEvaluator(new Dictionary<SymbolId, int> { { SymbolId.Seven, 10 } });
            var session = new SlotGameSession(wallet, new[] { strip, strip, strip }, new SystemRandomProvider(1), evaluator);

            Assert.That(session.CanSpin, Is.False);
            Assert.That(session.NeedsRefill, Is.False);
            Assert.That(session.TryBeginSpin(out _), Is.False);

            Assert.That(session.TryAdjustBet(-1), Is.True);
            Assert.That(session.CanSpin, Is.True);
            Assert.That(session.TryBeginSpin(out _), Is.True);
        }
    }
}
