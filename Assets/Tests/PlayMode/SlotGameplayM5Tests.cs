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
    public sealed class SlotGameplayM5Tests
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
        public IEnumerator WinPresentation_AndStrictThreeSymbolRule_WorkEndToEnd()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("MainGame", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            SlotMachineController controller = Object.FindAnyObjectByType<SlotMachineController>();
            SlotMachineViewRoot viewRoot = controller.ViewRoot;

            // Spin 1: 3x Cherry (rolls 6,6,6 on default weights: 0=Seven, 1..2=BAR, 3..5=Bell, 6..9=Cherry).
            // Bet = 10 -> 10x multiplier = 100 payout.
            // Spin 2: 2x Cherry + 1x Bell (rolls 6,6,3) -> Strict loss (0 payout).
            controller.InitializeSession(new FixedSequenceRandom(6, 6, 6, 6, 6, 3));

            viewRoot.HudView.SpinButton.onClick.Invoke();

            bool sawPresentingWin = false;
            float timeout = Time.realtimeSinceStartup + 6f;
            while (controller.Session.State != SlotGameState.Idle && Time.realtimeSinceStartup < timeout)
            {
                if (controller.Session.State == SlotGameState.PresentingWin)
                {
                    sawPresentingWin = true;
                }

                yield return null;
            }

            Assert.That(sawPresentingWin, Is.True);
            Assert.That(controller.Session.State, Is.EqualTo(SlotGameState.Idle));
            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(1000 - 10 + 100));
            Assert.That(viewRoot.HudView.WinValueText.text, Is.EqualTo("100"));
            Assert.That(viewRoot.Reels[0].CenterCell.transform.localScale, Is.EqualTo(Vector3.one));

            // Spin 2: Two Cherries + One Bell -> strict loss, LastWin resets to 0.
            viewRoot.HudView.SpinButton.onClick.Invoke();
            timeout = Time.realtimeSinceStartup + 6f;
            while (controller.Session.State != SlotGameState.Idle && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(controller.Session.LastWinResult.IsWin, Is.False);
            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(1090 - 10));
            Assert.That(viewRoot.HudView.WinValueText.text, Is.EqualTo("0"));
        }
    }
}
