using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Centralizes New Input System helpers so runtime UI and keyboard shortcuts
    /// remain compatible with ActiveInputHandler = InputSystem only and WebGL builds.
    /// </summary>
    public static class SlotInputHelper
    {
        /// <summary>
        /// Ensures an <see cref="EventSystem"/> exists and uses <see cref="InputSystemUIInputModule"/>.
        /// </summary>
        public static EventSystem EnsureInputSystemEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing == null)
            {
                var go = new GameObject("EventSystem");
                existing = go.AddComponent<EventSystem>();
            }

            if (existing.GetComponent<InputSystemUIInputModule>() == null)
            {
                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            return existing;
        }

        /// <summary>
        /// Returns true on the frame Space or Enter/NumpadEnter is pressed via the New Input System.
        /// </summary>
        public static bool WasSpinShortcutPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            return keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame;
        }
    }
}
