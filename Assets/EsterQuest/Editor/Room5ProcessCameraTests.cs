using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room5ProcessCameraTests
{
    private GameObject root;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private CinemachineCamera virtualCamera;
    private RoomCameraZoneBinder binder;
    private Room5ProcessCamera2D processCamera;
    private Transform bay;
    private Camera outputCamera;
    private Texture2D artTexture;
    private Sprite artSprite;
    private readonly List<GameObject> suspendedRoots = new();

    [SetUp]
    public void SetUp()
    {
        // Camera.main and FindAnyObjectByType must only see this fixture's
        // camera/player, even when the editor has Bootstrap open.
        for (int index = 0; index < SceneManager.sceneCount; index++)
            foreach (GameObject existingRoot in SceneManager.GetSceneAt(index).GetRootGameObjects())
                if (existingRoot.activeSelf)
                {
                    suspendedRoots.Add(existingRoot);
                    existingRoot.SetActive(false);
                }
        root = new GameObject("Room 5 process camera fixture");

        var playerObject = new GameObject("Player");
        playerObject.transform.SetParent(root.transform);
        playerObject.transform.position = new Vector3(13f, -7f);
        playerObject.AddComponent<Rigidbody2D>();
        player = playerObject.AddComponent<PlayerController>();
        // Ordinary MonoBehaviours do not receive Awake in EditMode. Initialize
        // the same Rigidbody cache that movement locking uses during play.
        typeof(PlayerController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(player, null);
        var interactionZone = new GameObject("InteractionZone");
        interactionZone.transform.SetParent(playerObject.transform, false);
        interactionZone.AddComponent<CircleCollider2D>().isTrigger = true;
        interactor = interactionZone.AddComponent<PlayerInteractor2D>();

        var outputObject = new GameObject("Main Camera");
        outputObject.transform.SetParent(root.transform);
        outputObject.tag = "MainCamera";
        outputCamera = outputObject.AddComponent<Camera>();
        outputCamera.orthographic = true;
        outputCamera.aspect = 16f / 9f;

        var cameraObject = new GameObject("PlayerCamera");
        cameraObject.transform.SetParent(root.transform);
        virtualCamera = cameraObject.AddComponent<CinemachineCamera>();
        cameraObject.AddComponent<CinemachineConfiner2D>();
        binder = cameraObject.AddComponent<RoomCameraZoneBinder>();
        virtualCamera.Follow = player.transform;
        var lens = virtualCamera.Lens;
        lens.OrthographicSize = 6.5f;
        virtualCamera.Lens = lens;

        var zoneObject = new GameObject("Room5_1 camera zone");
        zoneObject.transform.SetParent(root.transform);
        var activation = zoneObject.AddComponent<BoxCollider2D>();
        activation.offset = new Vector2(3.75f, -1.5f);
        activation.size = new Vector2(28.5f, 28f);
        var wallsObject = new GameObject("VisibleWalls");
        wallsObject.transform.SetParent(zoneObject.transform);
        var walls = wallsObject.AddComponent<PolygonCollider2D>();
        walls.points = new[] {
            new Vector2(-10.5f, -15.5f), new Vector2(-10.5f, 12.5f),
            new Vector2(18f, 12.5f), new Vector2(18f, -15.5f)
        };
        zoneObject.AddComponent<RoomCameraZone2D>().Configure("room5_1", activation, walls);

        bay = new GameObject("Room5_Level1").transform;
        bay.SetParent(root.transform);
        var tracks = new GameObject("Track");
        tracks.transform.SetParent(bay);
        tracks.AddComponent<PurificationConveyorSegment2D>().Configure(
            PurificationPortId.SourceOut, PurificationPortId.CoolIn,
            new[] { new Vector2(-8f, -7.8f), new Vector2(15.5f, 6.3f) });

        Physics2D.SyncTransforms();
        binder.EvaluatePlayerPosition();
        processCamera = cameraObject.AddComponent<Room5ProcessCamera2D>();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        if (artSprite != null) Object.DestroyImmediate(artSprite);
        if (artTexture != null) Object.DestroyImmediate(artTexture);
        foreach (GameObject existingRoot in suspendedRoots)
            if (existingRoot != null) existingRoot.SetActive(true);
        suspendedRoots.Clear();
    }

    [Test]
    public void PlaybackLocksInputAndRestoresTheOriginalCameraAtCompletion()
    {
        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo("room5_1"));
        Assert.That(processCamera, Is.Not.Null);
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.right * 3f;

        Assert.That(processCamera.BeginPlayback(bay), Is.True);
        Assert.That(player.IsMovementLocked, Is.True);
        Assert.That(player.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
        Assert.That(interactor.IsInteractionLocked, Is.True);
        Assert.That(virtualCamera.Follow, Is.Not.Null);
        Assert.That(virtualCamera.Follow.gameObject.name,
            Is.EqualTo("Room 5 process camera focus"));
        Assert.That(virtualCamera.Lens.OrthographicSize, Is.GreaterThan(6.5f));

        processCamera.EndPlayback();

        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(virtualCamera.Follow, Is.EqualTo(player.transform));
        Assert.That(virtualCamera.Lens.OrthographicSize, Is.EqualTo(6.5f).Within(0.01f));
        Assert.That(processCamera.IsBusy, Is.False);
    }

    [Test]
    public void OverviewDoesNotStartPlaybackAndEndsOnExplicitExit()
    {
        Assert.That(processCamera.BeginOverview(bay), Is.True);
        Assert.That(processCamera.IsOverview, Is.True);
        Assert.That(player.IsMovementLocked, Is.True);
        Assert.That(processCamera.BeginPlayback(bay), Is.False);

        processCamera.EndOverview();

        Assert.That(processCamera.IsBusy, Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(virtualCamera.Follow, Is.EqualTo(player.transform));
    }

    [Test]
    public void LocksSurviveAnUnrelatedUiReenable()
    {
        Assert.That(processCamera.BeginPlayback(bay), Is.True);
        player.enabled = false;
        interactor.enabled = false;
        player.enabled = true;
        interactor.enabled = true;

        Assert.That(player.IsMovementLocked, Is.True);
        Assert.That(interactor.IsInteractionLocked, Is.True);

        processCamera.Cancel();
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
    }

    [Test]
    public void PlaybackDoesNotLockInputWithoutAnOutputCamera()
    {
        outputCamera.enabled = false;

        Assert.That(processCamera.BeginPlayback(bay), Is.False);
        Assert.That(player.IsMovementLocked, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(virtualCamera.Follow, Is.EqualTo(player.transform));
    }

    [Test]
    public void FindOrCreateDoesNotModifyAnEditModeScene()
    {
        Assert.That(Application.isPlaying, Is.False);
        Assert.That(Room5ProcessCamera2D.FindOrCreate(), Is.Null);
    }

    [Test]
    public void TemporaryFocusDoesNotChangeThePlayerSelectedCameraZone()
    {
        Assert.That(binder.BeginTemporaryFraming(), Is.True);
        binder.SetTemporaryFraming(new Vector2(40f, 0f), 7.5f);
        binder.EvaluatePlayerPosition();

        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo("room5_1"));

        binder.EndTemporaryFraming();
        Assert.That(virtualCamera.Follow, Is.EqualTo(player.transform));
        Assert.That(virtualCamera.Lens.OrthographicSize, Is.EqualTo(6.5f).Within(0.01f));
    }

    [Test]
    public void CrossingAnActivationGapKeepsTheLastWallBounds()
    {
        RoomCameraZone2D initialZone = binder.CurrentZone;
        Assert.That(initialZone, Is.Not.Null);
        player.transform.position = new Vector3(19f, -7f, 0f);
        Physics2D.SyncTransforms();

        binder.EvaluatePlayerPosition();

        Assert.That(binder.CurrentZone, Is.SameAs(initialZone),
            "A brief door gap must not release the camera confiner.");
        Assert.That(binder.GetComponent<CinemachineConfiner2D>().BoundingShape2D,
            Is.SameAs(initialZone.VisibleWallBounds));
    }

    [Test]
    public void InitialPositionInAnActivationGapUsesTheNearestChamber()
    {
        RoomCameraZone2D nearest = binder.CurrentZone;
        player.transform.position = new Vector3(19f, -7f, 0f);
        Physics2D.SyncTransforms();

        binder.RebindActiveScene();

        Assert.That(binder.CurrentZone, Is.SameAs(nearest));
        Assert.That(binder.GetComponent<CinemachineConfiner2D>().BoundingShape2D,
            Is.SameAs(nearest.VisibleWallBounds));
    }

    [Test]
    public void PlaybackFrameIncludesEquipmentArtBeyondTheFirstTrack()
    {
        artTexture = new Texture2D(1, 1);
        artSprite = Sprite.Create(artTexture, new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f), 1f);
        var equipment = new GameObject("EquipmentArtSlot");
        equipment.transform.SetParent(bay);
        equipment.transform.position = new Vector3(-9.2f, -3.5f);
        equipment.transform.localScale = new Vector3(2f, 1f, 1f);
        var art = equipment.AddComponent<SpriteRenderer>();
        art.sprite = artSprite;
        Physics2D.SyncTransforms();

        Assert.That(processCamera.BeginPlayback(bay), Is.True);
        float viewportLeft = virtualCamera.Follow.position.x -
            virtualCamera.Lens.OrthographicSize * outputCamera.aspect;

        Assert.That(viewportLeft, Is.LessThanOrEqualTo(art.bounds.min.x + 0.01f));
    }
}
