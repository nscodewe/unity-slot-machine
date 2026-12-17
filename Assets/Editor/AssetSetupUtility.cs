using System;
using System.Collections.Generic;
using SlotMachine.Core;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SlotMachine.Editor
{
    /// <summary>
    /// Automates sprite import settings, sprite slicing/pivots, and ScriptableObject
    /// configuration for supplied assets without modifying original PNG files.
    /// </summary>
    public static class AssetSetupUtility
    {
        public const string ProvidedAssetsFolder = "Assets/ProvidedAssets";
        public const string ConfigAssetPath = "Assets/ScriptableObjects/DefaultSlotConfig.asset";

        private static readonly string[] PixelArtTextures =
        {
            "Assets/ProvidedAssets/slot-machine1.png",
            "Assets/ProvidedAssets/slot-machine2.png",
            "Assets/ProvidedAssets/slot-machine3.png",
            "Assets/ProvidedAssets/slot-machine4.png",
            "Assets/ProvidedAssets/slot-machine5.png",
            "Assets/ProvidedAssets/slot-symbol1.png",
            "Assets/ProvidedAssets/slot-symbol2.png",
            "Assets/ProvidedAssets/slot-symbol3.png",
            "Assets/ProvidedAssets/slot-symbol4.png"
        };

        private static readonly string[] SmoothUiTextures =
        {
            "Assets/ProvidedAssets/bg_gradient.png",
            "Assets/ProvidedAssets/popup.png",
            "Assets/ProvidedAssets/slot_machine_Middle_box.png",
            "Assets/ProvidedAssets/slot_machine_buttons-02.png",
            "Assets/ProvidedAssets/slot_machine_buttons-03.png",
            "Assets/ProvidedAssets/slot_machine_buttons-04.png",
            "Assets/ProvidedAssets/Yes_No_Btn.png"
        };

        [MenuItem("SlotMachine/M1/Configure Assets And Config")]
        public static void ConfigureAssetsAndConfig()
        {
            EnsureProjectFolders();
            ConfigureAllProvidedSprites();
            EnsureDefaultSlotConfig();
            ConfigureWebGlCompatibilityDefaults();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AssetSetupUtility] M1 asset configuration and DefaultSlotConfig complete.");
        }

        /// <summary>
        /// Batchmode CLI entry point for automated M1 setup.
        /// </summary>
        public static void RunBatchAssetSetup()
        {
            ConfigureAssetsAndConfig();
        }

        public static void EnsureProjectFolders()
        {
            string[] folders =
            {
                "Assets/Scripts",
                "Assets/Scripts/Core",
                "Assets/Scripts/Runtime",
                "Assets/Editor",
                "Assets/Prefabs",
                "Assets/Animations",
                "Assets/UI",
                "Assets/Sounds",
                "Assets/ScriptableObjects",
                "Assets/Tests",
                "Assets/Tests/EditMode",
                "Assets/Tests/PlayMode"
            };

            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    int split = folder.LastIndexOf('/');
                    string parent = folder.Substring(0, split);
                    string child = folder.Substring(split + 1);
                    AssetDatabase.CreateFolder(parent, child);
                }
            }
        }

        private static void ConfigureAllProvidedSprites()
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();

            foreach (string path in PixelArtTextures)
            {
                ConfigureTexture(path, FilterMode.Point, factory);
            }

            foreach (string path in SmoothUiTextures)
            {
                ConfigureTexture(path, FilterMode.Bilinear, factory);
            }

            // Unify slot-symbol4.png (Triple BAR) into a single 96x96 cell sprite
            // so all four symbols share uniform 96x96 dimensions like the reference GIF.
            ConfigureUnifiedTripleBarSlice(factory);

            // Configure 9-slice borders on resizable UI boxes/popups.
            ConfigureSingleSpriteBorder("Assets/ProvidedAssets/popup.png", new Vector4(48f, 48f, 48f, 48f), factory);
            ConfigureSingleSpriteBorder("Assets/ProvidedAssets/slot_machine_Middle_box.png", new Vector4(28f, 28f, 28f, 28f), factory);
        }

        private static void ConfigureTexture(string assetPath, FilterMode filterMode, SpriteDataProviderFactories factory)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing TextureImporter at '{assetPath}'.");
            }

            bool dirty = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                dirty = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (importer.filterMode != filterMode)
            {
                importer.filterMode = filterMode;
                dirty = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                // Preserve crisp pixel art and clean UI gradients across desktop and WebGL.
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }

            var texSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(texSettings);
            if (!Mathf.Approximately(texSettings.spritePixelsPerUnit, 100f))
            {
                texSettings.spritePixelsPerUnit = 100f;
                importer.SetTextureSettings(texSettings);
                dirty = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }

            if (CenterSpritePivots(assetPath, factory))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static bool CenterSpritePivots(string assetPath, SpriteDataProviderFactories factory)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                return false;
            }

            dataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] rects = dataProvider.GetSpriteRects();
            if (rects == null || rects.Length == 0)
            {
                return false;
            }

            bool modified = false;
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].alignment != SpriteAlignment.Custom || rects[i].pivot != new Vector2(0.5f, 0.5f))
                {
                    rects[i].alignment = SpriteAlignment.Custom;
                    rects[i].pivot = new Vector2(0.5f, 0.5f);
                    modified = true;
                }
            }

            if (modified)
            {
                dataProvider.SetSpriteRects(rects);
                dataProvider.Apply();
            }

            return modified;
        }

        private static void ConfigureUnifiedTripleBarSlice(SpriteDataProviderFactories factory)
        {
            const string path = "Assets/ProvidedAssets/slot-symbol4.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing TextureImporter at '{path}'.");
            }

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] current = dataProvider.GetSpriteRects();

            var targetRect = new Rect(0f, 0f, 96f, 96f);
            bool alreadyUnified = current != null
                && current.Length == 1
                && current[0].rect == targetRect
                && current[0].alignment == SpriteAlignment.Custom
                && current[0].pivot == new Vector2(0.5f, 0.5f);

            if (alreadyUnified)
            {
                return;
            }

            GUID spriteGuid = (current != null && current.Length > 0) ? current[0].spriteID : GUID.Generate();
            var unified = new[]
            {
                new SpriteRect
                {
                    name = "slot-symbol4_0",
                    rect = targetRect,
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = spriteGuid
                }
            };

            dataProvider.SetSpriteRects(unified);
            dataProvider.Apply();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        private static void ConfigureSingleSpriteBorder(string assetPath, Vector4 border, SpriteDataProviderFactories factory)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing TextureImporter at '{assetPath}'.");
            }

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            SpriteRect[] rects = dataProvider.GetSpriteRects();
            if (rects == null || rects.Length == 0)
            {
                return;
            }

            bool modified = false;
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].border != border)
                {
                    rects[i].border = border;
                    modified = true;
                }
            }

            if (modified)
            {
                dataProvider.SetSpriteRects(rects);
                dataProvider.Apply();
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void EnsureDefaultSlotConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(ConfigAssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotMachineConfig>();
                AssetDatabase.CreateAsset(config, ConfigAssetPath);
            }

            Sprite sevenSprite = LoadPrimarySprite("Assets/ProvidedAssets/slot-symbol1.png");
            Sprite cherrySprite = LoadPrimarySprite("Assets/ProvidedAssets/slot-symbol2.png");
            Sprite bellSprite = LoadPrimarySprite("Assets/ProvidedAssets/slot-symbol3.png");
            Sprite barSprite = LoadPrimarySprite("Assets/ProvidedAssets/slot-symbol4.png");

            var definitions = new[]
            {
                new SymbolDefinition(SymbolId.Seven, "7", sevenSprite, weight: 1, threeOfAKindMultiplier: 50),
                new SymbolDefinition(SymbolId.TripleBar, "BAR", barSprite, weight: 2, threeOfAKindMultiplier: 25),
                new SymbolDefinition(SymbolId.Bell, "Bell", bellSprite, weight: 3, threeOfAKindMultiplier: 15),
                new SymbolDefinition(SymbolId.Cherry, "Cherry", cherrySprite, weight: 4, threeOfAKindMultiplier: 10)
            };

            config.SetSymbolsForEditor(definitions);
            EditorUtility.SetDirty(config);
        }

        private static void ConfigureWebGlCompatibilityDefaults()
        {
            // Enable decompression fallback so WebGL builds work even on static file servers
            // without custom Content-Encoding headers.
            PlayerSettings.WebGL.decompressionFallback = true;
        }

        public static Sprite LoadPrimarySprite(string assetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sprite)
                {
                    return sprite;
                }
            }

            throw new InvalidOperationException($"No Sprite sub-asset found at '{assetPath}'.");
        }

        public static IReadOnlyList<Sprite> LoadAllSprites(string assetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var sprites = new List<Sprite>();
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite sprite)
                {
                    sprites.Add(sprite);
                }
            }

            sprites.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return sprites;
        }
    }
}
