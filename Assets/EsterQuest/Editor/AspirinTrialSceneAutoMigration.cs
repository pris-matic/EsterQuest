using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// The project is often open in Unity while the source is edited. Apply this
// one-time scene migration after Unity imports the new scripts, without
// requiring a second editor instance or leaving the old cards in the scene.
[InitializeOnLoad]
internal static class AspirinTrialSceneAutoMigration
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private static bool attempted;

    static AspirinTrialSceneAutoMigration()
    {
        EditorApplication.delayCall += ApplyWhenReady;
    }

    private static void ApplyWhenReady()
    {
        if (attempted) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += ApplyWhenReady;
            return;
        }
        attempted = true;
        try
        {
            if (!File.Exists(ScenePath)) return;
            string savedScene = File.ReadAllText(ScenePath);
            if (savedScene.Contains("m_Name: Station1Area")) return;
            if (savedScene.Contains("Room6_ConnectedTrial"))
                AspirinApplicationChamberSceneSetup.RebuildFromCommandLine();
            else
                AspirinApplicationChamberSceneSetup.ApplyFromCommandLine();
            Debug.Log("Connected Room 6 trial scene migration completed.");
        }
        catch (Exception error)
        {
            Debug.LogError("Connected Room 6 scene migration failed: " + error);
        }
    }
}
