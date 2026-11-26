using System;
using System.IO;
using SocialLeading.AllInOne;
using SocialLeading.AllInOne.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds players that contain only AllInOne.unity. Menu items, or in batch mode:
/// -executeMethod BuildAllInOne.Windows (or Android). Optional: -aioOut FOLDER.
/// A player contains the Normcore key of the project, if there is one. Do not publish such a player.
/// </summary>
public static class BuildAllInOne
{
    private const string Product = "Triads All-in-One";
    private const string PackageId = "com.jiahaoliu.socialleadingtriads.allinone";
    private const string SettingsFile = "ProjectSettings/ProjectSettings.asset";

    [MenuItem("Social Leading/All-in-One/Build Windows Player")]
    public static void Windows() => Run(BuildTarget.StandaloneWindows64, Path.Combine(Output("Builds/Windows/TriadAllInOne"), "TriadAllInOne.exe"));

    [MenuItem("Social Leading/All-in-One/Build Android APK")]
    public static void Android() => Run(BuildTarget.Android, Path.Combine(Output("Builds/Android"), "TriadAllInOne.apk"));

    private static void Run(BuildTarget target, string path)
    {
        string product = PlayerSettings.productName, id = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
        bool bundle = EditorUserBuildSettings.buildAppBundle, resizable = PlayerSettings.resizableWindow;
        FullScreenMode mode = PlayerSettings.fullScreenMode;
        byte[] settings = File.ReadAllBytes(SettingsFile);
        bool passed = false;
        try
        {
            PlayerSettings.productName = Product;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { AllInOneAssets.ScenePath },
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None,
            });
            passed = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"AIO build {report.summary.result}: {path}, {Size(path)} MB, {report.summary.totalTime:mm\\:ss}, {report.summary.totalErrors} errors.");
            if (passed) Debug.LogWarning("AIO This build may contain your Normcore key. Do not publish it.");
        }
        finally
        {
            PlayerSettings.productName = product;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, id);
            PlayerSettings.fullScreenMode = mode;
            PlayerSettings.resizableWindow = resizable;
            EditorUserBuildSettings.buildAppBundle = bundle;
            AssetDatabase.SaveAssets();
            // The XR build step also rewrites the list of preloaded assets.
            File.WriteAllBytes(SettingsFile, settings);
        }
        if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
    }

    private static long Size(string path)
    {
        if (path.EndsWith(".apk", StringComparison.Ordinal)) return File.Exists(path) ? new FileInfo(path).Length >> 20 : 0;
        long total = 0;
        foreach (string file in Directory.GetFiles(Path.GetDirectoryName(path), "*", SearchOption.AllDirectories)) total += new FileInfo(file).Length;
        return total >> 20;
    }

    private static string Output(string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-aioOut");
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }
}
