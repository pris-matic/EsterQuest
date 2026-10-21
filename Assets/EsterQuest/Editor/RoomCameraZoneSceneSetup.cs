using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RoomCameraZoneSceneSetup
{
    private const string Folder = "Assets/EsterQuest/Scenes/Rooms/";
    private static readonly string[] RoomNames = {
        "IntroductionHub", "FunctionalGroupHall", "EsterificationChambers",
        "ReactionSetupWing", "PurificationLab", "AspirinApplicationChamber" };

    [MenuItem("Tools/EsterQuest/Camera/Apply Physical Chamber Zones")]
    public static void ApplyFromCommandLine()
    {
        Scene previous = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        try
        {
            Scene bootstrap = Open("Assets/EsterQuest/Scenes/Bootstrap.unity", opened);
            foreach (GameObject root in bootstrap.GetRootGameObjects())
            {
                foreach (Camera output in root.GetComponentsInChildren<Camera>(true))
                    if (output.name == "Main Camera" && output.GetComponent<RoomCameraViewportClamp2D>() == null)
                        output.gameObject.AddComponent<RoomCameraViewportClamp2D>();
                foreach (PlayerController player in root.GetComponentsInChildren<PlayerController>(true))
                    if (player.GetComponent<Room4CarriedSampleCue2D>() == null)
                        player.gameObject.AddComponent<Room4CarriedSampleCue2D>();
                foreach (CinemachineCamera camera in root.GetComponentsInChildren<CinemachineCamera>(true))
                    if (camera.name == "PlayerCamera") {
                        if (camera.GetComponent<CinemachineConfiner2D>() == null)
                            camera.gameObject.AddComponent<CinemachineConfiner2D>();
                        if (camera.GetComponent<RoomCameraZoneBinder>() == null)
                            camera.gameObject.AddComponent<RoomCameraZoneBinder>();
                    }
            }
            EditorSceneManager.MarkSceneDirty(bootstrap);
            EditorSceneManager.SaveScene(bootstrap);
            foreach (string roomName in RoomNames)
            {
                Scene scene = Open(Folder + roomName + ".unity", opened);
                ConfigureScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
        finally
        {
            for (int i = opened.Count - 1; i >= 0; i--)
                if (opened[i].IsValid() && opened[i].isLoaded)
                    EditorSceneManager.CloseScene(opened[i], true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    public static void ConfigureScene(Scene scene)
    {
        foreach (GameObject existing in scene.GetRootGameObjects())
            if (existing.name == "CameraZones") UnityEngine.Object.DestroyImmediate(existing);
        var parent = new GameObject("CameraZones");
        SceneManager.MoveGameObjectToScene(parent, scene);
        switch (scene.name)
        {
            case "IntroductionHub":
                // The room layout is offset +30 units in world space. Keep
                // the north exit trigger active while the visible camera
                // stops at the physical wall rather than showing the void.
                RoomCameraZone2D hub = Add(parent.transform, "hub", 14f, 46f, -10f, 10f);
                var hubActivation = (BoxCollider2D)hub.ActivationRegion;
                hubActivation.offset = new Vector2(30f, 0.5f);
                hubActivation.size = new Vector2(32f, 21f);
                break;
            case "FunctionalGroupHall":
                // The arrival staging area sits east of the first puzzle.
                // Keep its view behind the first passage once the player crosses.
                Add(parent.transform, "room2_0", 34.5f, 56f, 17f, 32f);
                Add(parent.transform, "room2_1", 14f, 34.5f, 17f, 32f);
                Add(parent.transform, "room2_2", 14f, 32.5f, 32f, 51f);
                Add(parent.transform, "room2_3", 32.5f, 56f, 32f, 51f);
                break;
            case "EsterificationChambers":
                Add(parent.transform, "room3_1", -0.5f, 29f, -18.25f, 5.5f);
                Add(parent.transform, "room3_2", 29f, 58f, -18.25f, 5.5f);
                Add(parent.transform, "room3_3", 58f, 87.5f, -18.25f, 5.5f);
                break;
            case "ReactionSetupWing":
                Add(parent.transform, "room4_1", -10.5f, 18f, -15.5f, 12.5f);
                Add(parent.transform, "room4_2", 18f, 46.5f, -15.5f, 12.5f);
                break;
            case "PurificationLab":
                Add(parent.transform, "room5_1", -14.5f, 22f, -18.5f, 12.5f);
                Add(parent.transform, "room5_2", 22f, 62.5f, -18.5f, 12.5f);
                if (parent.GetComponent<PurificationCrudeReceipt2D>() == null)
                    parent.AddComponent<PurificationCrudeReceipt2D>();
                break;
            case "AspirinApplicationChamber":
                Add(parent.transform, "application", -30f, 30f, -24f, 16f);
                break;
            default: throw new InvalidOperationException("Unexpected room scene: " + scene.name);
        }
    }

    private static RoomCameraZone2D Add(Transform parent, string id, float minX, float maxX, float minY, float maxY)
    {
        var zoneObject = new GameObject("CameraZone_" + id);
        zoneObject.transform.SetParent(parent, false);
        var activation = zoneObject.AddComponent<BoxCollider2D>();
        activation.offset = new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);
        activation.size = new Vector2(maxX - minX, maxY - minY);
        var boundsObject = new GameObject("VisibleWalls");
        boundsObject.transform.SetParent(zoneObject.transform, false);
        var walls = boundsObject.AddComponent<PolygonCollider2D>();
        walls.points = new[] { new Vector2(minX, minY), new Vector2(minX, maxY),
            new Vector2(maxX, maxY), new Vector2(maxX, minY) };
        var zone = zoneObject.AddComponent<RoomCameraZone2D>();
        zone.Configure(id, activation, walls);
        return zone;
    }

    private static Scene Open(string path, List<Scene> opened)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        if (scene.IsValid() && scene.isLoaded) return scene;
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        opened.Add(scene); return scene;
    }
}
