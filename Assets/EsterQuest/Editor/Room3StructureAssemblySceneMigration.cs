using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// The shared project may be open in Unity while source files change. Once
// script import is complete, persist the authored assembly bench into Room 3.
[InitializeOnLoad]
internal static class Room3StructureAssemblySceneMigration
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";
    private static double nextAttempt;

    static Room3StructureAssemblySceneMigration()
    {
        EditorApplication.update += ApplyWhenReady;
    }

    private static void ApplyWhenReady()
    {
        if (EditorApplication.timeSinceStartup < nextAttempt) return;
        nextAttempt = EditorApplication.timeSinceStartup + 5d;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode ||
            !File.Exists(ScenePath)) return;

        string saved = File.ReadAllText(ScenePath);
        if (saved.Contains("m_Name: StructureAssemblyBench") &&
            saved.Contains("m_Name: MoleculeDiagram") &&
            saved.Contains("m_Name: AcidTrayHeading") &&
            !saved.Contains("m_Name: HeaterStateLabel"))
        {
            EditorApplication.update -= ApplyWhenReady;
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (scene.IsValid() && scene.isLoaded && scene.isDirty) return;
        try
        {
            EsterificationChambersSceneSetup.ApplyFromCommandLine();
            EditorApplication.update -= ApplyWhenReady;
            Debug.Log("Room 3 skeletal assembly saved to the scene.");
        }
        catch (Exception error)
        {
            Debug.LogWarning("Room 3 assembly scene migration will retry: " +
                error.Message);
        }
    }
}
