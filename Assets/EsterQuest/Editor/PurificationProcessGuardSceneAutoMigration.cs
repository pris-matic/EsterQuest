using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Persist the same process guards that the runtime fallback creates, after
// Unity imports this change. The authored world then matches Play mode.
[InitializeOnLoad]
internal static class PurificationProcessGuardSceneAutoMigration
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity";
    private static bool attempted;

    static PurificationProcessGuardSceneAutoMigration()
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
        if (!File.Exists(ScenePath)) return;
        string contents = File.ReadAllText(ScenePath);
        if (contents.Contains("m_Name: Room5ProcessLayoutV2")) return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        try
        {
            if (opened)
                scene = EditorSceneManager.OpenScene(ScenePath,
                    OpenSceneMode.Additive);
            bool hadUnsavedEdits = scene.isDirty;
            foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
            {
                Transform bay = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .FirstOrDefault(item => item.name == bayName);
                if (bay == null)
                    throw new InvalidOperationException(bayName + " is missing.");
                if (bayName == "Room5_Level2")
                {
                    PurificationLabRuntimeUpgrade2D.EnsureChemistTransitAccess(bay);
                    if (bay.Find("Room5ProcessLayoutV2") == null)
                        new GameObject("Room5ProcessLayoutV2")
                            .transform.SetParent(bay, false);
                }
                PurificationLabRuntimeUpgrade2D.EnsureButtonObstacles(bay);
                PurificationLabRuntimeUpgrade2D.EnsureTrackObstacles(bay);
                PurificationLabRuntimeUpgrade2D.EnsureProcessBoundaries(
                    bay, bayName == "Room5_Level2");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (opened || !hadUnsavedEdits)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log("Room 5 conveyor process guards saved to the scene.");
            }
            else
                Debug.LogWarning("Room 5 process guards were added to an open " +
                    "scene with unsaved edits. Save that scene when ready.");
        }
        catch (Exception error)
        {
            Debug.LogError("Room 5 process guard migration failed: " + error);
        }
        finally
        {
            if (opened && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
