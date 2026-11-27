using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fixer33.TestAutomation.Editor
{
    /// <summary>
    /// Builds a Windows development build of the enabled Build Settings scenes to Builds/Smoke/,
    /// for smoke runs. Call from the live Editor or with -executeMethod Fixer33.TestAutomation.Editor.SmokeBuild.Build.
    /// </summary>
    public static class SmokeBuild
    {
        [MenuItem("Tools/Fixer33/Test Automation/Smoke Build (Windows)")]
        public static void Build()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("Smoke build: no enabled scenes in Build Settings.");

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string fileName = string.Concat(PlayerSettings.productName.Split(Path.GetInvalidFileNameChars()));
            if (string.IsNullOrWhiteSpace(fileName)) fileName = "Game";
            string exe = Path.Combine(projectRoot, "Builds", "Smoke", fileName + ".exe");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception($"Smoke build failed: {report.summary.result}, {report.summary.totalErrors} errors. See the Console.");

            Debug.Log($"Smoke build ready: {exe}");
        }
    }
}
