using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

// Rebuilds the scene with the setup tool, saves it, then builds + runs on the connected phone.
// Runs from the menu (AR Museum > Fix Rotations and Build) or automatically once
// when a file named "AutoBuild.request" exists in the project folder.
[InitializeOnLoad]
public static class ARMuseumAutoBuild
{
    const string RequestFile = "AutoBuild.request";

    static ARMuseumAutoBuild()
    {
        if (File.Exists(RequestFile))
        {
            File.Delete(RequestFile);
            EditorApplication.delayCall += Run;
        }
    }

    [MenuItem("AR Museum/Fix Rotations and Build")]
    static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Museum")
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Museum.unity");

        if (!ARMuseumSetup.Setup(false)) { Debug.LogError("AR Museum: setup failed, build cancelled."); return; }

        Directory.CreateDirectory("Builds");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Museum.unity" },
            locationPathName = "Builds/ARMuseum.apk",
            target = BuildTarget.Android,
            options = BuildOptions.AutoRunPlayer,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"AR Museum: build {report.summary.result}, {report.summary.totalErrors} errors, " +
                  $"{report.summary.totalTime.TotalMinutes:0.0} min -> {options.locationPathName}");
    }
}
