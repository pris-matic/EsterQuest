using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RoomCameraFramingPlayModeTests
{
    [Test]
    public void IntroductionHubCameraZoneMatchesThePhysicalRoom()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            var renderers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true));
            Bounds floor = renderers.Single(item => item.name == "Floor" &&
                item.color.r > 0.9f).bounds;
            RoomCameraZone2D zone = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .Single(item => item.ZoneId == "hub");
            Bounds cameraBounds = zone.VisibleWallBounds.bounds;
            Assert.That(cameraBounds.min.x, Is.GreaterThanOrEqualTo(floor.min.x - 1f));
            Assert.That(cameraBounds.max.x, Is.LessThanOrEqualTo(floor.max.x + 1f));
            Assert.That(cameraBounds.min.y, Is.GreaterThanOrEqualTo(floor.min.y - 1f));
            Assert.That(cameraBounds.max.y, Is.LessThanOrEqualTo(floor.max.y + 2f));
            Transform spawn = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(item => item.CompareTag("PlayerSpawn"));
            Assert.That(zone.ActivationRegion.bounds.Contains(spawn.position), Is.True);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void PersistentRoomCameraHasFixedTopDownAimAndShortDepth()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
        try
        {
            var virtualCamera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<CinemachineCamera>(true))
                .Single(item => item.name == "PlayerCamera");
            Assert.That(virtualCamera.GetComponent<CinemachineRotationComposer>(), Is.Null);
            Assert.That(virtualCamera.transform.rotation, Is.EqualTo(Quaternion.identity));
            Assert.That(virtualCamera.Lens.FarClipPlane, Is.LessThanOrEqualTo(50f));

            var output = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Single(item => item.name == "Main Camera");
            Assert.That(output.orthographic, Is.True);
            Assert.That(output.farClipPlane, Is.LessThanOrEqualTo(50f));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void FunctionalGroupHallArrivalAndFirstPuzzleHaveSeparateCameraBounds()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity", OpenSceneMode.Additive);
        try
        {
            var zones = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .ToDictionary(zone => zone.ZoneId);
            Assert.That(zones.Keys, Is.EquivalentTo(new[] {
                "room2_0", "room2_1", "room2_2", "room2_3" }));
            Assert.That(zones["room2_0"].Contains(new Vector2(43f, 25f)), Is.True);
            Assert.That(zones["room2_1"].Contains(new Vector2(25f, 25f)), Is.True);
            Assert.That(zones["room2_1"].Contains(new Vector2(43f, 25f)), Is.False);
            Assert.That(zones["room2_1"].VisibleWallBounds.bounds.max.x,
                Is.LessThanOrEqualTo(34.5f));
            Assert.That(zones["room2_2"].VisibleWallBounds.bounds.max.y,
                Is.LessThanOrEqualTo(51f));
            Assert.That(zones["room2_2"].VisibleWallBounds.bounds.min.y,
                Is.GreaterThanOrEqualTo(32f));
            Assert.That(zones["room2_2"].VisibleWallBounds.bounds.max.x,
                Is.LessThanOrEqualTo(32.5f));
            Assert.That(zones["room2_3"].VisibleWallBounds.bounds.min.x,
                Is.GreaterThanOrEqualTo(32.5f));
            Assert.That(zones["room2_3"].VisibleWallBounds.bounds.min.y,
                Is.GreaterThanOrEqualTo(32f));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [UnityTest]
    public IEnumerator FunctionalGroupHallCameraFacesTheFloorAndFramesItsFirstChamber()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() => Object.FindAnyObjectByType<RoomCameraZoneBinder>()?.CurrentZone?.ZoneId == "hub");
        yield return null;
        yield return null;
        Scene hubScene = SceneManager.GetActiveScene();
        Bounds hubFloor = hubScene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Single(item => item.name == "Floor" && item.color.r > 0.9f).bounds;
        AssertViewportWithinBounds(Camera.main, hubFloor, 1f, "IntroductionHub arrival");

        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() => Object.FindAnyObjectByType<RoomCameraZoneBinder>()?.CurrentZone?.ZoneId == "room2_0");
        yield return null;
        yield return null;

        Camera output = Camera.main;
        var binder = Object.FindAnyObjectByType<RoomCameraZoneBinder>();
        var virtualCamera = binder.GetComponent<CinemachineCamera>();
        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo("room2_0"));
        string state = $"output position={output.transform.position}, rotation={output.transform.eulerAngles}, " +
            $"size={output.orthographicSize}, vcam position={virtualCamera.State.GetCorrectedPosition()}, " +
            $"vcam rotation={virtualCamera.State.GetCorrectedOrientation().eulerAngles}, " +
            $"zone={binder.CurrentZone.VisibleWallBounds.bounds}";
        Assert.That(Vector3.Dot(output.transform.forward, Vector3.forward), Is.GreaterThan(0.999f), state);
        Assert.That(output.orthographic, Is.True, state);
        Assert.That(output.orthographicSize, Is.LessThanOrEqualTo(6.51f), state);
        Assert.That(output.farClipPlane, Is.LessThanOrEqualTo(50.01f),
            "The 2D camera gizmo should end near the room instead of extending across the Scene view.");

        Bounds floor = GameObject.Find("Floor").GetComponent<SpriteRenderer>().bounds;
        AssertViewportWithinBounds(output, floor, 1f, state);

        var player = Object.FindAnyObjectByType<PlayerController>();
        yield return CheckChamber(player, binder, output, new Vector2(25f, 25f), "room2_1");
        Assert.That(binder.CurrentZone.VisibleWallBounds.bounds.max.x,
            Is.LessThanOrEqualTo(34.5f), "The 2-1 camera must not include arrival area 2-0.");
        yield return CheckChamber(player, binder, output, new Vector2(24f, 40f), "room2_2");
        yield return CheckChamber(player, binder, output, new Vector2(45f, 40f), "room2_3");

        SceneFlowManager.Instance.TransitionToRoom("EsterificationChambers");
        yield return WaitForScene("EsterificationChambers");
        InkDialogueController.Instance?.EndDialogue();
        yield return CheckChamber(player, binder, output, new Vector2(3f, 0f), "room3_1");
        yield return CheckChamber(player, binder, output, new Vector2(43f, 0f), "room3_2");
        yield return CheckChamber(player, binder, output, new Vector2(72f, 0f), "room3_3");

        SceneFlowManager.Instance.TransitionToRoom("ReactionSetupWing");
        yield return WaitForScene("ReactionSetupWing");
        InkDialogueController.Instance?.EndDialogue();
        yield return CheckChamber(player, binder, output, new Vector2(0f, 0f), "room4_1");
        yield return CheckChamber(player, binder, output, new Vector2(30f, 0f), "room4_2");
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckChamber(PlayerController player, RoomCameraZoneBinder binder,
        Camera output, Vector2 position, string expectedZone)
    {
        player.GetComponent<Rigidbody2D>().position = position;
        player.transform.position = position;
        Physics2D.SyncTransforms();
        binder.EvaluatePlayerPosition();
        yield return null;
        yield return null;
        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo(expectedZone));
        Bounds walls = binder.CurrentZone.VisibleWallBounds.bounds;
        Assert.That(Vector3.Dot(output.transform.forward, Vector3.forward), Is.GreaterThan(0.999f));
        Assert.That(output.orthographicSize * 2f * output.aspect,
            Is.LessThanOrEqualTo(walls.size.x + 0.01f));
        Assert.That(output.orthographicSize * 2f,
            Is.LessThanOrEqualTo(walls.size.y + 0.01f));
        AssertViewportWithinBounds(output, walls, 0.2f, expectedZone);
    }

    private static void AssertViewportWithinBounds(Camera output, Bounds bounds, float tolerance,
        string state)
    {
        foreach (Vector2 corner in new[] {
            new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(1f, 0f), new Vector2(1f, 1f) })
        {
            var ray = output.ViewportPointToRay(corner);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            Assert.That(plane.Raycast(ray, out float distance), Is.True, state);
            Vector3 point = ray.GetPoint(distance);
            Assert.That(point.x, Is.InRange(bounds.min.x - tolerance, bounds.max.x + tolerance), state);
            Assert.That(point.y, Is.InRange(bounds.min.y - tolerance, bounds.max.y + tolerance), state);
        }
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator WaitForScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
    }

    private static IEnumerator WaitFor(System.Func<bool> predicate)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!predicate() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(predicate(), Is.True, "Timed out waiting for the camera or introduction dialogue.");
    }
}
