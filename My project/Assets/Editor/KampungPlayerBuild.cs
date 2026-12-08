using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds a Windows player of the Kampung map so the game can be played and checked.
public static class KampungPlayerBuild
{
    [MenuItem("Tools/Kampung/Build Player")]
    public static void Build()
    {
        const string outDir = "Build/KampungMap";
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/KampungMap.unity" },
            locationPathName = outDir + "/KampungMap.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log("PLAYER_BUILD " + s.result + " size=" + s.totalSize + " time=" + s.totalTime
            + " errors=" + s.totalErrors + " output=" + s.outputPath);
        if (s.result != BuildResult.Succeeded)
            throw new Exception("Player build failed: " + s.result);
    }
}
