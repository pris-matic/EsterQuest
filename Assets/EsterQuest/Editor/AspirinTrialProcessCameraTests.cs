using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinTrialProcessCameraTests
{
    private readonly List<GameObject> suspendedRoots = new();
    private GameObject root;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private CinemachineCamera virtualCamera;
    private RoomCameraZoneBinder binder;
    private AspirinTrialController2D trial;
    private AspirinTrialProcessCamera2D processCamera;
    private AspirinTrialConveyor2D conveyor;

    [SetUp]
    public void SetUp()
    {
        for (int index = 0; index < SceneManager.sceneCount; index++)
            foreach (GameObject existingRoot in SceneManager.GetSceneAt(index).GetRootGameObjects())
                if (existingRoot.activeSelf)
                {
                    suspendedRoots.Add(existingRoot);
                    existingRoot.SetActive(false);
                }

        root = new GameObject("Room 6 process camera fixture");
        var progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        progress.SetCurrentLocation("room6", "room6_level1");

        var playerObject = Child("Player");
        playerObject.transform.position = new Vector3(16f, 0f);
        playerObject.AddComponent<Rigidbody2D>();
        player = playerObject.AddComponent<PlayerController>();
        typeof(PlayerController).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
        var interactionZone = Child("InteractionZone", playerObject.transform);
        interactionZone.AddComponent<CircleCollider2D>().isTrigger = true;
        interactor = interactionZone.AddComponent<PlayerInteractor2D>();

        var outputObject = Child("Main Camera");
        outputObject.tag = "MainCamera";
        Camera output = outputObject.AddComponent<Camera>();
        output.orthographic = true;
        output.aspect = 16f / 9f;

        var cameraObject = Child("PlayerCamera");
        virtualCamera = cameraObject.AddComponent<CinemachineCamera>();
        cameraObject.AddComponent<CinemachineConfiner2D>();
        binder = cameraObject.AddComponent<RoomCameraZoneBinder>();
        virtualCamera.Follow = player.transform;
        var lens = virtualCamera.Lens;
        lens.OrthographicSize = 6.5f;
        virtualCamera.Lens = lens;

        var zoneObject = Child("Room6 camera zone");
        var activation = zoneObject.AddComponent<BoxCollider2D>();
        activation.size = new Vector2(48f, 34f);
        var wallsObject = Child("VisibleWalls", zoneObject.transform);
        var walls = wallsObject.AddComponent<PolygonCollider2D>();
        walls.points = new[] {
            new Vector2(-24f, -17f), new Vector2(-24f, 17f),
            new Vector2(24f, 17f), new Vector2(24f, -17f)
        };
        zoneObject.AddComponent<RoomCameraZone2D>().Configure("room6", activation, walls);
        Physics2D.SyncTransforms();
        binder.EvaluatePlayerPosition();

        trial = Child("Trial").AddComponent<AspirinTrialController2D>();
        var routeObject = Child("Route");
        processCamera = routeObject.AddComponent<AspirinTrialProcessCamera2D>();
        processCamera.Configure(new Vector2(17f, 1.5f), new Vector2(18f, 12.5f));
        conveyor = routeObject.AddComponent<AspirinTrialConveyor2D>();
        conveyor.Configure(trial, processCamera, null, null, null);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        foreach (GameObject existingRoot in suspendedRoots)
            if (existingRoot != null) existingRoot.SetActive(true);
        suspendedRoots.Clear();
    }

    [Test]
    public void ViewControlLocksMovementAndInteractionUntilOverviewCloses()
    {
        Assert.That(trial.IsActiveRoom, Is.True);
        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo("room6"));

        conveyor.View();

        Assert.That(processCamera.IsOverview, Is.True);
        Assert.That(conveyor.IsCameraBusy, Is.True);
        Assert.That(player.IsMovementLocked, Is.True);
        Assert.That(interactor.IsInteractionLocked, Is.True);
        Assert.That(virtualCamera.Lens.OrthographicSize, Is.GreaterThan(6.5f));

        processCamera.EndOverview();

        Assert.That(processCamera.IsBusy, Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(virtualCamera.Follow, Is.EqualTo(player.transform));
        Assert.That(virtualCamera.Lens.OrthographicSize, Is.EqualTo(6.5f).Within(0.01f));
    }

    [Test]
    public void IncompleteSendReportsMissingFeedAndRestoresTheCamera()
    {
        Assert.That(trial.State.FedReaction, Is.Null);

        Assert.That(conveyor.Send(), Is.True);

        Assert.That(trial.LastNotice, Does.Contain("Feed").IgnoreCase);
        Assert.That(trial.State.CurrentJar, Is.Null);
        Assert.That(processCamera.IsBusy, Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(virtualCamera.Follow, Is.EqualTo(player.transform));
    }

    [Test]
    public void SendRefusesToRunWhenItCannotLockTheProcessCamera()
    {
        Camera.main.enabled = false;

        Assert.That(conveyor.Send(), Is.False);
        Assert.That(trial.LastNotice, Does.Contain("camera").IgnoreCase);
        Assert.That(trial.State.CurrentJar, Is.Null);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
    }

    private GameObject Child(string name, Transform parent = null)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent != null ? parent : root.transform);
        return child;
    }
}
