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
    public sealed class SlotGameplayM3Tests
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
        public IEnumerator SpinAndBetControls_SyncRngOutcome_AndCreditsCorrectly()
        {
            yield return LoadMainGame();

            SlotMachineController controller = Object.FindAnyObjectByType<SlotMachineController>();
            SlotMachineViewRoot viewRoot = controller.ViewRoot;
            Assert.That(controller, Is.Not.Null);

            // Roll 0,0,0 -> all Seven (50x). Bet step up from 10 -> 25 -> payout 1,250.
            controller.InitializeSession(new FixedSequenceRandom(0, 0, 0));

            viewRoot.HudView.BetIncreaseButton.onClick.Invoke();
            Assert.That(controller.Session.Wallet.CurrentBet, Is.EqualTo(25));
            Assert.That(viewRoot.HudView.BetValueText.text, Is.EqualTo("25"));

            viewRoot.HudView.SpinButton.onClick.Invoke();

            // Wait for potential M4 animation or immediate M3 resolution.
            float timeout = Time.realtimeSinceStartup + 5f;
            while (controller.Session.State != SlotGameState.Idle && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(controller.Session.State, Is.EqualTo(SlotGameState.Idle));
            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(1000 - 25 + 1250));
            Assert.That(viewRoot.HudView.CreditsValueText.text, Is.EqualTo("2,225"));
            Assert.That(viewRoot.HudView.WinValueText.text, Is.EqualTo("1,250"));

            Assert.That(viewRoot.Config.TryGetSymbolDefinition(SymbolId.Seven, out SymbolDefinition sevenDef), Is.True);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(viewRoot.Reels[i].CenterCell.IconImage.sprite, Is.EqualTo(sevenDef.Sprite));
            }
        }

        [UnityTest]
        public IEnumerator InsufficientCredits_AndModals_BehaveCorrectly()
        {
            yield return LoadMainGame();

            SlotMachineController controller = Object.FindAnyObjectByType<SlotMachineController>();
            SlotMachineViewRoot viewRoot = controller.ViewRoot;

            // Roll 0 (Seven), 1 (TripleBar), 3 (Bell) -> Loss.
            controller.InitializeSession(new FixedSequenceRandom(0, 1, 3));

            // Drain credits down to 0 by resetting to 10 and spinning once.
            controller.Session.TryResetCredits(10);
            viewRoot.HudView.SpinButton.onClick.Invoke();

            float timeout = Time.realtimeSinceStartup + 5f;
            while (controller.Session.State != SlotGameState.Idle && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(0));
            Assert.That(viewRoot.PopupDialogView.ConfirmPanel.activeSelf, Is.True);

            // Confirm Yes -> grants 500 free refill credits.
            viewRoot.PopupDialogView.YesButton.onClick.Invoke();
            Assert.That(viewRoot.PopupDialogView.IsAnyModalOpen, Is.False);
            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(500));

            // Paytable modal open/close.
            viewRoot.HudView.PaytableButton.onClick.Invoke();
            Assert.That(viewRoot.PopupDialogView.PaytablePanel.activeSelf, Is.True);
            viewRoot.PopupDialogView.PaytableCloseButton.onClick.Invoke();
            Assert.That(viewRoot.PopupDialogView.IsAnyModalOpen, Is.False);

            // Reset credits modal Yes -> back to 1,000.
            viewRoot.HudView.ResetCreditsButton.onClick.Invoke();
            Assert.That(viewRoot.PopupDialogView.ConfirmPanel.activeSelf, Is.True);
            viewRoot.PopupDialogView.YesButton.onClick.Invoke();
            Assert.That(controller.Session.Wallet.Credits, Is.EqualTo(1000));
        }

        private static IEnumerator LoadMainGame()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("MainGame", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
        }
    }
}
