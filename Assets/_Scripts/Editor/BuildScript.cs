using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Linq;

public class BuildScript
{
    [MenuItem("Build/Build Windows")]
    public static void BuildWindows()
    {
        BuildGame();
    }

    public static void BuildGame()
    {
        string[] scenes = new string[]
        {
            "Assets/_Scenes/MainMenuScene.unity",
            "Assets/_Scenes/GameplayScene.unity"
        };

        // Verify scenes exist
        foreach (string scene in scenes)
        {
            if (!System.IO.File.Exists(scene))
            {
                Debug.LogError($"Scene not found: {scene}");
                return;
            }
        }

        string buildPath = "Builds/Windows/GemMatch3.exe";

        // Force Mono scripting backend (IL2CPP may not be installed)
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = buildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        Debug.Log("Starting build process...");
        Debug.Log($"Building to: {buildPath}");
        Debug.Log($"Scenes included: {string.Join(", ", scenes)}");

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"Build succeeded! Size: {summary.totalSize} bytes");
            Debug.Log($"Build time: {summary.totalTime}");
            Debug.Log($"Build location: {buildPath}");
        }
        else if (summary.result == BuildResult.Failed)
        {
            Debug.LogError("Build failed!");
        }
    }
}
