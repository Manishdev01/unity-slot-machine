using System;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-click project setup: imports sprites, creates the symbol/config data, generates animation clips,
    /// prefabs and the game scene, and registers the scene in Build Settings.
    /// Menu: Slot Game > Setup Project. Batch mode: -executeMethod SlotGame.EditorTools.SlotGameSetup.SetupFromCommandLine
    /// </summary>
    public static class SlotGameSetup
    {
        public const string ScenePath = "Assets/Scenes/SlotGame.unity";
        public const string DataFolder = "Assets/Data";
        public const string ConfigPath = DataFolder + "/SlotConfig.asset";

        [MenuItem("Slot Game/Setup Project (scene, prefabs, animations)", priority = 0)]
        public static void SetupFromMenu()
        {
            bool ok = EditorUtility.DisplayDialog("Slot Game Setup",
                "This (re)generates the prefabs, animations and the SlotGame scene.\n\n" +
                "Existing symbol / config data assets are kept so your tuning is not lost.", "Build", "Cancel");
            if (!ok || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Run();
            EditorUtility.DisplayDialog("Slot Game Setup",
                "Done! The scene Assets/Scenes/SlotGame.unity is open. Press Play to try it.", "OK");
        }

        public static void SetupFromCommandLine()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Run()
        {
            foreach (string folder in new[]
                     {
                         DataFolder + "/Symbols", PrefabFactory.Folder, AnimationFactory.Folder, "Assets/Scenes"
                     })
            {
                EditorUtil.EnsureFolder(folder);
            }

            ReimportSprites();
            SlotConfig config = CreateOrLoadData();

            AnimatorController leverController = AnimationFactory.CreateLeverController(
                EditorUtil.Sprite("Machine/lever_up"), EditorUtil.Sprite("Machine/lever_down"));
            AnimatorController bannerController = AnimationFactory.CreateWinBannerController();
            AnimatorController popupController = AnimationFactory.CreatePopupController();

            var symbol = PrefabFactory.CreateSymbol();
            var prefabs = new SceneFactory.Prefabs
            {
                Reel = PrefabFactory.CreateReel(symbol),
                PaytableRow = PrefabFactory.CreatePaytableRow(),
                WinBanner = PrefabFactory.CreateWinBanner(bannerController),
                Popup = PrefabFactory.CreatePopup(popupController),
                LeverController = leverController
            };
            AssetDatabase.SaveAssets();

            SceneFactory.Build(ScenePath, config, prefabs);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ConfigurePlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotGame] Setup complete: " + ScenePath);
        }

        private static void ReimportSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI/Sprites" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// Symbol odds and pays. Weights are per reel (independent stops), so e.g. P(3 x Cherry) = 0.45^3.
        /// See "Slot Game > Simulate RTP" for the resulting return-to-player.
        /// </summary>
        private static SlotConfig CreateOrLoadData()
        {
            var symbols = new List<SymbolDefinition>
            {
                Symbol("Cherry", "Cherry", "symbol_cherry", 45, 5),
                Symbol("Bell", "Bell", "symbol_bell", 30, 10),
                Symbol("Bar", "BAR", "symbol_bar", 15, 30, SymbolBonus.FreeSpins, 5),
                Symbol("Seven", "Seven", "symbol_seven", 10, 50, SymbolBonus.Jackpot)
            };

            var config = AssetDatabase.LoadAssetAtPath<SlotConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotConfig>();
                config.Configure(symbols, 3, 1000, new[] { 10, 50, 100 });
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            else if (config.Symbols.Count == 0)
            {
                config.Configure(symbols, 3, config.StartingCredits, new[] { 10, 50, 100 });
                EditorUtility.SetDirty(config);
            }
            return config;
        }

        private static SymbolDefinition Symbol(string file, string displayName, string sprite, int weight, int multiplier,
            SymbolBonus bonus = SymbolBonus.None, int freeSpins = 0)
        {
            string path = $"{DataFolder}/Symbols/{file}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<SymbolDefinition>(path);
            if (existing != null && existing.Sprite != null) return existing;

            SymbolDefinition symbol = existing != null ? existing : ScriptableObject.CreateInstance<SymbolDefinition>();
            symbol.Configure(displayName, EditorUtil.Sprite("Symbols/" + sprite), weight, multiplier, bonus, freeSpins);
            if (existing == null) AssetDatabase.CreateAsset(symbol, path);
            else EditorUtility.SetDirty(symbol);
            return symbol;
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Manish Kumar";
            PlayerSettings.productName = "Slot Machine";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // Uncompressed output runs on any static host (GitHub Pages, python http.server) without server config.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        }
    }
}
