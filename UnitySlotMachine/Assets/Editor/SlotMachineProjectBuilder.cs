using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnitySlotMachine.Core;
using UnitySlotMachine.Data;

namespace UnitySlotMachine.Editor
{
    /// <summary>
    /// Idempotent Unity Editor automation that configures imported company sprites,
    /// slices button sheets, creates/updates SymbolDataSO and SlotConfigSO assets,
    /// and prepares the MainGame scene and Build Settings foundation.
    /// </summary>
    public static class SlotMachineProjectBuilder
    {
        private const string ScriptableObjectsFolder = "Assets/ScriptableObjects";
        private const string ScenesFolder = "Assets/Scenes";
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";
        private const string SlotConfigPath = "Assets/ScriptableObjects/SlotConfig.asset";

        [MenuItem("Tools/Unity Slot Machine/Build Complete Project")]
        public static void BuildCompleteProject()
        {
            try
            {
                EnsureFolder("Assets/ScriptableObjects");
                EnsureFolder("Assets/Scenes");
                EnsureFolder("Assets/Prefabs");

                ConfigureAllArtAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

                List<SymbolDataSO> symbols = CreateOrUpdateSymbolAssets();
                SlotConfigSO slotConfig = CreateOrUpdateSlotConfig(symbols);

                if (!slotConfig.Validate(out string validationError, requireSprites: true))
                {
                    Debug.LogError($"[SlotMachineProjectBuilder] SlotConfig validation failed: {validationError}");
                    return;
                }

                EnsureMainGameScene(slotConfig);
                EnsureBuildSettings();

                AssetDatabase.SaveAssets();
                Debug.Log("[SlotMachineProjectBuilder] Phase 2 foundation build completed successfully.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SlotMachineProjectBuilder] Build failed: {ex}");
            }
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

            var slices = new SpriteMetaData[]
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

            var slices = new SpriteMetaData[]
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
            // Provisional configurable weights & gross payout multipliers (not official specs)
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
                stagger: 0.4f);

            EditorUtility.SetDirty(config);
            return config;
        }

        private static void EnsureMainGameScene(SlotConfigSO slotConfig)
        {
            Scene scene = File.Exists(MainScenePath)
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.orthographic = true;
                mainCam.backgroundColor = new Color(0.043f, 0.027f, 0.102f, 1f);
            }

            GameManager gameManager = UnityEngine.Object.FindObjectOfType<GameManager>();
            if (gameManager == null)
            {
                var gmGo = new GameObject("GameManager");
                gameManager = gmGo.AddComponent<GameManager>();
            }

            var serializedGm = new SerializedObject(gameManager);
            serializedGm.FindProperty("slotConfig").objectReferenceValue = slotConfig;
            serializedGm.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gameManager);

            EditorSceneManager.SaveScene(scene, MainScenePath);
        }

        private static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int existingIndex = scenes.FindIndex(s => s.path == MainScenePath);

            if (existingIndex >= 0)
            {
                scenes[existingIndex].enabled = true;
            }
            else
            {
                scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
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
