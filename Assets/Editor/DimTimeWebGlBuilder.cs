using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class DimTimeWebGlBuilder
{
    private const string WebGlBuildPath = "build";

    [MenuItem("Dim Time/Build WebGL Player")]
    public static void BuildWebGlPlayer()
    {
        string[] scenes = new string[]
        {
            "Assets/Scenes/StartScreen.unity",
            "Assets/Scenes/Level01.unity",
            "Assets/Scenes/Level02.unity",
            "Assets/Scenes/Level03.unity",
            "Assets/Scenes/Level04.unity",
            "Assets/Scenes/Level05.unity",
            "Assets/Scenes/Level06.unity",
            "Assets/Scenes/Level07.unity",
            "Assets/Scenes/Level08.unity",
            "Assets/Scenes/EndScreen.unity"
        };

        if (!Directory.Exists(WebGlBuildPath))
        {
            Directory.CreateDirectory(WebGlBuildPath);
        }

        PlayerSettings.productName = "Dim Time";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.WebGL, "com.turskyi.dimtime");

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = WebGlBuildPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[DimTimeWebGlBuilder] WebGL build succeeded! Output: {summary.outputPath} ({summary.totalSize / (1024 * 1024):F1} MB)");
        }
        else if (summary.result == BuildResult.Failed)
        {
            Debug.LogError($"[DimTimeWebGlBuilder] WebGL build failed with {summary.totalErrors} error(s).");
        }
    }
}
