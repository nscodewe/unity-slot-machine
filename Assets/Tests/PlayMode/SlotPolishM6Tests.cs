using System.Collections;
using NUnit.Framework;
using SlotMachine.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SlotMachine.Tests.PlayMode
{
    public sealed class SlotPolishM6Tests
    {
        [UnityTest]
        public IEnumerator MuteAndAutoSpinButtons_ToggleCleanly()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("MainGame", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            SlotMachineController controller = Object.FindAnyObjectByType<SlotMachineController>();
            SlotMachineViewRoot viewRoot = controller.ViewRoot;

            Assert.That(viewRoot.SoundBank, Is.Not.Null);
            Assert.That(viewRoot.SoundBank.IsMuted, Is.False);

            viewRoot.HudView.MuteButton.onClick.Invoke();
            Assert.That(viewRoot.SoundBank.IsMuted, Is.True);

            viewRoot.HudView.MuteButton.onClick.Invoke();
            Assert.That(viewRoot.SoundBank.IsMuted, Is.False);

            viewRoot.HudView.AutoSpinButton.onClick.Invoke();
            viewRoot.HudView.AutoSpinButton.onClick.Invoke();
        }
    }
}
