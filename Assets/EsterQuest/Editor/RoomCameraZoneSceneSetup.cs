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
                // Keep the view inside this room while leaving the north
                // door's complete frame and a strip of wall above it visible.
                // The visible hub is under Room1-Introduction_Hub at world x=30.
                // Allow for RoomCameraViewportClamp2D's 0.2-unit inset so the
                // dark outer pixels of both side-wall sprites stay on screen.
                Add(parent.transform, "hub", 14.3f, 45.7f, -10f, 11.75f);
                break;
            case "FunctionalGroupHall":
                // The arrival staging area sits east of the first puzzle.
                // Activation follows the physical doorway. The visible bounds
                // include the destination wall face but stop at the outer art
                // edge after the output camera's 0.2-unit inset. The shared
                // wall belongs to the lower bay as its north face; the upper
                // bay begins beyond that face.
                Add(parent.transform, "room2_0", 34.5f, 56f, 17f, 32f,
                    34.5f, 55.3875f, 17.61f, 34.7f);
                Add(parent.transform, "room2_1", 14f, 34.5f, 17f, 32f,
                    14.6125f, 34.5f, 17.61f, 34.7f);
                Add(parent.transform, "room2_2", 14f, 32.5f, 32f, 51f,
                    14.6125f, 32.5f, 34.3f, 52.5281f);
                Add(parent.transform, "room2_3", 32.5f, 56f, 32f, 51f,
                    32.5f, 55.3875f, 34.3f, 52.5281f);
                break;
            case "EsterificationChambers":
                float margin = Room3LayoutGeometry.CameraMargin;
                float south = Room3LayoutGeometry.SouthEdge - margin;
                float north = Room3LayoutGeometry.NorthEdge + margin;
                Add(parent.transform, "room3_1", -margin,
                    Room3LayoutGeometry.FirstGateX, south, north);
                Add(parent.transform, "room3_2",
                    Room3LayoutGeometry.FirstGateX,
                    Room3LayoutGeometry.SecondGateX, south, north);
                Add(parent.transform, "room3_3",
                    Room3LayoutGeometry.SecondGateX,
                    Room3LayoutGeometry.ExitX + margin, south, north);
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
                if (Array.Exists(scene.GetRootGameObjects(), root =>
                    root.transform.Find(Room6StationRoomsSetup.LayoutName) != null))
                {
                    for (int index = 0; index < Room6StationRoomsSetup.Stations.Length; index++)
                    {
                        Rect chamber = Room6StationRoomsSetup.Stations[index];
                        bool upper = index < 3;
                        Add(parent.transform, "room6_station" + (index + 1),
                            chamber.xMin, chamber.xMax, chamber.yMin, chamber.yMax,
                            chamber.xMin - 0.45f, chamber.xMax + 0.45f,
                            chamber.yMin - 0.15f, chamber.yMax + (upper ? 2.64f : 0.60f));
                    }
                }
                else
                    Add(parent.transform, "application", AspirinTrialRoomBuilder2D.West,
                        AspirinTrialRoomBuilder2D.East, AspirinTrialRoomBuilder2D.South, AspirinTrialRoomBuilder2D.North);
                break;
            default: throw new InvalidOperationException("Unexpected room scene: " + scene.name);
        }
    }

    private static RoomCameraZone2D Add(Transform parent, string id,
        float minX, float maxX, float minY, float maxY)
    {
        return Add(parent, id, minX, maxX, minY, maxY,
            minX, maxX, minY, maxY);
    }

    private static RoomCameraZone2D Add(Transform parent, string id,
        float minX, float maxX, float minY, float maxY,
        float visibleMinX, float visibleMaxX,
        float visibleMinY, float visibleMaxY)
    {
        var zoneObject = new GameObject("CameraZone_" + id);
        zoneObject.transform.SetParent(parent, false);
        var activation = zoneObject.AddComponent<BoxCollider2D>();
        activation.offset = new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);
        activation.size = new Vector2(maxX - minX, maxY - minY);
        var boundsObject = new GameObject("VisibleWalls");
        boundsObject.transform.SetParent(zoneObject.transform, false);
        var walls = boundsObject.AddComponent<PolygonCollider2D>();
        walls.points = new[] {
            new Vector2(visibleMinX, visibleMinY),
            new Vector2(visibleMinX, visibleMaxY),
            new Vector2(visibleMaxX, visibleMaxY),
            new Vector2(visibleMaxX, visibleMinY) };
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
