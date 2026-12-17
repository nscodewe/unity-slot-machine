using System;
using SlotMachine.Core;
using SlotMachine.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotMachine.Editor
{
    /// <summary>
    /// Batchmode CLI verification hooks for M1+ asset integrity, compilation, and WebGL readiness.
    /// </summary>
    public static class EditorBatchVerification
    {
        public static void VerifyM1Setup()
        {
            AssetSetupUtility.RunBatchAssetSetup();

            var config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(AssetSetupUtility.ConfigAssetPath);
            if (config == null)
            {
                throw new InvalidOperationException($"Missing SlotMachineConfig at '{AssetSetupUtility.ConfigAssetPath}'.");
            }

            foreach (SymbolId symbolId in Enum.GetValues(typeof(SymbolId)))
            {
                if (!config.TryGetSymbolDefinition(symbolId, out SymbolDefinition def) || def.Sprite == null)
                {
                    throw new InvalidOperationException($"Symbol '{symbolId}' is missing or has no assigned Sprite in DefaultSlotConfig.");
                }
            }

            var barSprites = AssetSetupUtility.LoadAllSprites("Assets/ProvidedAssets/slot-symbol4.png");
            if (barSprites.Count != 1 || barSprites[0].rect != new Rect(0f, 0f, 96f, 96f))
            {
                throw new InvalidOperationException($"Expected unified 96x96 sprite for slot-symbol4.png, got {barSprites.Count} slice(s).");
            }

            if (!PlayerSettings.WebGL.decompressionFallback)
            {
                throw new InvalidOperationException("PlayerSettings.WebGL.decompressionFallback must be enabled.");
            }

            Debug.Log("[EditorBatchVerification] M1 setup verification succeeded: all sprites, slices, DefaultSlotConfig, and WebGL settings verified.");
        }

        public static void VerifyM2SceneAndScreenshots()
        {
            PrefabAndSceneBuilder.CaptureM2VerificationScreenshots();
            VerifyM2SceneInternal();
        }

        private static void VerifyM2SceneInternal()
        {
            VerifyPrefabExists(PrefabAndSceneBuilder.SymbolCellPrefabPath);
            VerifyPrefabExists(PrefabAndSceneBuilder.ReelColumnPrefabPath);
            VerifyPrefabExists(PrefabAndSceneBuilder.PaytableRowPrefabPath);

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            if (buildScenes.Length == 0 || !buildScenes[0].enabled || buildScenes[0].path != PrefabAndSceneBuilder.ScenePath)
            {
                throw new InvalidOperationException("MainGame.unity is not registered as primary enabled build scene.");
            }

            Scene scene = EditorSceneManager.OpenScene(PrefabAndSceneBuilder.ScenePath, OpenSceneMode.Single);
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                AssertNoMissingScriptsRecursive(rootGo);
            }

            EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (es == null || es.GetComponent<InputSystemUIInputModule>() == null || es.GetComponent<StandaloneInputModule>() != null)
            {
                throw new InvalidOperationException("EventSystem must have InputSystemUIInputModule and no StandaloneInputModule.");
            }

            SlotMachineViewRoot root = UnityEngine.Object.FindAnyObjectByType<SlotMachineViewRoot>();
            SlotMachineController controller = UnityEngine.Object.FindAnyObjectByType<SlotMachineController>();
            if (root == null || controller == null || controller.ViewRoot != root ||
                root.Config == null || root.Reels == null || root.Reels.Length != 3 ||
                root.LeverView == null || root.HudView == null || root.PopupDialogView == null)
            {
                throw new InvalidOperationException("SlotMachineViewRoot or SlotMachineController is missing required serialized references.");
            }

            for (int i = 0; i < root.Reels.Length; i++)
            {
                ReelView reel = root.Reels[i];
                if (reel == null || reel.ViewportMask == null || reel.GlassOverlay == null ||
                    reel.GlassOverlay.sprite == null || reel.Cells.Count != 5)
                {
                    throw new InvalidOperationException($"Reel_{i} is incomplete or missing references.");
                }
            }

            Debug.Log("[EditorBatchVerification] M2 prefabs, MainGame.unity hierarchy, EventSystem, and screenshots verified.");
        }

        private static void VerifyPrefabExists(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Missing prefab at '{path}'.");
            }

            AssertNoMissingScriptsRecursive(prefab);
        }

        private static void AssertNoMissingScriptsRecursive(GameObject go)
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
            {
                throw new InvalidOperationException($"Missing script detected on GameObject '{go.name}'.");
            }

            foreach (Transform child in go.transform)
            {
                AssertNoMissingScriptsRecursive(child.gameObject);
            }
        }
    }
}
