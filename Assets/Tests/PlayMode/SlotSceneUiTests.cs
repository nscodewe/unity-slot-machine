using System.Collections;
using NUnit.Framework;
using SlotMachine.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace SlotMachine.Tests.PlayMode
{
    public sealed class SlotSceneUiTests
    {
        [UnityTest]
        public IEnumerator MainGameScene_LoadsWithValidHierarchy_References_AndModals()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("MainGame", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
            Assert.That(eventSystem, Is.Not.Null);
            Assert.That(eventSystem.GetComponent<InputSystemUIInputModule>(), Is.Not.Null);

            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.That(canvas, Is.Not.Null);
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.That(scaler, Is.Not.Null);
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));

            SlotMachineViewRoot viewRoot = Object.FindAnyObjectByType<SlotMachineViewRoot>();
            Assert.That(viewRoot, Is.Not.Null);
            Assert.That(viewRoot.Config, Is.Not.Null);
            Assert.That(viewRoot.Reels, Is.Not.Null.And.Length.EqualTo(3));

            for (int i = 0; i < viewRoot.Reels.Length; i++)
            {
                ReelView reel = viewRoot.Reels[i];
                Assert.That(reel, Is.Not.Null);
                Assert.That(reel.ViewportMask, Is.Not.Null);
                Assert.That(reel.GlassOverlay, Is.Not.Null);
                Assert.That(reel.GlassOverlay.sprite, Is.Not.Null);
                Assert.That(reel.Cells.Count, Is.EqualTo(5));
            }

            Assert.That(viewRoot.LeverView, Is.Not.Null);
            Assert.That(viewRoot.LeverView.LeverButton, Is.Not.Null);
            Assert.That(viewRoot.HudView, Is.Not.Null);
            Assert.That(viewRoot.HudView.SpinButton, Is.Not.Null);
            Assert.That(viewRoot.HudView.BetDecreaseButton, Is.Not.Null);
            Assert.That(viewRoot.HudView.BetIncreaseButton, Is.Not.Null);
            Assert.That(viewRoot.HudView.PaytableButton, Is.Not.Null);
            Assert.That(viewRoot.HudView.ResetCreditsButton, Is.Not.Null);
            Assert.That(viewRoot.HudView.CreditsValueText, Is.Not.Null);
            Assert.That(viewRoot.HudView.BetValueText, Is.Not.Null);
            Assert.That(viewRoot.HudView.WinValueText, Is.Not.Null);
            Assert.That(viewRoot.HudView.StatusText, Is.Not.Null);

            PopupDialogView popup = viewRoot.PopupDialogView;
            Assert.That(popup, Is.Not.Null);
            Assert.That(popup.ModalBackdrop.activeSelf, Is.False);

            popup.ShowPaytable();
            Assert.That(popup.ModalBackdrop.activeSelf, Is.True);
            Assert.That(popup.PaytablePanel.activeSelf, Is.True);
            Assert.That(popup.ConfirmPanel.activeSelf, Is.False);
            Assert.That(popup.PaytableRowsParent.childCount, Is.EqualTo(4));

            popup.ShowConfirm("TEST", "Refill?");
            Assert.That(popup.PaytablePanel.activeSelf, Is.False);
            Assert.That(popup.ConfirmPanel.activeSelf, Is.True);

            popup.HideAll();
            Assert.That(popup.ModalBackdrop.activeSelf, Is.False);
        }
    }
}
