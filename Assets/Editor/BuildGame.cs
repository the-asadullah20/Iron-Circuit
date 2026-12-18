#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

[InitializeOnLoad]
public static class BuildGame
{
    private static readonly string TriggerPath = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "TriggerBuild.txt");
    private static readonly string StatusPath = Path.Combine(Directory.GetCurrentDirectory(), "Build", "build_status.txt");

    static BuildGame()
    {
        EditorApplication.update += OnEditorUpdate;
    }

    private static readonly string TriggerAllPath = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "TriggerBuildAll.txt");

    private static void OnEditorUpdate()
    {
        if (File.Exists(TriggerAllPath) && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
        {
            try { File.Delete(TriggerAllPath); } catch {}
            PerformBuild();
            PerformWebGLBuild();
            EditorApplication.Exit(0);
            return;
        }
        if (File.Exists(TriggerPath))
        {
            try
            {
                File.Delete(TriggerPath);
            }
            catch {}

            Debug.Log("[BUILD SYSTEM] Trigger detected! Starting build...");
            PerformBuild();
        }
    }

    [MenuItem("Iron Circuit/Build Standalone Windows Game", false, 50)]
    public static void PerformBuild()
    {
        BuildTargetPlatform(BuildTarget.StandaloneWindows64, Path.Combine("Build", "IronCircuit.exe"));
    }

    [MenuItem("Iron Circuit/Build WebGL Game (For Web Deploy)", false, 51)]
    public static void PerformWebGLBuild()
    {
        BuildTargetPlatform(BuildTarget.WebGL, Path.Combine("Build", "WebGL"));
    }

    private static void BuildTargetPlatform(BuildTarget target, string relativeOutputPath)
    {
        string[] scenes = new string[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Dialogue.unity",
            "Assets/Scenes/Arena_ScrapRing.unity",
            "Assets/Scenes/Arena_Catwalks.unity",
            "Assets/Scenes/Arena_FurnaceDeck.unity",
            "Assets/Scenes/Arena_OverseersRing.unity"
        };

        string buildFolder = Path.Combine(Directory.GetCurrentDirectory(), "Build");
        if (!Directory.Exists(buildFolder))
        {
            Directory.CreateDirectory(buildFolder);
        }

        string buildPath = Path.Combine(Directory.GetCurrentDirectory(), relativeOutputPath);
        string statusFile = StatusPath.Replace(".txt", "_" + target + ".txt");

        File.WriteAllText(statusFile, "BUILDING");
        Debug.Log("[BUILD] Starting build to: " + buildPath);

        if (target == BuildTarget.WebGL)
        {
            // itch.io does not send Content-Encoding headers: ship uncompressed so the page always loads.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
        }

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = buildPath;
        buildPlayerOptions.target = target;
        buildPlayerOptions.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            string successMsg = $"SUCCESS: Size={summary.totalSize} bytes, Time={summary.totalTime.TotalSeconds:F1}s";
            File.WriteAllText(statusFile, successMsg);
            Debug.Log("[BUILD SUCCESS] " + successMsg);
        }
        else
        {
            string failMsg = $"FAILED: Result={summary.result}, Errors={summary.totalErrors}";
            File.WriteAllText(statusFile, failMsg);
            Debug.LogError("[BUILD FAILED] " + failMsg);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
#endif
