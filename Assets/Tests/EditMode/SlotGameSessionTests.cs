using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Tests.EditMode
{
    [TestFixture]
    public sealed class SlotGameSessionTests
    {
        private sealed class FixedSequenceRandom : IRandomProvider
        {
            private readonly Queue<int> _values;

            public FixedSequenceRandom(params int[] values)
            {
                _values = new Queue<int>(values);
            }

            public int NextInt(int minInclusive, int maxExclusive)
            {
                return _values.Dequeue();
            }
        }

        [Test]
        public void SpinLifecycle_OnWin_TransitionsThroughAllStatesAndPaysOut()
        {
            SlotMachineConfig config = ScriptableObject.CreateInstance<SlotMachineConfig>();
            try
            {
                // Default strip: Seven(0, w=1), TripleBar(1, w=2), Bell(2, w=3), Cherry(3, w=4).
                // Roll 0 on all 3 reels lands on Seven -> 50x multiplier on default bet 10 = 500 payout.
                var rng = new FixedSequenceRandom(0, 0, 0);
                SlotGameSession session = SlotGameSession.FromConfig(config, rng);

                var observedStates = new List<SlotGameState>();
                session.StateChanged += state => observedStates.Add(state);

                Assert.That(session.State, Is.EqualTo(SlotGameState.Idle));
                Assert.That(session.TryBeginSpin(out SpinOutcome outcome), Is.True);
                Assert.That(session.State, Is.EqualTo(SlotGameState.Spinning));
                Assert.That(session.Wallet.Credits, Is.EqualTo(990));
                Assert.That(outcome.CenterSymbols, Is.EqualTo(new[] { SymbolId.Seven, SymbolId.Seven, SymbolId.Seven }));

                // Controls are locked while spinning.
                Assert.That(session.TryBeginSpin(out _), Is.False);
                Assert.That(session.TryAdjustBet(1), Is.False);

                WinResult result = session.CompleteSpinAnimation();
                Assert.That(result.IsWin, Is.True);
                Assert.That(result.Payout, Is.EqualTo(500));
                Assert.That(session.Wallet.Credits, Is.EqualTo(1490));
                Assert.That(session.State, Is.EqualTo(SlotGameState.PresentingWin));

                session.FinishWinPresentation();
                Assert.That(session.State, Is.EqualTo(SlotGameState.Idle));
                Assert.That(observedStates, Is.EqualTo(new[]
                {
                    SlotGameState.Spinning,
                    SlotGameState.Evaluating,
                    SlotGameState.PresentingWin,
                    SlotGameState.Idle
                }));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void SpinLifecycle_OnLoss_ReturnsDirectlyToIdle()
        {
            SlotMachineConfig config = ScriptableObject.CreateInstance<SlotMachineConfig>();
            try
            {
                // Roll 0 (Seven), Roll 1 (TripleBar), Roll 3 (Bell) -> Loss.
                var rng = new FixedSequenceRandom(0, 1, 3);
                SlotGameSession session = SlotGameSession.FromConfig(config, rng);

                Assert.That(session.TryBeginSpin(out _), Is.True);
                WinResult result = session.CompleteSpinAnimation();

                Assert.That(result.IsWin, Is.False);
                Assert.That(result.Payout, Is.EqualTo(0));
                Assert.That(session.Wallet.Credits, Is.EqualTo(990));
                Assert.That(session.State, Is.EqualTo(SlotGameState.Idle));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void NeedsRefill_AndFreeRefill_WorkOnlyWhenBelowMinimumBet()
        {
            var wallet = new SlotWallet(10, new[] { 10, 50 });
            var strip = new ReelStrip(new[] { SymbolId.Seven, SymbolId.Cherry });
            var evaluator = new CenterPaylineEvaluator(new Dictionary<SymbolId, int> { { SymbolId.Seven, 10 } });
            var rng = new FixedSequenceRandom(0, 1, 0);

            var session = new SlotGameSession(wallet, new[] { strip, strip, strip }, rng, evaluator, freeRefillAmount: 500);

            Assert.That(session.NeedsRefill, Is.False);
            Assert.That(session.TryGrantFreeRefill(), Is.False);

            Assert.That(session.TryBeginSpin(out _), Is.True);
            session.CompleteSpinAnimation();

            Assert.That(wallet.Credits, Is.EqualTo(0));
            Assert.That(session.NeedsRefill, Is.True);
            Assert.That(session.TryBeginSpin(out _), Is.False);

            Assert.That(session.TryGrantFreeRefill(), Is.True);
            Assert.That(wallet.Credits, Is.EqualTo(500));
            Assert.That(session.NeedsRefill, Is.False);
        }
    }
}
