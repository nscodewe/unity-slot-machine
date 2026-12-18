using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;
using SlotMachine.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SlotMachine.Tests.PlayMode
{
    public sealed class SlotAnimationM4Tests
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

        [UnityTest]
        public IEnumerator Reels_StopStaggeredLeftToRight_BlockOverlappingSpins_AndLandOnOutcome()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("MainGame", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            SlotMachineController controller = Object.FindAnyObjectByType<SlotMachineController>();
            SlotMachineViewRoot viewRoot = controller.ViewRoot;

            // Rolls: 0 (Seven), 2 (TripleBar), 5 (Bell)
            controller.InitializeSession(new FixedSequenceRandom(0, 2, 5));

            viewRoot.HudView.SpinButton.onClick.Invoke();
            Assert.That(controller.Session.State, Is.EqualTo(SlotGameState.Spinning));
            Assert.That(viewRoot.HudView.SpinButton.interactable, Is.False);

            // Attempt overlapping spin while already spinning -> must be ignored.
            int creditsDuringSpin = controller.Session.Wallet.Credits;
            controller.HandleSpinRequested();
            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(creditsDuringSpin));

            var stopTimes = new[] { -1f, -1f, -1f };

            float timeout = Time.realtimeSinceStartup + 6f;
            while (controller.Session.State != SlotGameState.Idle && Time.realtimeSinceStartup < timeout)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (stopTimes[i] < 0f && !viewRoot.Reels[i].IsSpinning)
                    {
                        stopTimes[i] = Time.realtimeSinceStartup;
                    }
                }

                yield return null;
            }

            for (int i = 0; i < 3; i++)
            {
                if (stopTimes[i] < 0f && !viewRoot.Reels[i].IsSpinning)
                {
                    stopTimes[i] = Time.realtimeSinceStartup;
                }
            }

            Assert.That(controller.Session.State, Is.EqualTo(SlotGameState.Idle));
            Assert.That(stopTimes[0], Is.GreaterThan(0f));
            Assert.That(stopTimes[1], Is.GreaterThan(stopTimes[0]));
            Assert.That(stopTimes[2], Is.GreaterThan(stopTimes[1]));

            // Verify landed center sprites match the exact RNG symbols.
            SymbolId[] expected = { SymbolId.Seven, SymbolId.TripleBar, SymbolId.Bell };
            for (int i = 0; i < 3; i++)
            {
                Assert.That(viewRoot.Config.TryGetSymbolDefinition(expected[i], out SymbolDefinition def), Is.True);
                Assert.That(viewRoot.Reels[i].CenterCell.IconImage.sprite, Is.EqualTo(def.Sprite));
                Assert.That(viewRoot.Reels[i].SymbolContainer.anchoredPosition, Is.EqualTo(Vector2.zero));
            }
        }
    }
}
