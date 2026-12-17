using System;
using SlotMachine.Core;
using UnityEditor;
using UnityEngine;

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
    }
}
