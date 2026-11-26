using System;
using SocialLeading.AllInOne;
using SocialLeading.AllInOne.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Plays AllInOne.unity, drives it through the panels, skips waiting times, checks what happens, and writes pictures.
/// Batch mode: Unity -batchmode -projectPath P -executeMethod AllInOneSmokeTest.Run (no -nographics, no -quit).
/// Optional: -aioShots FOLDER (default Temp/AllInOneSmoke; result.json and log.txt go there too), -aioParts start+links
/// (only these parts). Exit code 0 or 1.
/// The test never goes online and never reads the key of the project.
/// </summary>
[InitializeOnLoad]
public static class AllInOneSmokeTest
{
    private const string Flag = "AllInOneSmokeTest.Running";
    private const double TimeoutSeconds = 600.0;

    private static double startedAt;

    static AllInOneSmokeTest()
    {
        if (SessionState.GetBool(Flag, false)) EditorApplication.update += Tick;
    }

    [MenuItem("Social Leading/All-in-One/Run Smoke Test")]
    public static void Run()
    {
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene(AllInOneAssets.ScenePath, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        AllInOneApp app = AllInOneApp.Instance;
        if (app == null) return;
        if (startedAt <= 0.0)
        {
            startedAt = EditorApplication.timeSinceStartup;
            AllInOneSmokeSteps.Begin(app, Argument("-aioShots", "Temp/AllInOneSmoke"), Argument("-aioParts", string.Empty).Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries));
            return;
        }
        AllInOneSmokeSteps.TakePendingPicture();
        bool timeout = EditorApplication.timeSinceStartup - startedAt > TimeoutSeconds;
        if (!AllInOneSmokeSteps.IsDone && !timeout) return;
        if (timeout) AllInOneSmokeSteps.Fail("the test did not finish in time");

        startedAt = 0.0;
        SessionState.SetBool(Flag, false);
        EditorApplication.update -= Tick;
        string result = AllInOneSmokeSteps.End();
        bool passed = AllInOneSmokeSteps.Failures.Count == 0;
        Debug.Log("AIO smoke test " + (passed ? "passed" : "FAILED") + "\n" + result);
        if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }

    private static string Argument(string name, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }
}
