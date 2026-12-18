using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotMachine.Editor
{
    /// <summary>
    /// Automates production WebGL build generation into <c>Build/WebGL</c> for submission.
    /// </summary>
    public static class BuildPipelineUtility
    {
        public const string WebGlOutputPath = "Build/WebGL";

        [MenuItem("SlotMachine/M8/Build WebGL")]
        public static void BuildWebGL()
        {
            string fullOutput = Path.GetFullPath(WebGlOutputPath);
            if (Directory.Exists(fullOutput))
            {
                Directory.Delete(fullOutput, recursive: true);
            }

            Directory.CreateDirectory(fullOutput);

            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { PrefabAndSceneBuilder.ScenePath },
                locationPathName = WebGlOutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"WebGL build failed with result: {summary.result} (errors: {summary.totalErrors}).");
            }

            string indexHtml = Path.Combine(fullOutput, "index.html");
            if (!File.Exists(indexHtml))
            {
                throw new FileNotFoundException("WebGL build succeeded but index.html is missing.", indexHtml);
            }

            Debug.Log($"[BuildPipelineUtility] WebGL build succeeded ({summary.totalSize / (1024f * 1024f):F2} MB) at '{WebGlOutputPath}'.");
        }
    }
}
