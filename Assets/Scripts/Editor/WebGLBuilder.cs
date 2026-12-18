using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Builds the game to /Build/WebGL (repository root).
    /// Menu: Slot Game > Build WebGL. Batch mode: -executeMethod SlotGame.EditorTools.WebGLBuilder.BuildFromCommandLine
    /// </summary>
    public static class WebGLBuilder
    {
        public const string OutputPath = "Build/WebGL";

        [MenuItem("Slot Game/Build WebGL", priority = 20)]
        public static void BuildFromMenu()
        {
            if (!Build(out string message))
            {
                EditorUtility.DisplayDialog("WebGL Build", message, "OK");
                return;
            }
            EditorUtility.DisplayDialog("WebGL Build", message, "OK");
            EditorUtility.RevealInFinder(Path.Combine(OutputPath, "index.html"));
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                bool ok = Build(out string message);
                Debug.Log("[SlotGame] " + message);
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static bool Build(out string message)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                message = "WebGL Build Support is not installed.\nAdd it in Unity Hub > Installs > (your editor) > Add modules.";
                return false;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SlotGameSetup.ScenePath) == null) SlotGameSetup.Run();

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SlotGameSetup.ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                message = $"WebGL build succeeded ({summary.totalSize / (1024f * 1024f):0.0} MB) -> {OutputPath}";
                return true;
            }

            message = $"WebGL build {summary.result} with {summary.totalErrors} error(s). See the Console for details.";
            return false;
        }
    }
}
