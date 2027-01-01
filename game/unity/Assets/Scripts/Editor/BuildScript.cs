using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZeroDay.EditorTools
{
    /// <summary>
    /// Menu: ZERO-DAY > Build Windows Player. Also callable from a command line, no editor window needed:
    ///   Unity.exe -batchmode -nographics -quit -projectPath unity -executeMethod ZeroDay.EditorTools.BuildScript.BuildWindows -logFile build.log
    /// Output: Builds/Windows/ZeroDay.exe (the Builds folder is git-ignored).
    /// </summary>
    public static class BuildScript
    {
        private const string Output = "Builds/Windows/ZeroDay.exe";

        [MenuItem("ZERO-DAY/Build Windows Player")]
        public static void BuildWindowsFromMenu() { Run(false); }

        public static void BuildWindows() { Run(true); }

        private static void Run(bool batch)
        {
            if (!File.Exists(SocSceneBuilder.ScenePath)) SocSceneBuilder.BuildBatch();
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SocSceneBuilder.ScenePath },
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok ? "ZERO//DAY: build succeeded: " + Output + " (" + report.summary.totalSize / (1024 * 1024) + " MB)" : "ZERO//DAY: BUILD FAILED (" + report.summary.totalErrors + " errors). See the Console.");
            if (batch) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
