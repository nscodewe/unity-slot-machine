using System;
using System.Collections.Generic;
using System.IO;
using SlotMachine.Core;
using SlotMachine.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SlotMachine.Editor
{
    /// <summary>
    /// Idempotent Editor automation utility that creates M2 prefabs and builds
    /// <c>Assets/Scenes/MainGame.unity</c> with responsive pixel-accurate layout
    /// and fully wired serialized references.
    /// </summary>
    public static class PrefabAndSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainGame.unity";
        public const string SymbolCellPrefabPath = "Assets/Prefabs/SymbolCell.prefab";
        public const string ReelColumnPrefabPath = "Assets/Prefabs/ReelColumn.prefab";
        public const string PaytableRowPrefabPath = "Assets/Prefabs/PaytableRow.prefab";

        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Source artwork geometry (816x624 cabinet canvas).
        private const float CabinetScale = 1.36f;
        private const float SourceOriginX = 451.0f;
        private const float SourceOriginY = 312.0f;
        private const float ReelCellPitch = 130f;

        private static readonly Color GoldAccentColor = new Color(1f, 0.824f, 0.298f, 1f);
        private static readonly Color LabelAccentColor = new Color(1f, 0.816f, 0.518f, 1f);
        private static readonly Color CreamTextColor = new Color(0.96f, 0.97f, 1f, 1f);
        private static readonly Color ModalDimColor = new Color(0.02f, 0.015f, 0.055f, 0.78f);

        private sealed class LoadedSprites
        {
            public Sprite Background;
            public Sprite CabinetFrame;
            public Sprite LeverUp;
            public Sprite LeverDown;
            public Sprite[] ReelGlassOverlays;
            public Sprite MiddleBox;
            public Sprite PopupBox;
            public Sprite[] CloseButtonStates;
            public Sprite[] RightArrowStates;
            public Sprite[] LeftArrowStates;
            public Sprite[] YesNoStates;
        }

        [MenuItem("SlotMachine/M2/Build Prefabs And Main Scene")]
        public static void BuildAll()
        {
            AssetSetupUtility.ConfigureAssetsAndConfig();
            EnsureTmpEssentialResources();

            TMP_FontAsset font = LoadDefaultTmpFont();
            SlotMachineConfig config = LoadSlotConfig();
            LoadedSprites sprites = LoadAllProvidedSprites();

            BuildSymbolCellPrefab();
            BuildReelColumnPrefab(sprites.ReelGlassOverlays[0]);
            BuildPaytableRowPrefab(font);
            AssetDatabase.SaveAssets();

            BuildMainScene(config, sprites, font);
            RegisterMainSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrefabAndSceneBuilder] M2 prefabs and MainGame.unity built and verified.");
        }

        /// <summary>
        /// Batchmode entry point for M2 prefab and scene generation.
        /// </summary>
        public static void RunBatchM2Build()
        {
            BuildAll();
        }

        /// <summary>
        /// Captures rendered Game View verification screenshots into ignored Logs/Screenshots/.
        /// </summary>
        public static void CaptureM2VerificationScreenshots()
        {
            BuildAll();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open '{ScenePath}'.");
            }

            Camera mainCam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            SlotMachineViewRoot root = UnityEngine.Object.FindAnyObjectByType<SlotMachineViewRoot>();
            if (mainCam == null || canvas == null || root == null)
            {
                throw new InvalidOperationException("MainGame scene is missing Camera, Canvas, or SlotMachineViewRoot.");
            }

            string outDir = Path.GetFullPath("Logs/Screenshots");
            Directory.CreateDirectory(outDir);

            RenderToPng(mainCam, canvas, 1920, 1080, Path.Combine(outDir, "M2_1920x1080.png"));
            RenderToPng(mainCam, canvas, 1366, 768, Path.Combine(outDir, "M2_1366x768.png"));
            RenderToPng(mainCam, canvas, 1280, 720, Path.Combine(outDir, "M2_1280x720.png"));
            RenderToPng(mainCam, canvas, 1024, 768, Path.Combine(outDir, "M2_1024x768.png"));

            root.PopupDialogView.ShowPaytable();
            RenderToPng(mainCam, canvas, 1920, 1080, Path.Combine(outDir, "M2_PaytableModal_1920x1080.png"));

            root.PopupDialogView.ShowConfirm(
                "REFILL VIRTUAL CREDITS",
                "Out of virtual credits! Add 500 free virtual credits to keep playing?");
            RenderToPng(mainCam, canvas, 1920, 1080, Path.Combine(outDir, "M2_ConfirmModal_1920x1080.png"));

            root.PopupDialogView.HideAll();
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[PrefabAndSceneBuilder] Captured M2 verification screenshots to '{outDir}'.");
        }

        private static void RenderToPng(Camera cam, Canvas canvas, int width, int height, string filePath)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousTarget = cam.targetTexture;
            RenderTexture previousActive = RenderTexture.active;

            try
            {
                cam.targetTexture = rt;
                cam.aspect = (float)width / height;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(canvas.GetComponent<RectTransform>());
                Canvas.ForceUpdateCanvases();
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();

                File.WriteAllBytes(filePath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = previousTarget;
                cam.ResetAspect();
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        private static void EnsureTmpEssentialResources()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) != null)
            {
                return;
            }

            PackageInfo uguiInfo = PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
            if (uguiInfo == null)
            {
                throw new InvalidOperationException("Unable to locate com.unity.ugui package for TMP Essential Resources.");
            }

            string pkgPath = Path.Combine(uguiInfo.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (!File.Exists(pkgPath))
            {
                throw new FileNotFoundException("TMP Essential Resources.unitypackage not found.", pkgPath);
            }

            UnityEditor.AssetPackage.Package.Import(pkgPath, false);
            AssetDatabase.Refresh();
            Debug.Log("[PrefabAndSceneBuilder] Imported TMP Essential Resources.");
        }

        private static TMP_FontAsset LoadDefaultTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath);
            if (font == null && TMP_Settings.defaultFontAsset != null)
            {
                font = TMP_Settings.defaultFontAsset;
            }

            if (font == null)
            {
                throw new InvalidOperationException($"Missing TMP font asset at '{TmpDefaultFontPath}'.");
            }

            return font;
        }

        private static SlotMachineConfig LoadSlotConfig()
        {
            SlotMachineConfig config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(AssetSetupUtility.ConfigAssetPath);
            if (config == null)
            {
                throw new InvalidOperationException($"Missing SlotMachineConfig at '{AssetSetupUtility.ConfigAssetPath}'.");
            }

            return config;
        }

        private static LoadedSprites LoadAllProvidedSprites()
        {
            IReadOnlyList<Sprite> glassSlices = AssetSetupUtility.LoadAllSprites("Assets/ProvidedAssets/slot-machine5.png");
            if (glassSlices.Count < 3)
            {
                throw new InvalidOperationException("Expected 3 glass overlay slices in slot-machine5.png.");
            }

            IReadOnlyList<Sprite> closeStates = AssetSetupUtility.LoadAllSprites("Assets/ProvidedAssets/slot_machine_buttons-02.png");
            IReadOnlyList<Sprite> rightStates = AssetSetupUtility.LoadAllSprites("Assets/ProvidedAssets/slot_machine_buttons-03.png");
            IReadOnlyList<Sprite> leftStates = AssetSetupUtility.LoadAllSprites("Assets/ProvidedAssets/slot_machine_buttons-04.png");
            IReadOnlyList<Sprite> yesNoStates = AssetSetupUtility.LoadAllSprites("Assets/ProvidedAssets/Yes_No_Btn.png");

            if (closeStates.Count < 4 || rightStates.Count < 4 || leftStates.Count < 4 || yesNoStates.Count < 6)
            {
                throw new InvalidOperationException("Provided button sprite sheets do not contain expected state slices.");
            }

            return new LoadedSprites
            {
                Background = AssetSetupUtility.LoadPrimarySprite("Assets/ProvidedAssets/bg_gradient.png"),
                CabinetFrame = AssetSetupUtility.LoadPrimarySprite("Assets/ProvidedAssets/slot-machine4.png"),
                LeverUp = AssetSetupUtility.LoadPrimarySprite("Assets/ProvidedAssets/slot-machine2.png"),
                LeverDown = AssetSetupUtility.LoadPrimarySprite("Assets/ProvidedAssets/slot-machine3.png"),
                ReelGlassOverlays = new[] { glassSlices[0], glassSlices[1], glassSlices[2] },
                MiddleBox = AssetSetupUtility.LoadPrimarySprite("Assets/ProvidedAssets/slot_machine_Middle_box.png"),
                PopupBox = AssetSetupUtility.LoadPrimarySprite("Assets/ProvidedAssets/popup.png"),
                CloseButtonStates = new[] { closeStates[0], closeStates[1], closeStates[2], closeStates[3] },
                RightArrowStates = new[] { rightStates[0], rightStates[1], rightStates[2], rightStates[3] },
                LeftArrowStates = new[] { leftStates[0], leftStates[1], leftStates[2], leftStates[3] },
                YesNoStates = new[]
                {
                    yesNoStates[0], yesNoStates[1], yesNoStates[2],
                    yesNoStates[3], yesNoStates[4], yesNoStates[5]
                }
            };
        }

        private static void BuildSymbolCellPrefab()
        {
            var root = new GameObject("SymbolCell", typeof(RectTransform), typeof(Image), typeof(SymbolCellView));
            RectTransform rt = root.GetComponent<RectTransform>();
            float cellSize = 96f * CabinetScale;
            rt.sizeDelta = new Vector2(cellSize, cellSize);

            Image img = root.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            SymbolCellView view = root.GetComponent<SymbolCellView>();
            var so = new SerializedObject(view);
            so.FindProperty("_iconImage").objectReferenceValue = img;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, SymbolCellPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildReelColumnPrefab(Sprite defaultGlassOverlay)
        {
            GameObject symbolCellAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SymbolCellPrefabPath);
            if (symbolCellAsset == null)
            {
                throw new InvalidOperationException($"Missing prefab at '{SymbolCellPrefabPath}'.");
            }

            var root = new GameObject("ReelColumn", typeof(RectTransform), typeof(ReelView));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(110f * CabinetScale, 212f * CabinetScale);

            // Shaded drum backing (slot-machine5) sits BEHIND the masked symbols, matching reference GIF.
            GameObject backing = CreateUiObject("ReelBacking", rootRt);
            StretchFill(backing.GetComponent<RectTransform>());
            Image backingImg = backing.AddComponent<Image>();
            backingImg.sprite = defaultGlassOverlay;
            backingImg.preserveAspect = false;
            backingImg.raycastTarget = false;

            // Masked viewport clipping scrolling symbols to the exact reel window.
            GameObject viewport = CreateUiObject("Viewport", rootRt);
            StretchFill(viewport.GetComponent<RectTransform>());
            RectMask2D mask = viewport.AddComponent<RectMask2D>();

            GameObject container = CreateUiObject("SymbolContainer", viewport.GetComponent<RectTransform>());
            RectTransform containerRt = container.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.5f, 0.5f);
            containerRt.anchorMax = new Vector2(0.5f, 0.5f);
            containerRt.pivot = new Vector2(0.5f, 0.5f);
            containerRt.sizeDelta = new Vector2(140f, ReelCellPitch * 5f);

            var cells = new List<SymbolCellView>(5);
            for (int i = 0; i < 5; i++)
            {
                var cellGo = (GameObject)PrefabUtility.InstantiatePrefab(symbolCellAsset, containerRt);
                var cell = cellGo.GetComponent<SymbolCellView>();
                cell.name = $"SymbolCell_{i}";
                RectTransform cellRt = cell.GetComponent<RectTransform>();
                // Index 2 is centered at y=0 (center payline); indices 0,1 sit below, 3,4 sit above.
                cellRt.anchoredPosition = new Vector2(0f, (i - 2) * ReelCellPitch);
                cells.Add(cell);
            }

            ReelView reelView = root.GetComponent<ReelView>();
            reelView.ConfigureReferences(mask, containerRt, backingImg, cells, ReelCellPitch);

            PrefabUtility.SaveAsPrefabAsset(root, ReelColumnPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildPaytableRowPrefab(TMP_FontAsset font)
        {
            var root = new GameObject("PaytableRow", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(PaytableRowView));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(920f, 84f);

            Image rowBg = root.GetComponent<Image>();
            rowBg.color = new Color(0.11f, 0.09f, 0.24f, 0.85f);
            rowBg.raycastTarget = false;

            LayoutElement rowLayout = root.GetComponent<LayoutElement>();
            rowLayout.preferredHeight = 84f;
            rowLayout.flexibleWidth = 1f;

            HorizontalLayoutGroup hlg = root.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 28, 8, 8);
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject iconObj = CreateUiObject("SymbolIcon", rootRt);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(68f, 68f);
            LayoutElement iconLe = iconObj.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 68f;
            iconLe.preferredHeight = 68f;
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text nameText = CreateTmpText("SymbolNameText", rootRt, font, "SYMBOL", 28f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.MidlineLeft);
            LayoutElement nameLe = nameText.gameObject.AddComponent<LayoutElement>();
            nameLe.preferredWidth = 220f;
            nameLe.preferredHeight = 60f;

            TMP_Text multText = CreateTmpText("MultiplierText", rootRt, font, "3x = 10x BET", 30f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.MidlineRight);
            LayoutElement multLe = multText.gameObject.AddComponent<LayoutElement>();
            multLe.flexibleWidth = 1f;
            multLe.preferredHeight = 60f;

            PaytableRowView rowView = root.GetComponent<PaytableRowView>();
            rowView.ConfigureReferences(iconImg, nameText, multText);

            PrefabUtility.SaveAsPrefabAsset(root, PaytableRowPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void BuildMainScene(
            SlotMachineConfig config,
            LoadedSprites sprites,
            TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.047f, 0.035f, 0.102f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // EventSystem using New Input System UI module
            var eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            // Primary Canvas (ScreenSpaceCamera enables batchmode RenderTexture verification + identical responsive scaling)
            var canvasObj = new GameObject("SlotMachineCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRt = canvasObj.GetComponent<RectTransform>();

            // Fullscreen gradient background preserving 16:9 aspect ratio
            GameObject bgObj = CreateUiObject("Background", canvasRt);
            StretchFill(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = sprites.Background;
            bgImg.raycastTarget = false;
            AspectRatioFitter bgFitter = bgObj.AddComponent<AspectRatioFitter>();
            bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 16f / 9f;

            // Safe play area centered so 1568x886 fits cleanly at 1920x1080, 1366x768, 1280x720, and 1024x768.
            GameObject safeArea = CreateUiObject("SafePlayArea", canvasRt);
            RectTransform safeRt = safeArea.GetComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.5f, 0.5f);
            safeRt.anchorMax = new Vector2(0.5f, 0.5f);
            safeRt.pivot = new Vector2(0.5f, 0.5f);
            safeRt.sizeDelta = new Vector2(1568f, 920f);

            SlotMachineViewRoot viewRoot = canvasObj.AddComponent<SlotMachineViewRoot>();
            RetroSoundBank soundBank = canvasObj.AddComponent<RetroSoundBank>();

            // Build Cabinet + Reels + Lever in the center
            ReelView[] reels = BuildCabinetSection(safeRt, config, sprites, font, out LeverView leverView, out Image paylineHighlight);

            // Build Left and Right HUD Columns
            SlotHudView hudView = BuildHudSection(safeRt, config, sprites, font, paylineHighlight);

            // Build Modal Popups (Paytable + Yes/No Confirm)
            PopupDialogView popupView = BuildPopupSection(canvasRt, config, sprites, font);

            viewRoot.ConfigureReferences(config, reels, leverView, hudView, popupView, soundBank);

            SlotMachineController controller = canvasObj.AddComponent<SlotMachineController>();
            controller.ConfigureReferences(viewRoot);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static ReelView[] BuildCabinetSection(
            RectTransform safeRt,
            SlotMachineConfig config,
            LoadedSprites sprites,
            TMP_FontAsset font,
            out LeverView leverView,
            out Image paylineHighlight)
        {
            GameObject reelColumnAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ReelColumnPrefabPath);
            if (reelColumnAsset == null)
            {
                throw new InvalidOperationException($"Missing prefab at '{ReelColumnPrefabPath}'.");
            }
            GameObject cabinetArea = CreateUiObject("CabinetArea", safeRt);
            RectTransform cabinetAreaRt = cabinetArea.GetComponent<RectTransform>();
            cabinetAreaRt.anchorMin = new Vector2(0.5f, 0.5f);
            cabinetAreaRt.anchorMax = new Vector2(0.5f, 0.5f);
            cabinetAreaRt.pivot = new Vector2(0.5f, 0.5f);
            cabinetAreaRt.anchoredPosition = new Vector2(7.5f, 0f);
            cabinetAreaRt.sizeDelta = new Vector2(630f * CabinetScale, 624f * CabinetScale);

            // Reels container sits behind the transparent-window CabinetFrame
            GameObject reelsGroup = CreateUiObject("Reels", cabinetAreaRt);
            StretchFill(reelsGroup.GetComponent<RectTransform>());

            float[] reelCenterXs = { 283f, 413f, 543f };
            const float reelCenterY = 273f;

            Sprite sevenSprite = GetSymbolSprite(config, SymbolId.Seven);
            Sprite barSprite = GetSymbolSprite(config, SymbolId.TripleBar);
            Sprite bellSprite = GetSymbolSprite(config, SymbolId.Bell);
            Sprite cherrySprite = GetSymbolSprite(config, SymbolId.Cherry);

            var reels = new ReelView[3];
            for (int i = 0; i < 3; i++)
            {
                var reelGo = (GameObject)PrefabUtility.InstantiatePrefab(reelColumnAsset, reelsGroup.transform);
                var reel = reelGo.GetComponent<ReelView>();
                reel.name = $"Reel_{i}";
                RectTransform reelRt = reel.GetComponent<RectTransform>();
                reelRt.anchoredPosition = SourceToCanvasPos(reelCenterXs[i], reelCenterY);
                reelRt.sizeDelta = new Vector2(110f * CabinetScale, 212f * CabinetScale);

                if (reel.GlassOverlay != null)
                {
                    reel.GlassOverlay.sprite = sprites.ReelGlassOverlays[i];
                }

                // Preview strip matching reference GIF rest pose (Seven / TripleBar / Bell)
                if (i == 0)
                {
                    reel.SetStaticPreviewSprites(sevenSprite, barSprite, bellSprite);
                }
                else if (i == 1)
                {
                    reel.SetStaticPreviewSprites(barSprite, bellSprite, cherrySprite);
                }
                else
                {
                    reel.SetStaticPreviewSprites(sevenSprite, barSprite, bellSprite);
                }

                reels[i] = reel;
            }

            // Center payline indicator framing the active middle row across all 3 windows
            GameObject paylineObj = CreateUiObject("PaylineIndicator", cabinetAreaRt);
            RectTransform paylineRt = paylineObj.GetComponent<RectTransform>();
            paylineRt.anchoredPosition = SourceToCanvasPos(413f, reelCenterY);
            paylineRt.sizeDelta = new Vector2(370f * CabinetScale, ReelCellPitch);
            paylineHighlight = paylineObj.AddComponent<Image>();
            paylineHighlight.color = new Color(1f, 0.84f, 0.25f, 0.08f);
            paylineHighlight.raycastTarget = false;

            // Crisp top & bottom gold guide lines on the center payline
            CreatePaylineLine("PaylineTopBar", paylineRt, +ReelCellPitch * 0.5f);
            CreatePaylineLine("PaylineBottomBar", paylineRt, -ReelCellPitch * 0.5f);

            // Foreground cabinet frame with transparent reel cutouts
            GameObject frameObj = CreateUiObject("CabinetFrame", cabinetAreaRt);
            RectTransform frameRt = frameObj.GetComponent<RectTransform>();
            frameRt.anchoredPosition = SourceToCanvasPos(444.5f, 312f);
            frameRt.sizeDelta = new Vector2(617f * CabinetScale, 624f * CabinetScale);
            Image frameImg = frameObj.AddComponent<Image>();
            frameImg.sprite = sprites.CabinetFrame;
            frameImg.preserveAspect = true;
            frameImg.raycastTarget = false;

            // Plaque label inside the cabinet's built-in lower metallic bezel
            TMP_Text plaqueText = CreateTmpText(
                "CabinetPlaqueText",
                frameRt,
                font,
                "CENTER PAYLINE  \u2022  MATCH 3 SYMBOLS TO WIN",
                17f,
                FontStyles.Bold,
                new Color(0.95f, 0.96f, 1f, 0.92f),
                TextAlignmentOptions.Center);
            RectTransform plaqueRt = plaqueText.GetComponent<RectTransform>();
            plaqueRt.anchoredPosition = new Vector2(-31.5f * CabinetScale, -276f * CabinetScale);
            plaqueRt.sizeDelta = new Vector2(335f * CabinetScale, 44f * CabinetScale);

            // Pull lever mounted on the right side of the cabinet
            GameObject leverObj = CreateUiObject("LeverButton", cabinetAreaRt);
            RectTransform leverRt = leverObj.GetComponent<RectTransform>();
            Vector2 upPos = SourceToCanvasPos(719f, 193f);
            Vector2 upSize = new Vector2(94f * CabinetScale, 272f * CabinetScale);
            Vector2 downPos = SourceToCanvasPos(719f, 30.5f);
            Vector2 downSize = new Vector2(94f * CabinetScale, 61f * CabinetScale);

            leverRt.anchoredPosition = upPos;
            leverRt.sizeDelta = upSize;
            Image leverImg = leverObj.AddComponent<Image>();
            leverImg.sprite = sprites.LeverUp;
            leverImg.preserveAspect = true;

            Button leverBtn = leverObj.AddComponent<Button>();
            leverBtn.targetGraphic = leverImg;
            leverBtn.transition = Selectable.Transition.ColorTint;

            leverView = leverObj.AddComponent<LeverView>();
            leverView.ConfigureReferences(leverImg, leverBtn, sprites.LeverUp, sprites.LeverDown, upPos, upSize, downPos, downSize);

            return reels;
        }

        private static SlotHudView BuildHudSection(
            RectTransform safeRt,
            SlotMachineConfig config,
            LoadedSprites sprites,
            TMP_FontAsset font,
            Image paylineHighlight)
        {
            GameObject hudObj = CreateUiObject("HUD", safeRt);
            StretchFill(hudObj.GetComponent<RectTransform>());
            SlotHudView hudView = hudObj.AddComponent<SlotHudView>();

            // Left column: Credits, Bet, Last Win, Status (x = -616, width = 320)
            GameObject leftCol = CreateUiObject("LeftHUD", hudObj.GetComponent<RectTransform>());
            RectTransform leftRt = leftCol.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0.5f, 0.5f);
            leftRt.anchorMax = new Vector2(0.5f, 0.5f);
            leftRt.anchoredPosition = new Vector2(-616f, 0f);
            leftRt.sizeDelta = new Vector2(320f, 660f);

            VerticalLayoutGroup leftVlg = leftCol.AddComponent<VerticalLayoutGroup>();
            leftVlg.spacing = 20f;
            leftVlg.childAlignment = TextAnchor.MiddleCenter;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandWidth = true;
            leftVlg.childForceExpandHeight = false;

            TMP_Text creditsValue = CreateReadoutCard("CreditsPanel", leftRt, sprites.MiddleBox, font, "VIRTUAL CREDITS", config.StartingCredits.ToString("N0"), 138f, 38f, CreamTextColor);

            // Bet Panel with < and > arrow buttons
            GameObject betCard = CreatePanelCard("BetPanel", leftRt, sprites.MiddleBox, 166f);
            RectTransform betCardRt = betCard.GetComponent<RectTransform>();
            TMP_Text betLabel = CreateTmpText("Title", betCardRt, font, "CURRENT BET", 15f, FontStyles.Bold, LabelAccentColor, TextAlignmentOptions.Center);
            RectTransform betLabelRt = betLabel.GetComponent<RectTransform>();
            betLabelRt.anchoredPosition = new Vector2(0f, 38f);
            betLabelRt.sizeDelta = new Vector2(260f, 26f);

            Button betDecBtn = CreateSpriteSwapButton("BetDecreaseButton", betCardRt, sprites.LeftArrowStates, new Vector2(-90f, -14f), new Vector2(58f, 58f));
            Button betIncBtn = CreateSpriteSwapButton("BetIncreaseButton", betCardRt, sprites.RightArrowStates, new Vector2(90f, -14f), new Vector2(58f, 58f));

            int defaultBet = config.BetSteps[config.DefaultBetIndex];
            TMP_Text betValue = CreateTmpText("Value", betCardRt, font, defaultBet.ToString("N0"), 36f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Center);
            RectTransform betValRt = betValue.GetComponent<RectTransform>();
            betValRt.anchoredPosition = new Vector2(0f, -14f);
            betValRt.sizeDelta = new Vector2(116f, 52f);

            TMP_Text winValue = CreateReadoutCard("LastWinPanel", leftRt, sprites.MiddleBox, font, "LAST WIN", "0", 138f, 38f, GoldAccentColor);
            TMP_Text statusText = CreateReadoutCard("StatusPanel", leftRt, sprites.MiddleBox, font, "STATUS", "READY TO SPIN", 138f, 20f, CreamTextColor);
            statusText.textWrappingMode = TextWrappingModes.Normal;

            // Right column: Spin, Paytable, Reset Credits, Mini Paytable Card (x = +624, width = 305)
            GameObject rightCol = CreateUiObject("RightHUD", hudObj.GetComponent<RectTransform>());
            RectTransform rightRt = rightCol.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(0.5f, 0.5f);
            rightRt.anchorMax = new Vector2(0.5f, 0.5f);
            rightRt.anchoredPosition = new Vector2(624f, 0f);
            rightRt.sizeDelta = new Vector2(305f, 680f);

            VerticalLayoutGroup rightVlg = rightCol.AddComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 12f;
            rightVlg.childAlignment = TextAnchor.MiddleCenter;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandWidth = true;
            rightVlg.childForceExpandHeight = false;

            Button spinButton = CreateBoxButton("SpinButton", rightRt, sprites.MiddleBox, font, "SPIN", "SPACE OR LEVER", 112f, 35f, GoldAccentColor);
            Button paytableButton = CreateBoxButton("PaytableButton", rightRt, sprites.MiddleBox, font, "PAYTABLE", null, 76f, 23f, CreamTextColor);
            Button resetButton = CreateBoxButton("ResetCreditsButton", rightRt, sprites.MiddleBox, font, "RESET CREDITS", null, 76f, 21f, CreamTextColor);

            GameObject utilRow = CreateUiObject("UtilityRow", rightRt);
            LayoutElement utilLe = utilRow.AddComponent<LayoutElement>();
            utilLe.preferredHeight = 64f;
            HorizontalLayoutGroup utilHlg = utilRow.AddComponent<HorizontalLayoutGroup>();
            utilHlg.spacing = 10f;
            utilHlg.childControlWidth = true;
            utilHlg.childControlHeight = true;
            utilHlg.childForceExpandWidth = true;
            utilHlg.childForceExpandHeight = true;

            Button autoSpinButton = CreateBoxButton("AutoSpinButton", utilRow.GetComponent<RectTransform>(), sprites.PopupBox, font, "AUTO: OFF", null, 64f, 16f, CreamTextColor, 130f);
            TMP_Text autoSpinLabel = autoSpinButton.GetComponentInChildren<TMP_Text>();
            Button muteButton = CreateBoxButton("MuteButton", utilRow.GetComponent<RectTransform>(), sprites.PopupBox, font, "SOUND: ON", null, 64f, 16f, CreamTextColor, 130f);
            TMP_Text muteLabel = muteButton.GetComponentInChildren<TMP_Text>();

            BuildMiniPaytableCard(rightRt, config, sprites.PopupBox, font);

            hudView.ConfigureReferences(
                creditsValue,
                betValue,
                winValue,
                statusText,
                paylineHighlight,
                spinButton,
                betDecBtn,
                betIncBtn,
                paytableButton,
                resetButton,
                autoSpinButton,
                autoSpinLabel,
                muteButton,
                muteLabel);

            return hudView;
        }

        private static void BuildMiniPaytableCard(
            RectTransform parent,
            SlotMachineConfig config,
            Sprite popupSprite,
            TMP_FontAsset font)
        {
            GameObject card = CreateUiObject("QuickPaytableCard", parent);
            LayoutElement le = card.AddComponent<LayoutElement>();
            le.preferredHeight = 326f;
            Image cardBg = card.AddComponent<Image>();
            cardBg.sprite = popupSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.raycastTarget = false;

            VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 24, 24);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            TMP_Text header = CreateTmpText("Header", card.GetComponent<RectTransform>(), font, "3-MATCH PAYOUTS", 18f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            LayoutElement headerLe = header.gameObject.AddComponent<LayoutElement>();
            headerLe.preferredHeight = 30f;

            for (int i = 0; i < config.Symbols.Count; i++)
            {
                SymbolDefinition def = config.Symbols[i];
                GameObject row = CreateUiObject($"MiniRow_{def.Id}", card.GetComponent<RectTransform>());
                LayoutElement rowLe = row.AddComponent<LayoutElement>();
                rowLe.preferredHeight = 52f;

                Image rowBg = row.AddComponent<Image>();
                rowBg.color = new Color(0.08f, 0.06f, 0.2f, 0.65f);
                rowBg.raycastTarget = false;

                HorizontalLayoutGroup rowHlg = row.AddComponent<HorizontalLayoutGroup>();
                rowHlg.padding = new RectOffset(14, 16, 6, 6);
                rowHlg.spacing = 12f;
                rowHlg.childAlignment = TextAnchor.MiddleLeft;
                rowHlg.childControlWidth = true;
                rowHlg.childControlHeight = true;
                rowHlg.childForceExpandWidth = false;

                GameObject iconObj = CreateUiObject("Icon", row.GetComponent<RectTransform>());
                LayoutElement iconLe = iconObj.AddComponent<LayoutElement>();
                iconLe.preferredWidth = 46f;
                iconLe.preferredHeight = 46f;
                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.sprite = def.Sprite;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                TMP_Text nameTxt = CreateTmpText("Name", row.GetComponent<RectTransform>(), font, def.DisplayName, 21f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.MidlineLeft);
                LayoutElement nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
                nameLe.preferredWidth = 86f;
                nameLe.preferredHeight = 46f;

                TMP_Text multTxt = CreateTmpText("Mult", row.GetComponent<RectTransform>(), font, $"{def.ThreeOfAKindMultiplier}x", 24f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.MidlineRight);
                LayoutElement multLe = multTxt.gameObject.AddComponent<LayoutElement>();
                multLe.flexibleWidth = 1f;
                multLe.preferredHeight = 46f;
            }
        }

        private static PopupDialogView BuildPopupSection(
            RectTransform canvasRt,
            SlotMachineConfig config,
            LoadedSprites sprites,
            TMP_FontAsset font)
        {
            GameObject paytableRowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PaytableRowPrefabPath);
            if (paytableRowAsset == null)
            {
                throw new InvalidOperationException($"Missing prefab at '{PaytableRowPrefabPath}'.");
            }
            GameObject modalBackdrop = CreateUiObject("ModalBackdrop", canvasRt);
            StretchFill(modalBackdrop.GetComponent<RectTransform>());
            Image backdropImg = modalBackdrop.AddComponent<Image>();
            backdropImg.color = ModalDimColor;
            backdropImg.raycastTarget = true;

            PopupDialogView popupView = canvasRt.gameObject.AddComponent<PopupDialogView>();

            // 1. Paytable Modal
            GameObject paytablePanel = CreateUiObject("PaytablePanel", modalBackdrop.GetComponent<RectTransform>());
            RectTransform paytableRt = paytablePanel.GetComponent<RectTransform>();
            paytableRt.anchorMin = new Vector2(0.5f, 0.5f);
            paytableRt.anchorMax = new Vector2(0.5f, 0.5f);
            paytableRt.sizeDelta = new Vector2(1060f, 680f);
            Image paytableBg = paytablePanel.AddComponent<Image>();
            paytableBg.sprite = sprites.PopupBox;
            paytableBg.type = Image.Type.Sliced;

            TMP_Text ptTitle = CreateTmpText("Title", paytableRt, font, "PAYTABLE & RULES", 36f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            RectTransform ptTitleRt = ptTitle.GetComponent<RectTransform>();
            ptTitleRt.anchoredPosition = new Vector2(0f, 275f);
            ptTitleRt.sizeDelta = new Vector2(820f, 54f);

            Button closeBtn = CreateSpriteSwapButton("CloseButton", paytableRt, sprites.CloseButtonStates, new Vector2(468f, 278f), new Vector2(68f, 68f));

            GameObject rowsHolder = CreateUiObject("PaytableRows", paytableRt);
            RectTransform rowsRt = rowsHolder.GetComponent<RectTransform>();
            rowsRt.anchoredPosition = new Vector2(0f, 18f);
            rowsRt.sizeDelta = new Vector2(920f, 400f);
            VerticalLayoutGroup rowsVlg = rowsHolder.AddComponent<VerticalLayoutGroup>();
            rowsVlg.spacing = 14f;
            rowsVlg.childAlignment = TextAnchor.MiddleCenter;
            rowsVlg.childControlWidth = true;
            rowsVlg.childControlHeight = false;
            rowsVlg.childForceExpandWidth = true;
            rowsVlg.childForceExpandHeight = false;

            for (int i = 0; i < config.Symbols.Count; i++)
            {
                SymbolDefinition def = config.Symbols[i];
                var rowGo = (GameObject)PrefabUtility.InstantiatePrefab(paytableRowAsset, rowsRt);
                var row = rowGo.GetComponent<PaytableRowView>();
                row.name = $"PaytableRow_{def.Id}";
                row.Bind(def.Sprite, def.DisplayName, def.ThreeOfAKindMultiplier);
            }

            TMP_Text rulesFooter = CreateTmpText(
                "RulesFooter",
                paytableRt,
                font,
                "Virtual credits only. Win when all 3 reels land on the same symbol along the center payline.",
                21f,
                FontStyles.Normal,
                LabelAccentColor,
                TextAlignmentOptions.Center);
            rulesFooter.textWrappingMode = TextWrappingModes.Normal;
            RectTransform footerRt = rulesFooter.GetComponent<RectTransform>();
            footerRt.anchoredPosition = new Vector2(0f, -264f);
            footerRt.sizeDelta = new Vector2(900f, 66f);

            // 2. Yes/No Confirm Modal
            GameObject confirmPanel = CreateUiObject("ConfirmPanel", modalBackdrop.GetComponent<RectTransform>());
            RectTransform confirmRt = confirmPanel.GetComponent<RectTransform>();
            confirmRt.anchorMin = new Vector2(0.5f, 0.5f);
            confirmRt.anchorMax = new Vector2(0.5f, 0.5f);
            confirmRt.sizeDelta = new Vector2(840f, 440f);
            Image confirmBg = confirmPanel.AddComponent<Image>();
            confirmBg.sprite = sprites.PopupBox;
            confirmBg.type = Image.Type.Sliced;

            TMP_Text confirmTitle = CreateTmpText("ConfirmTitle", confirmRt, font, "CONFIRM ACTION", 34f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            RectTransform cTitleRt = confirmTitle.GetComponent<RectTransform>();
            cTitleRt.anchoredPosition = new Vector2(0f, 140f);
            cTitleRt.sizeDelta = new Vector2(740f, 54f);

            TMP_Text confirmMsg = CreateTmpText("ConfirmMessage", confirmRt, font, "Reset virtual credits to 1,000?", 26f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Center);
            confirmMsg.textWrappingMode = TextWrappingModes.Normal;
            RectTransform cMsgRt = confirmMsg.GetComponent<RectTransform>();
            cMsgRt.anchoredPosition = new Vector2(0f, 30f);
            cMsgRt.sizeDelta = new Vector2(720f, 130f);

            Button yesBtn = CreateSpriteSwapButton(
                "YesButton",
                confirmRt,
                new[] { sprites.YesNoStates[0], sprites.YesNoStates[2], sprites.YesNoStates[4], sprites.YesNoStates[0] },
                new Vector2(-155f, -120f),
                new Vector2(248f, 96f));

            Button noBtn = CreateSpriteSwapButton(
                "NoButton",
                confirmRt,
                new[] { sprites.YesNoStates[1], sprites.YesNoStates[3], sprites.YesNoStates[5], sprites.YesNoStates[1] },
                new Vector2(155f, -120f),
                new Vector2(248f, 96f));

            popupView.ConfigureReferences(
                modalBackdrop,
                paytablePanel,
                confirmPanel,
                rowsRt,
                closeBtn,
                confirmTitle,
                confirmMsg,
                yesBtn,
                noBtn);

            return popupView;
        }

        private static void RegisterMainSceneInBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static Vector2 SourceToCanvasPos(float sourceCenterX, float sourceCenterY)
        {
            return new Vector2(
                (sourceCenterX - SourceOriginX) * CabinetScale,
                (sourceCenterY - SourceOriginY) * CabinetScale);
        }

        private static void CreatePaylineLine(string name, RectTransform parent, float yOffset)
        {
            GameObject lineObj = CreateUiObject(name, parent);
            RectTransform lineRt = lineObj.GetComponent<RectTransform>();
            lineRt.anchoredPosition = new Vector2(0f, yOffset);
            lineRt.sizeDelta = new Vector2(parent.sizeDelta.x, 4f);
            Image lineImg = lineObj.AddComponent<Image>();
            lineImg.color = new Color(1f, 0.824f, 0.298f, 0.85f);
            lineImg.raycastTarget = false;
        }

        private static GameObject CreatePanelCard(string name, RectTransform parent, Sprite boxSprite, float height)
        {
            GameObject panel = CreateUiObject(name, parent);
            LayoutElement le = panel.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            Image img = panel.AddComponent<Image>();
            img.sprite = boxSprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return panel;
        }

        private static TMP_Text CreateReadoutCard(
            string name,
            RectTransform parent,
            Sprite boxSprite,
            TMP_FontAsset font,
            string title,
            string initialValue,
            float height,
            float valueFontSize,
            Color valueColor)
        {
            GameObject card = CreatePanelCard(name, parent, boxSprite, height);
            RectTransform cardRt = card.GetComponent<RectTransform>();

            TMP_Text label = CreateTmpText("Title", cardRt, font, title, 15f, FontStyles.Bold, LabelAccentColor, TextAlignmentOptions.Center);
            RectTransform labelRt = label.GetComponent<RectTransform>();
            labelRt.anchoredPosition = new Vector2(0f, height * 0.19f);
            labelRt.sizeDelta = new Vector2(260f, 24f);

            TMP_Text value = CreateTmpText("Value", cardRt, font, initialValue, valueFontSize, FontStyles.Bold, valueColor, TextAlignmentOptions.Center);
            RectTransform valRt = value.GetComponent<RectTransform>();
            valRt.anchoredPosition = new Vector2(0f, -height * 0.12f);
            valRt.sizeDelta = new Vector2(256f, height * 0.44f);

            return value;
        }

        private static Button CreateBoxButton(
            string name,
            RectTransform parent,
            Sprite boxSprite,
            TMP_FontAsset font,
            string label,
            string subtitle,
            float height,
            float fontSize,
            Color labelColor,
            float textWidth = 255f)
        {
            GameObject btnObj = CreateUiObject(name, parent);
            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = boxSprite;
            img.type = Image.Type.Sliced;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.94f, 0.80f, 1f);
            colors.pressedColor = new Color(0.75f, 0.72f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.62f, 0.7f);
            btn.colors = colors;

            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            TMP_Text text = CreateTmpText("Label", btnRt, font, label, fontSize, FontStyles.Bold, labelColor, TextAlignmentOptions.Center);
            RectTransform textRt = text.GetComponent<RectTransform>();
            textRt.anchoredPosition = string.IsNullOrEmpty(subtitle) ? Vector2.zero : new Vector2(0f, 12f);
            textRt.sizeDelta = new Vector2(textWidth, 48f);

            if (!string.IsNullOrEmpty(subtitle))
            {
                TMP_Text sub = CreateTmpText("Subtitle", btnRt, font, subtitle, 12.5f, FontStyles.Bold, LabelAccentColor, TextAlignmentOptions.Center);
                RectTransform subRt = sub.GetComponent<RectTransform>();
                subRt.anchoredPosition = new Vector2(0f, -22f);
                subRt.sizeDelta = new Vector2(textWidth, 22f);
            }

            return btn;
        }

        private static Button CreateSpriteSwapButton(
            string name,
            RectTransform parent,
            Sprite[] states,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject btnObj = CreateUiObject(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = states[0];
            img.preserveAspect = true;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = states[1],
                pressedSprite = states[2],
                selectedSprite = states[1],
                disabledSprite = states[3]
            };

            return btn;
        }

        private static TMP_Text CreateTmpText(
            string name,
            RectTransform parent,
            TMP_FontAsset font,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            GameObject obj = CreateUiObject(name, parent);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static Sprite GetSymbolSprite(SlotMachineConfig config, SymbolId id)
        {
            return config.TryGetSymbolDefinition(id, out SymbolDefinition def) ? def.Sprite : null;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
