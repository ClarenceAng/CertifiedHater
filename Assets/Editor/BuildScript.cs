using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CertifiedHater.EditorTools
{
    /// <summary>Windows standalone build. Menu: Certified Hater > Build Windows Player.</summary>
    public static class BuildScript
    {
        public const string OutputPath = "Builds/Windows/CertifiedHater.exe";

        [MenuItem("Certified Hater/Build Windows Player")]
        public static void BuildWindows()
        {
            PlayerSettings.companyName = "Certified Hater Team";
            PlayerSettings.productName = "Certified Hater";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.MainMenuPath, SceneBuilder.BedroomPath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[CertifiedHater] Build {s.result}: {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalWarnings} warnings -> {OutputPath}");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
