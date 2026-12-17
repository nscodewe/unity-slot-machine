using System.Collections;
using NUnit.Framework;
using SlotMachine.Core;
using SlotMachine.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;

namespace SlotMachine.Tests.PlayMode
{
    public sealed class SlotRuntimeSmokeTests
    {
        [UnityTest]
        public IEnumerator InputSystemEventSystem_AndSessionCreation_SucceedInPlayMode()
        {
            EventSystem eventSystem = SlotInputHelper.EnsureInputSystemEventSystem();
            yield return null;

            Assert.That(eventSystem, Is.Not.Null);
            Assert.That(eventSystem.GetComponent<InputSystemUIInputModule>(), Is.Not.Null);

            SlotMachineConfig config = ScriptableObject.CreateInstance<SlotMachineConfig>();
            SlotGameSession session = SlotGameSession.FromConfig(config, new SystemRandomProvider(42));

            Assert.That(session.State, Is.EqualTo(SlotGameState.Idle));
            Assert.That(session.Wallet.Credits, Is.EqualTo(1000));

            Object.Destroy(config);
            Object.Destroy(eventSystem.gameObject);
        }
    }
}
