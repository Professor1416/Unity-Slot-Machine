using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;
using UnitySlotMachine.Reels;
using UnitySlotMachine.UI;

namespace UnitySlotMachine.Editor
{
    /// <summary>
    /// Idempotent Unity Editor automation that configures company sprites, slices button sheets,
    /// creates/updates SymbolDataSO and SlotConfigSO assets, builds SlotReel.prefab,
    /// constructs the playable MainGame.unity scene, wires all component references,
    /// and registers MainGame.unity in Build Settings.
    /// </summary>
    public static class SlotMachineProjectBuilder
    {
        private const string ScriptableObjectsFolder = "Assets/ScriptableObjects";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string ScenesFolder = "Assets/Scenes";
        private const string ReelPrefabPath = "Assets/Prefabs/SlotReel.prefab";
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";
        private const string SlotConfigPath = "Assets/ScriptableObjects/SlotConfig.asset";
        private const string TmpFallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly string[] RequiredArtPaths =
        {
            "Assets/Art/Backgrounds/bg_gradient.png",
            "Assets/Art/Machine/slot-machine1.png",
            "Assets/Art/Machine/slot-machine2.png",
            "Assets/Art/Machine/slot-machine3.png",
            "Assets/Art/Machine/slot-machine4.png",
            "Assets/Art/Machine/slot-machine5.png",
            "Assets/Art/Symbols/slot-symbol1.png",
            "Assets/Art/Symbols/slot-symbol2.png",
            "Assets/Art/Symbols/slot-symbol3.png",
            "Assets/Art/Symbols/slot-symbol4.png",
            "Assets/Art/Buttons/slot_machine_buttons-02.png",
            "Assets/Art/Buttons/slot_machine_buttons-03.png",
            "Assets/Art/Buttons/slot_machine_buttons-04.png",
            "Assets/Art/Buttons/Yes_No_Btn.png",
            "Assets/Art/UI/slot_machine_Middle_box.png",
            "Assets/Art/UI/popup.png"
        };

        [MenuItem("Tools/Unity Slot Machine/Build Complete Project")]
        public static void BuildCompleteProject()
        {
            BuildCompleteProjectWithResult();
        }

        /// <summary>
        /// Runs the idempotent project build pipeline and returns true when all assets,
        /// ScriptableObjects, SlotReel.prefab, MainGame.unity, and Build Settings succeed.
        /// </summary>
        public static bool BuildCompleteProjectWithResult()
        {
            try
            {
                if (!VerifyRequiredAssetsExist(out string missingReport))
                {
                    Debug.LogError($"[SlotMachineProjectBuilder] Missing required artwork:\n{missingReport}");
                    return false;
                }

                EnsureFolder(ScriptableObjectsFolder);
                EnsureFolder(PrefabsFolder);
                EnsureFolder(ScenesFolder);

                ConfigureAllArtAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

                List<SymbolDataSO> symbols = CreateOrUpdateSymbolAssets();
                SlotConfigSO slotConfig = CreateOrUpdateSlotConfig(symbols);

                if (!slotConfig.Validate(out string validationError, requireSprites: true))
                {
                    Debug.LogError($"[SlotMachineProjectBuilder] SlotConfig validation failed: {validationError}");
                    return false;
                }

                TMP_FontAsset fontAsset = ResolveTmpFont();
                if (fontAsset == null)
                {
                    Debug.LogWarning("[SlotMachineProjectBuilder] TextMeshPro default font not found. Import via Window > TextMeshPro > Import TMP Essential Resources and re-run Build Complete Project if text is blank.");
                }

                SlotReel reelPrefab = CreateOrUpdateReelPrefab(symbols[0].Sprite);
                if (reelPrefab == null)
                {
                    Debug.LogError("[SlotMachineProjectBuilder] Failed to create SlotReel.prefab.");
                    return false;
                }

                if (!BuildOrUpdateMainGameScene(slotConfig, reelPrefab, fontAsset))
                {
                    Debug.LogError("[SlotMachineProjectBuilder] Failed to validate or save MainGame.unity.");
                    return false;
                }

                EnsureBuildSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[SlotMachineProjectBuilder] Complete playable MainGame scene, SlotReel.prefab, and assets built successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SlotMachineProjectBuilder] Build failed: {ex}");
                return false;
            }
        }

        /// <summary>Checks that all required artwork files exist on disk.</summary>
        public static bool VerifyRequiredAssetsExist(out string missingReport)
        {
            return VerifyRequiredAssetsExist(RequiredArtPaths, out missingReport);
        }

        /// <summary>Checks that all provided asset paths exist on disk.</summary>
        public static bool VerifyRequiredAssetsExist(IEnumerable<string> requiredPaths, out string missingReport)
        {
            if (requiredPaths == null)
            {
                missingReport = "Required asset path list is null.";
                return false;
            }

            var missing = new List<string>();
            foreach (string path in requiredPaths)
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    missing.Add(path ?? "<null>");
                }
            }

            missingReport = string.Join("\n", missing);
            return missing.Count == 0;
        }

        private static void ConfigureAllArtAssets()
        {
            // Pixel-art symbols (96x96)
            ConfigureSingleSprite("Assets/Art/Symbols/slot-symbol1.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 256, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Symbols/slot-symbol2.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 256, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Symbols/slot-symbol3.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 256, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Symbols/slot-symbol4.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 256, Vector4.zero);

            // Pixel-art machine layers (816x624)
            ConfigureSingleSprite("Assets/Art/Machine/slot-machine1.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 1024, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Machine/slot-machine2.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 1024, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Machine/slot-machine3.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 1024, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Machine/slot-machine4.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 1024, Vector4.zero);
            ConfigureSingleSprite("Assets/Art/Machine/slot-machine5.png", true, FilterMode.Point, TextureImporterCompression.Uncompressed, 1024, Vector4.zero);

            // Background gradient (1920x1080 opaque RGB)
            ConfigureSingleSprite("Assets/Art/Backgrounds/bg_gradient.png", false, FilterMode.Bilinear, TextureImporterCompression.Compressed, 2048, Vector4.zero);

            // 9-sliced UI chrome (Left, Bottom, Right, Top)
            ConfigureSingleSprite("Assets/Art/UI/slot_machine_Middle_box.png", true, FilterMode.Bilinear, TextureImporterCompression.Compressed, 1024, new Vector4(80f, 65f, 80f, 65f));
            ConfigureSingleSprite("Assets/Art/UI/popup.png", true, FilterMode.Bilinear, TextureImporterCompression.Compressed, 2048, new Vector4(130f, 120f, 130f, 120f));

            // 256x1024 vertical 4-state button sprite sheets (Unity rect y=0 is at bottom)
            ConfigureVerticalFourStateButtonSheet("Assets/Art/Buttons/slot_machine_buttons-02.png", "CloseBtn");
            ConfigureVerticalFourStateButtonSheet("Assets/Art/Buttons/slot_machine_buttons-03.png", "RightArrowBtn");
            ConfigureVerticalFourStateButtonSheet("Assets/Art/Buttons/slot_machine_buttons-04.png", "LeftArrowBtn");

            // 990x690 2x3 YES/NO button sprite sheet
            ConfigureYesNoButtonSheet("Assets/Art/Buttons/Yes_No_Btn.png");
        }

        private static void ConfigureSingleSprite(
            string assetPath,
            bool alphaIsTransparency,
            FilterMode filterMode,
            TextureImporterCompression compression,
            int maxSize,
            Vector4 spriteBorder)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotMachineProjectBuilder] Texture not found at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = alphaIsTransparency;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = filterMode;
            importer.textureCompression = compression;
            importer.maxTextureSize = maxSize;

            if (spriteBorder != Vector4.zero)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteBorder = spriteBorder;
                importer.SetTextureSettings(settings);
            }

            importer.SaveAndReimport();
        }

        private static void ConfigureVerticalFourStateButtonSheet(string assetPath, string prefix)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotMachineProjectBuilder] Button sheet not found at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 1024;

            var slices = new[]
            {
                CreateSliceMeta($"{prefix}_Normal",      new Rect(0f, 768f, 256f, 256f)),
                CreateSliceMeta($"{prefix}_Highlighted", new Rect(0f, 512f, 256f, 256f)),
                CreateSliceMeta($"{prefix}_Pressed",     new Rect(0f, 256f, 256f, 256f)),
                CreateSliceMeta($"{prefix}_Disabled",    new Rect(0f,   0f, 256f, 256f))
            };

#pragma warning disable CS0618
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }

        private static void ConfigureYesNoButtonSheet(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotMachineProjectBuilder] Button sheet not found at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 1024;

            var slices = new[]
            {
                CreateSliceMeta("YesBtn_Normal",      new Rect(  0f, 460f, 495f, 230f)),
                CreateSliceMeta("NoBtn_Normal",       new Rect(495f, 460f, 495f, 230f)),
                CreateSliceMeta("YesBtn_Highlighted", new Rect(  0f, 230f, 495f, 230f)),
                CreateSliceMeta("NoBtn_Highlighted",  new Rect(495f, 230f, 495f, 230f)),
                CreateSliceMeta("YesBtn_Pressed",     new Rect(  0f,   0f, 495f, 230f)),
                CreateSliceMeta("NoBtn_Pressed",      new Rect(495f,   0f, 495f, 230f))
            };

#pragma warning disable CS0618
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }

        private static SpriteMetaData CreateSliceMeta(string sliceName, Rect rect)
        {
            return new SpriteMetaData
            {
                name = sliceName,
                rect = rect,
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }

        private static List<SymbolDataSO> CreateOrUpdateSymbolAssets()
        {
            var definitions = new[]
            {
                ("Symbol_Red7.asset",     "red_7",    "Red 7",    "Assets/Art/Symbols/slot-symbol1.png", 1, 10),
                ("Symbol_Bell.asset",     "bell",     "Bell",     "Assets/Art/Symbols/slot-symbol3.png", 2,  5),
                ("Symbol_BAR.asset",      "bar",      "BAR",      "Assets/Art/Symbols/slot-symbol4.png", 3,  3),
                ("Symbol_Cherries.asset", "cherries", "Cherries", "Assets/Art/Symbols/slot-symbol2.png", 4,  2)
            };

            var created = new List<SymbolDataSO>(definitions.Length);

            foreach (var (fileName, id, displayName, spritePath, weight, multiplier) in definitions)
            {
                string assetPath = $"{ScriptableObjectsFolder}/{fileName}";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

                SymbolDataSO symbol = AssetDatabase.LoadAssetAtPath<SymbolDataSO>(assetPath);
                if (symbol == null)
                {
                    symbol = ScriptableObject.CreateInstance<SymbolDataSO>();
                    AssetDatabase.CreateAsset(symbol, assetPath);
                }

                symbol.Configure(id, displayName, weight, multiplier, sprite);
                EditorUtility.SetDirty(symbol);
                created.Add(symbol);
            }

            return created;
        }

        private static SlotConfigSO CreateOrUpdateSlotConfig(List<SymbolDataSO> symbols)
        {
            SlotConfigSO config = AssetDatabase.LoadAssetAtPath<SlotConfigSO>(SlotConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotConfigSO>();
                AssetDatabase.CreateAsset(config, SlotConfigPath);
            }

            config.Configure(
                symbols,
                initialBalance: 1000,
                bets: new[] { 10, 25, 50, 100 },
                reels: SlotConfigSO.ExpectedReelCount,
                duration: 1.5f,
                stagger: 0.4f,
                startStagger: 0.12f);

            EditorUtility.SetDirty(config);
            return config;
        }

        private static SlotReel CreateOrUpdateReelPrefab(Sprite defaultSprite)
        {
            var root = new GameObject("SlotReel", typeof(RectTransform), typeof(RectMask2D), typeof(SlotReel));
            try
            {
                var rootRect = root.GetComponent<RectTransform>();
                rootRect.sizeDelta = new Vector2(108f, 210f);

                const float cellSpacing = 100f;
                string[] cellNames = { "Cell_Top", "Cell_Center", "Cell_Bottom" };
                float[] cellY = { cellSpacing, 0f, -cellSpacing };
                var cells = new Image[3];

                for (int i = 0; i < 3; i++)
                {
                    var cellGo = new GameObject(cellNames[i], typeof(RectTransform), typeof(Image));
                    cellGo.transform.SetParent(root.transform, false);

                    var cellRect = cellGo.GetComponent<RectTransform>();
                    cellRect.anchorMin = new Vector2(0.5f, 0.5f);
                    cellRect.anchorMax = new Vector2(0.5f, 0.5f);
                    cellRect.pivot = new Vector2(0.5f, 0.5f);
                    cellRect.sizeDelta = new Vector2(96f, 96f);
                    cellRect.anchoredPosition = new Vector2(0f, cellY[i]);

                    var img = cellGo.GetComponent<Image>();
                    img.sprite = defaultSprite;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    cells[i] = img;
                }

                SlotReel reelComp = root.GetComponent<SlotReel>();
                reelComp.Configure(0, cells, cellSpacing);
                EditorUtility.SetDirty(reelComp);

                GameObject savedAsset = PrefabUtility.SaveAsPrefabAsset(root, ReelPrefabPath);
                return savedAsset != null ? savedAsset.GetComponent<SlotReel>() : null;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static bool BuildOrUpdateMainGameScene(SlotConfigSO slotConfig, SlotReel reelPrefab, TMP_FontAsset fontAsset)
        {
            Scene scene = File.Exists(MainScenePath)
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Configure Main Camera
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.orthographic = true;
                mainCam.backgroundColor = new Color(0.043f, 0.027f, 0.102f, 1f);
            }

            // Ensure single GameManager (remove any accidental duplicates)
            GameManager[] existingManagers = UnityEngine.Object.FindObjectsOfType<GameManager>(true);
            GameManager gameManager = existingManagers.Length > 0 ? existingManagers[0] : null;
            for (int i = 1; i < existingManagers.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(existingManagers[i].gameObject);
            }

            if (gameManager == null)
            {
                var gmGo = new GameObject("GameManager");
                gameManager = gmGo.AddComponent<GameManager>();
            }

            var serializedGm = new SerializedObject(gameManager);
            serializedGm.FindProperty("slotConfig").objectReferenceValue = slotConfig;
            serializedGm.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gameManager);

            // Destroy all existing MainCanvas and EventSystem instances cleanly before rebuilding
            Canvas[] existingCanvases = UnityEngine.Object.FindObjectsOfType<Canvas>(true);
            for (int i = 0; i < existingCanvases.Length; i++)
            {
                if (existingCanvases[i].gameObject.name == "MainCanvas")
                {
                    UnityEngine.Object.DestroyImmediate(existingCanvases[i].gameObject);
                }
            }

            EventSystem[] existingEventSystems = UnityEngine.Object.FindObjectsOfType<EventSystem>(true);
            for (int i = 0; i < existingEventSystems.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(existingEventSystems[i].gameObject);
            }

            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // Load sprites
            Sprite bgSprite = LoadSingleSprite("Assets/Art/Backgrounds/bg_gradient.png");
            Sprite backingSprite = LoadSingleSprite("Assets/Art/Machine/slot-machine5.png");
            Sprite frameSprite = LoadSingleSprite("Assets/Art/Machine/slot-machine4.png");
            Sprite leverUpSprite = LoadSingleSprite("Assets/Art/Machine/slot-machine2.png");
            Sprite leverDownSprite = LoadSingleSprite("Assets/Art/Machine/slot-machine3.png");
            Sprite middleBoxSprite = LoadSingleSprite("Assets/Art/UI/slot_machine_Middle_box.png");
            Sprite popupSprite = LoadSingleSprite("Assets/Art/UI/popup.png");

            Dictionary<string, Sprite> rightArrowSprites = LoadSubSprites("Assets/Art/Buttons/slot_machine_buttons-03.png");
            Dictionary<string, Sprite> leftArrowSprites = LoadSubSprites("Assets/Art/Buttons/slot_machine_buttons-04.png");

            // MainCanvas (1920x1080 Screen Space - Overlay, Match 0.5)
            var canvasGo = new GameObject("MainCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIManager));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Background
            Image bgImg = CreateUiImage("Background", canvasGo.transform, bgSprite, Image.Type.Simple, false);
            StretchFull(bgImg.rectTransform);

            // 2. SafeAreaRoot
            var safeAreaGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(safeAreaGo.GetComponent<RectTransform>());

            // 3. MachineRig (816x624 native cabinet proportions, centered-left)
            var machineRigGo = new GameObject("MachineRig", typeof(RectTransform));
            machineRigGo.transform.SetParent(safeAreaGo.transform, false);
            var machineRect = machineRigGo.GetComponent<RectTransform>();
            machineRect.anchorMin = new Vector2(0.5f, 0.5f);
            machineRect.anchorMax = new Vector2(0.5f, 0.5f);
            machineRect.pivot = new Vector2(0.5f, 0.5f);
            machineRect.sizeDelta = new Vector2(816f, 624f);
            machineRect.anchoredPosition = new Vector2(-300f, 0f);
            machineRect.localScale = new Vector3(1.28f, 1.28f, 1f);

            // 3a. Reel Backing (behind symbols)
            Image reelBackingImg = CreateUiImage("ReelBacking", machineRigGo.transform, backingSprite, Image.Type.Simple, true);
            StretchFull(reelBackingImg.rectTransform);
            reelBackingImg.raycastTarget = false;

            // 3b. Three Reel Windows aligned to transparent openings in slot-machine4.png
            var reelsContainerGo = new GameObject("ReelsContainer", typeof(RectTransform));
            reelsContainerGo.transform.SetParent(machineRigGo.transform, false);
            StretchFull(reelsContainerGo.GetComponent<RectTransform>());

            // Measured pixel centers inside 816x624 converted to center-relative RectTransform coordinates
            Vector2[] reelPositions =
            {
                new Vector2(-125.5f, -38.5f),
                new Vector2(   4.5f, -38.5f),
                new Vector2( 134.5f, -38.5f)
            };

            var instantiatedReels = new SlotReel[SlotConfigSO.ExpectedReelCount];
            for (int i = 0; i < SlotConfigSO.ExpectedReelCount; i++)
            {
                GameObject reelGo = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab.gameObject, reelsContainerGo.transform);
                reelGo.name = $"SlotReel_{i}";
                var reelRect = reelGo.GetComponent<RectTransform>();
                reelRect.anchorMin = new Vector2(0.5f, 0.5f);
                reelRect.anchorMax = new Vector2(0.5f, 0.5f);
                reelRect.pivot = new Vector2(0.5f, 0.5f);
                reelRect.sizeDelta = new Vector2(108f, 210f);
                reelRect.anchoredPosition = reelPositions[i];

                SlotReel reel = reelGo.GetComponent<SlotReel>();
                var serializedReel = new SerializedObject(reel);
                serializedReel.FindProperty("reelIndex").intValue = i;
                serializedReel.ApplyModifiedPropertiesWithoutUndo();
                instantiatedReels[i] = reel;
            }

            // 3c. Center Payline Highlight Marker (between reel symbols and foreground bezel)
            var paylineGo = new GameObject("PaylineMarker", typeof(RectTransform), typeof(Image));
            paylineGo.transform.SetParent(machineRigGo.transform, false);
            var paylineRect = paylineGo.GetComponent<RectTransform>();
            paylineRect.anchorMin = new Vector2(0.5f, 0.5f);
            paylineRect.anchorMax = new Vector2(0.5f, 0.5f);
            paylineRect.sizeDelta = new Vector2(376f, 4f);
            paylineRect.anchoredPosition = new Vector2(4.5f, -38.5f);
            var paylineImg = paylineGo.GetComponent<Image>();
            paylineImg.color = new Color(1f, 0.82f, 0.25f, 0.6f);
            paylineImg.raycastTarget = false;

            // 3d. Lever Up (behind CabinetFrame)
            Image leverUpImg = CreateUiImage("LeverUp", machineRigGo.transform, leverUpSprite, Image.Type.Simple, true);
            StretchFull(leverUpImg.rectTransform);
            leverUpImg.raycastTarget = false;

            // 3e. Foreground Cabinet Bezel (above symbols & LeverUp)
            Image cabinetFrameImg = CreateUiImage("CabinetFrame", machineRigGo.transform, frameSprite, Image.Type.Simple, true);
            StretchFull(cabinetFrameImg.rectTransform);
            cabinetFrameImg.raycastTarget = false;

            // 3f. Lever Down (in front of CabinetFrame, inactive initially)
            Image leverDownImg = CreateUiImage("LeverDown", machineRigGo.transform, leverDownSprite, Image.Type.Simple, true);
            StretchFull(leverDownImg.rectTransform);
            leverDownImg.raycastTarget = false;
            leverDownImg.gameObject.SetActive(false);

            // 4. ControlPanel (Right HUD)
            var controlPanelGo = new GameObject("ControlPanel", typeof(RectTransform));
            controlPanelGo.transform.SetParent(safeAreaGo.transform, false);
            var cpRect = controlPanelGo.GetComponent<RectTransform>();
            cpRect.anchorMin = new Vector2(0.5f, 0.5f);
            cpRect.anchorMax = new Vector2(0.5f, 0.5f);
            cpRect.pivot = new Vector2(0.5f, 0.5f);
            cpRect.sizeDelta = new Vector2(560f, 840f);
            cpRect.anchoredPosition = new Vector2(520f, 0f);

            // 4a. Title
            TMP_Text titleText = CreateTmpText("TitleText", controlPanelGo.transform, "UNITY SLOT MACHINE", 40f, FontStyles.Bold, new Color(1f, 0.84f, 0.35f), fontAsset);
            SetAnchoredBox(titleText.rectTransform, new Vector2(0f, 360f), new Vector2(540f, 70f));

            // 4b. Balance Plaque
            Image balancePlaque = CreateUiImage("BalancePlaque", controlPanelGo.transform, middleBoxSprite, Image.Type.Sliced, false);
            balancePlaque.pixelsPerUnitMultiplier = 2f;
            SetAnchoredBox(balancePlaque.rectTransform, new Vector2(0f, 245f), new Vector2(520f, 115f));
            TMP_Text balanceText = CreateTmpText("BalanceText", balancePlaque.transform, "BALANCE: 1000", 32f, FontStyles.Bold, Color.white, fontAsset);
            StretchFullWithPadding(balanceText.rectTransform, 36f, 22f);

            // 4c. Bet Plaque + Arrow Buttons
            Image betPlaque = CreateUiImage("BetPlaque", controlPanelGo.transform, middleBoxSprite, Image.Type.Sliced, false);
            betPlaque.pixelsPerUnitMultiplier = 2f;
            SetAnchoredBox(betPlaque.rectTransform, new Vector2(0f, 110f), new Vector2(520f, 120f));

            Button betDecreaseBtn = CreateSpriteSwapButton("BetDecreaseBtn", betPlaque.transform, leftArrowSprites, "LeftArrowBtn");
            SetAnchoredBox(betDecreaseBtn.GetComponent<RectTransform>(), new Vector2(-175f, 0f), new Vector2(84f, 84f));

            TMP_Text betText = CreateTmpText("BetText", betPlaque.transform, "BET: 10", 30f, FontStyles.Bold, Color.white, fontAsset);
            SetAnchoredBox(betText.rectTransform, new Vector2(0f, 0f), new Vector2(240f, 70f));

            Button betIncreaseBtn = CreateSpriteSwapButton("BetIncreaseBtn", betPlaque.transform, rightArrowSprites, "RightArrowBtn");
            SetAnchoredBox(betIncreaseBtn.GetComponent<RectTransform>(), new Vector2(175f, 0f), new Vector2(84f, 84f));

            // 4d. Result & Payout Panel (popup.png sliced with crisp borders)
            Image resultPanel = CreateUiImage("ResultPanel", controlPanelGo.transform, popupSprite, Image.Type.Sliced, false);
            resultPanel.pixelsPerUnitMultiplier = 2.2f;
            SetAnchoredBox(resultPanel.rectTransform, new Vector2(0f, -100f), new Vector2(520f, 255f));

            TMP_Text resultMessageText = CreateTmpText("ResultMessageText", resultPanel.transform, "Select your bet and press SPIN!", 26f, FontStyles.Bold, new Color(1f, 0.92f, 0.65f), fontAsset);
            SetAnchoredBox(resultMessageText.rectTransform, new Vector2(0f, 58f), new Vector2(440f, 76f));

            TMP_Text grossPayoutText = CreateTmpText("GrossPayoutText", resultPanel.transform, "GROSS PAYOUT: 0", 24f, FontStyles.Normal, Color.white, fontAsset);
            SetAnchoredBox(grossPayoutText.rectTransform, new Vector2(0f, -14f), new Vector2(440f, 44f));

            TMP_Text netProfitText = CreateTmpText("NetProfitText", resultPanel.transform, "NET PROFIT: 0", 24f, FontStyles.Normal, new Color(0.75f, 0.95f, 0.82f), fontAsset);
            SetAnchoredBox(netProfitText.rectTransform, new Vector2(0f, -64f), new Vector2(440f, 44f));

            // 4e. Spin Button
            Image spinImg = CreateUiImage("SpinButton", controlPanelGo.transform, middleBoxSprite, Image.Type.Sliced, false);
            spinImg.pixelsPerUnitMultiplier = 2f;
            SetAnchoredBox(spinImg.rectTransform, new Vector2(0f, -320f), new Vector2(420f, 130f));
            Button spinButton = spinImg.gameObject.AddComponent<Button>();
            spinButton.targetGraphic = spinImg;
            ColorBlock spinColors = spinButton.colors;
            spinColors.normalColor = Color.white;
            spinColors.highlightedColor = new Color(1f, 0.95f, 0.8f);
            spinColors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            spinColors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.85f);
            spinButton.colors = spinColors;

            TMP_Text spinLabel = CreateTmpText("SpinLabel", spinImg.transform, "SPIN", 42f, FontStyles.Bold, new Color(1f, 0.92f, 0.55f), fontAsset);
            StretchFullWithPadding(spinLabel.rectTransform, 28f, 18f);

            // 5. Wire UIManager
            UIManager uiManager = canvasGo.GetComponent<UIManager>();
            uiManager.ConfigureReferences(
                gameManager,
                instantiatedReels,
                balanceText,
                betText,
                grossPayoutText,
                netProfitText,
                resultMessageText,
                spinButton,
                betIncreaseBtn,
                betDecreaseBtn,
                leverUpImg.gameObject,
                leverDownImg.gameObject);
            EditorUtility.SetDirty(uiManager);

            if (!ValidateSceneBeforeSave(
                gameManager,
                uiManager,
                instantiatedReels,
                bgSprite,
                backingSprite,
                frameSprite,
                leverUpSprite,
                leverDownSprite,
                middleBoxSprite,
                popupSprite,
                rightArrowSprites,
                leftArrowSprites,
                spinButton,
                betIncreaseBtn,
                betDecreaseBtn,
                balanceText,
                betText,
                grossPayoutText,
                netProfitText,
                resultMessageText))
            {
                return false;
            }

            return EditorSceneManager.SaveScene(scene, MainScenePath);
        }

        private static bool ValidateSceneBeforeSave(
            GameManager gameManager,
            UIManager uiManager,
            SlotReel[] reels,
            Sprite bgSprite,
            Sprite backingSprite,
            Sprite frameSprite,
            Sprite leverUpSprite,
            Sprite leverDownSprite,
            Sprite middleBoxSprite,
            Sprite popupSprite,
            Dictionary<string, Sprite> rightArrowSprites,
            Dictionary<string, Sprite> leftArrowSprites,
            Button spinButton,
            Button betIncreaseBtn,
            Button betDecreaseBtn,
            TMP_Text balanceText,
            TMP_Text betText,
            TMP_Text grossPayoutText,
            TMP_Text netProfitText,
            TMP_Text resultMessageText)
        {
            if (gameManager == null || gameManager.Config == null || uiManager == null)
            {
                Debug.LogError("[SlotMachineProjectBuilder] Missing GameManager, SlotConfigSO, or UIManager reference.");
                return false;
            }

            if (reels == null || reels.Length != SlotConfigSO.ExpectedReelCount)
            {
                Debug.LogError("[SlotMachineProjectBuilder] Expected 3 instantiated SlotReel instances.");
                return false;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] == null)
                {
                    Debug.LogError($"[SlotMachineProjectBuilder] SlotReel_{i} is null.");
                    return false;
                }
            }

            if (bgSprite == null || backingSprite == null || frameSprite == null ||
                leverUpSprite == null || leverDownSprite == null || middleBoxSprite == null || popupSprite == null)
            {
                Debug.LogError("[SlotMachineProjectBuilder] One or more required single sprites failed to load.");
                return false;
            }

            if (rightArrowSprites == null || !rightArrowSprites.ContainsKey("RightArrowBtn_Normal") ||
                leftArrowSprites == null || !leftArrowSprites.ContainsKey("LeftArrowBtn_Normal"))
            {
                Debug.LogError("[SlotMachineProjectBuilder] Required button sprite slices failed to load.");
                return false;
            }

            if (spinButton == null || betIncreaseBtn == null || betDecreaseBtn == null ||
                balanceText == null || betText == null || grossPayoutText == null ||
                netProfitText == null || resultMessageText == null)
            {
                Debug.LogError("[SlotMachineProjectBuilder] One or more HUD button or TextMeshPro references are missing.");
                return false;
            }

            return true;
        }

        private static Sprite LoadSingleSprite(string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogWarning($"[SlotMachineProjectBuilder] Could not load sprite at {assetPath}");
            }

            return sprite;
        }

        private static Dictionary<string, Sprite> LoadSubSprites(string assetPath)
        {
            var map = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sprite)
                {
                    map[sprite.name] = sprite;
                }
            }

            return map;
        }

        private static Image CreateUiImage(string name, Transform parent, Sprite sprite, Image.Type imageType, bool preserveAspect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = imageType;
            img.preserveAspect = preserveAspect;
            return img;
        }

        private static Button CreateSpriteSwapButton(string name, Transform parent, Dictionary<string, Sprite> sprites, string prefix)
        {
            sprites.TryGetValue($"{prefix}_Normal", out Sprite normal);
            sprites.TryGetValue($"{prefix}_Highlighted", out Sprite highlighted);
            sprites.TryGetValue($"{prefix}_Pressed", out Sprite pressed);
            sprites.TryGetValue($"{prefix}_Disabled", out Sprite disabled);

            Image img = CreateUiImage(name, parent, normal, Image.Type.Simple, true);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = highlighted,
                pressedSprite = pressed,
                selectedSprite = highlighted,
                disabledSprite = disabled
            };

            return btn;
        }

        private static TMP_Text CreateTmpText(
            string name,
            Transform parent,
            string initialText,
            float fontSize,
            FontStyles style,
            Color color,
            TMP_FontAsset fontAsset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }

            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static TMP_FontAsset ResolveTmpFont()
        {
            if (TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFallbackFontPath);
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void StretchFullWithPadding(RectTransform rect, float horizontal, float vertical)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
            rect.localScale = Vector3.one;
        }

        private static void SetAnchoredBox(RectTransform rect, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.localScale = Vector3.one;
        }

        private static void EnsureBuildSettings()
        {
            var deduplicated = new List<EditorBuildSettingsScene>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (EditorBuildSettingsScene sceneEntry in EditorBuildSettings.scenes)
            {
                if (sceneEntry == null || string.IsNullOrWhiteSpace(sceneEntry.path))
                {
                    continue;
                }

                if (seenPaths.Add(sceneEntry.path))
                {
                    if (string.Equals(sceneEntry.path, MainScenePath, StringComparison.OrdinalIgnoreCase))
                    {
                        sceneEntry.enabled = true;
                    }

                    deduplicated.Add(sceneEntry);
                }
            }

            if (!seenPaths.Contains(MainScenePath))
            {
                deduplicated.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
            }

            EditorBuildSettings.scenes = deduplicated.ToArray();
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
            {
                if (!AssetDatabase.IsValidFolder(parent))
                {
                    EnsureFolder(parent);
                }

                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
