using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class DungeonCoinEscapeBuildTools
{
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/DungeonLevel1.unity",
        "Assets/Scenes/DungeonLevel2.unity",
        "Assets/Scenes/DungeonLevel3.unity",
        "Assets/Scenes/DungeonLevel4.unity",
        "Assets/Scenes/DungeonLevel5.unity"
    };

    private const string BuildFolder = "Release/DungeonCoinEscape-Windows";
    private const string BuildExePath = BuildFolder + "/DungeonCoinEscape.exe";

    [MenuItem("Dungeon Coin Escape/Build Windows Player")]
    public static void BuildWindowsPlayer()
    {
        Directory.CreateDirectory(BuildFolder);

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = ScenePaths,
            locationPathName = BuildExePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception("Windows build failed: " + summary.result);
        }

        Debug.Log("Windows build succeeded: " + BuildExePath + " (" + summary.totalSize + " bytes)");
    }
}
