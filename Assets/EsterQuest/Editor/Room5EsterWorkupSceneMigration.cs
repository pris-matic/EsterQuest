using System;
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

// Authoring-time migration for checkouts that still have the old generated
// three-fraction scene. Runtime has the same fallback until this save occurs.
public static class Room5EsterWorkupSceneMigration
{
    private const string ScenePath = "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity";
    private static bool scheduled;

    [DidReloadScripts]
    private static void Schedule()
    {
        if (scheduled) return;
        scheduled = true;
        EditorApplication.delayCall += ApplyIfNeeded;
    }

    private static void ApplyIfNeeded()
    {
        scheduled = false;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            !File.Exists(ScenePath)) return;
        string saved = File.ReadAllText(ScenePath);
        if (saved.Contains("WorkupPreFilter") && saved.Contains("ChemistDInspectionTable")) return;
        try
        {
            PurificationLabSceneSetup.ApplyFromCommandLine();
            AssetDatabase.SaveAssets();
            Debug.Log("Room 5 ester-workup layout saved from the updated scene builder.");
        }
        catch (Exception error)
        {
            Debug.LogWarning("Room 5 scene migration will retry after the editor is ready: " + error.Message);
        }
    }
}
