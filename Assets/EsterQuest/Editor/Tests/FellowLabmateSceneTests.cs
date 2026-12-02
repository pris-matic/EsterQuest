using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Pathfinding;

public class FellowLabmateSceneTests
{
    private const string BootstrapPath =
        "Assets/EsterQuest/Scenes/Bootstrap.unity";
    private const string HubPath =
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const string HallPath =
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity";

    private readonly List<Scene> openedScenes = new List<Scene>();
    private Scene bootstrap;
    private Scene hub;
    private Scene hall;

    [SetUp]
    public void OpenScenes()
    {
        bootstrap = Open(BootstrapPath);
        hub = Open(HubPath);
        hall = Open(HallPath);
    }

    [TearDown]
    public void CloseScenes()
    {
        for (int index = openedScenes.Count - 1; index >= 0; index--)
        {
            Scene scene = openedScenes[index];
            if (scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    [Test]
    public void BootstrapContainsOneCompletePersistentLabmatePlaceholder()
    {
        FellowLabmateDirector2D[] directors =
            ComponentsInScene<FellowLabmateDirector2D>(bootstrap);
        Assert.That(directors, Has.Length.EqualTo(1));

        GameObject labmate = directors[0].gameObject;
        Assert.That(labmate.name, Is.EqualTo("FellowLabmate_Placeholder"));
        Assert.That(labmate.transform.parent.name,
            Is.EqualTo("PersistentGameRoot"));
        Assert.That(labmate.transform.position,
            Is.EqualTo(new Vector3(38f, -6.2f, 0f)));

        Assert.That(labmate.GetComponent<LabmateMistakeTracker>(), Is.Not.Null);
        Assert.That(labmate.GetComponent<FellowLabmateFollower2D>(), Is.Not.Null);
        Assert.That(labmate.GetComponent<NpcPatrol2D>(), Is.Not.Null);
        Assert.That(labmate.GetComponent<NpcInkInteractable>(), Is.Not.Null);

        Rigidbody2D body = labmate.GetComponent<Rigidbody2D>();
        Assert.That(body, Is.Not.Null);
        Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Kinematic));

        BoxCollider2D solid = labmate.GetComponent<BoxCollider2D>();
        Assert.That(solid, Is.Not.Null);
        Assert.That(solid.isTrigger, Is.False);
        Assert.That(solid.size, Is.EqualTo(Vector2.one));

        Transform talkZone = labmate.transform.Find("Interaction_Zone");
        Assert.That(talkZone, Is.Not.Null);
        Assert.That(talkZone.GetComponent<BoxCollider2D>().isTrigger, Is.True);
        Assert.That(labmate.transform.Find("Interaction_Indicator"), Is.Not.Null);

        SpriteRenderer reference = Find(hub, "SampleCrate_Alcohol")
            .GetComponent<SpriteRenderer>();
        SpriteRenderer placeholder = labmate.transform.Find("Body_Box")
            .GetComponent<SpriteRenderer>();
        Assert.That(placeholder.sprite?.name, Is.EqualTo("labmateSprite_0"));
        Assert.That(placeholder.sharedMaterial,
            Is.SameAs(reference.sharedMaterial));
        Assert.That(labmate.GetComponent<NpcSpriteAnimator2D>(), Is.Not.Null);
        Assert.That(placeholder.transform.localScale,
            Is.EqualTo(new Vector3(6f, 6f, 1f)));

        SerializedObject npc = new SerializedObject(
            labmate.GetComponent<NpcInkInteractable>());
        Assert.That(npc.FindProperty("speakerName").stringValue,
            Is.EqualTo("Fellow Labmate"));
        Assert.That(npc.FindProperty("inkKnot").stringValue,
            Is.EqualTo("fellow_labmate"));
        Assert.That(npc.FindProperty("autoStart").boolValue, Is.False);
    }

    [Test]
    public void BootstrapOwnsOnePersistentAStarAgent()
    {
        GameObject labmate = Find(bootstrap, "FellowLabmate_Placeholder");
        AstarPath astar = labmate.GetComponent<AstarPath>();
        Assert.That(astar, Is.Not.Null);
        Assert.That(astar.data.GetData(), Has.Length.GreaterThan(4),
            "Bootstrap needs a valid serialized empty graph archive; " +
            "a zero-byte archive logs a zip error in PlayMode.");
        Assert.That(labmate.GetComponent<Seeker>(), Is.Not.Null);
        Assert.That(labmate.GetComponent<AIPath>(), Is.Not.Null);
        Assert.That(labmate.GetComponent<FellowLabmateAStarNavigator2D>(),
            Is.Not.Null);
        Assert.That(ComponentsInScene<AstarPath>(bootstrap),
            Has.Length.EqualTo(1));
    }

    [Test]
    public void EachExistingRoomHasOneNavigationDescriptor()
    {
        AssertNavigationArea(hub);
        AssertNavigationArea(hall);
    }

    [Test]
    public void AllCurrentAreasHaveOneValidClearRoute()
    {
        AssertRoute(hub, "room1", "room1_level1");
        AssertRoute(hall, "room2", "room2_level0");
        AssertRoute(hall, "room2", "room2_level1");
        AssertRoute(hall, "room2", "room2_level2");
        AssertRoute(hall, "room2", "room2_level3");

        Assert.That(ComponentsInScene<FellowLabmateRoute2D>(hub),
            Has.Length.EqualTo(1));
        Assert.That(ComponentsInScene<FellowLabmateRoute2D>(hall),
            Has.Length.EqualTo(4));
    }

    [Test]
    public void HubLabmateRouteAndNavigationMatchThePlayableRoom()
    {
        FellowLabmateRoute2D route = Find(hub, "Route_room1_level1")
            .GetComponent<FellowLabmateRoute2D>();
        FellowLabmateNavigationArea2D navigation =
            ComponentsInScene<FellowLabmateNavigationArea2D>(hub)[0];
        RoomCameraZone2D cameraZone = Find(hub, "CameraZone_hub")
            .GetComponent<RoomCameraZone2D>();
        Vector3 mentorPosition = Find(hub,
            "Mentor_Introduction_Placeholder").transform.position;
        Vector3 labmateStart = Find(bootstrap,
            "FellowLabmate_Placeholder").transform.position;

        Assert.That(Vector3.Distance(route.CompanionEntry.position,
            mentorPosition), Is.LessThan(3f));
        Assert.That(labmateStart, Is.EqualTo(route.CompanionEntry.position));
        Assert.That(cameraZone.Contains(route.CompanionEntry.position),
            Is.True);
        foreach (Transform waypoint in route.Waypoints)
            Assert.That(cameraZone.Contains(waypoint.position), Is.True,
                waypoint.name);
        Assert.That(Mathf.Abs(navigation.Bounds.center.x -
            cameraZone.ActivationRegion.bounds.center.x),
            Is.LessThan(2f));
        Assert.That(navigation.Bounds.size.x,
            Is.LessThanOrEqualTo(cameraZone.VisibleWallBounds.bounds.size.x + 1f),
            "The hub navigation grid should end at the room walls.");
    }

    [Test]
    public void HubSpawnAndLabmateBeginNearTheMentor()
    {
        Assert.That(Find(bootstrap, "Player").transform.position,
            Is.EqualTo(new Vector3(38f, -4f, 0f)));
        Assert.That(Find(bootstrap, "Main Camera").transform.position,
            Is.EqualTo(new Vector3(38f, -4f, -10f)));
        Assert.That(Find(bootstrap, "PlayerCamera").transform.position,
            Is.EqualTo(new Vector3(38f, -4f, -10f)));
        Assert.That(Find(hub, "PlayerSpawn").transform.position,
            Is.EqualTo(new Vector3(30f, 0f, 0f)));

        Vector3 labmate = Find(
            bootstrap, "FellowLabmate_Placeholder").transform.position;
        Vector3 mentor = Find(
            hub, "Mentor_Introduction_Placeholder").transform.position;
        Assert.That(Vector3.Distance(labmate, mentor), Is.LessThan(3f));
    }

    [Test]
    public void HallAnalyzersHaveDistinctStableMistakeSources()
    {
        AssertMistakeSource("AnalyzerTable", "room2_l1_acid");
        AssertMistakeSource("AlcoholAnalyzerTable", "room2_l2_alcohol");
        AssertMistakeSource("CarboxylicAcidAnalyzerTable", "room2_l2_acid");
    }

    [Test]
    public void HallInitializesOnlyItsEntranceLocationOnSceneLoad()
    {
        LevelManager[] managers = ComponentsInScene<LevelManager>(hall);
        int initializers = 0;
        string initializedLevel = string.Empty;

        foreach (LevelManager manager in managers)
        {
            SerializedObject serialized = new SerializedObject(manager);
            SerializedProperty property =
                serialized.FindProperty("initializeOnStart");
            Assert.That(property, Is.Not.Null,
                "LevelManager needs explicit startup ownership.");
            if (property.boolValue)
            {
                initializers++;
                initializedLevel = manager.GetLevelId();
            }
        }

        Assert.That(initializers, Is.EqualTo(1));
        Assert.That(initializedLevel, Is.EqualTo("room2_level0"));
    }

    [TestCase("GateToLevel2", "room2_level1")]
    [TestCase("GateToLevel3", "room2_level2")]
    public void HallProgressionDoorHasAnUnlockableSolidCollider(
        string gateName, string requiredLevelId)
    {
        GameObject gate = Find(hall, gateName);
        Assert.That(gate, Is.Not.Null, gateName);

        BoxCollider2D barrier = gate.GetComponent<BoxCollider2D>();
        Assert.That(barrier, Is.Not.Null, gateName);
        Assert.That(barrier.isTrigger, Is.False, gateName);

        LevelGate levelGate = gate.GetComponent<LevelGate>();
        Assert.That(levelGate, Is.Not.Null,
            gateName + " must open when the preceding puzzle clears.");
        SerializedObject serialized = new SerializedObject(levelGate);
        Assert.That(serialized.FindProperty("requiredLevelId").stringValue,
            Is.EqualTo(requiredLevelId));
        Assert.That(serialized.FindProperty("doorCollider")
            .objectReferenceValue, Is.SameAs(barrier));
        SpriteRenderer doorArt = gate.transform.Find("WoodDoorArt")
            ?.GetComponent<SpriteRenderer>();
        Assert.That(doorArt, Is.Not.Null, gateName + " needs visible side-door art.");
        Assert.That(serialized.FindProperty("doorSprite")
            .objectReferenceValue, Is.SameAs(doorArt));
    }

    [TestCase("GateToLevel2", "room2_level1")]
    [TestCase("GateToLevel3", "room2_level2")]
    public void HallDoorOpensBeforeTheCompanionRefreshesItsPath(
        string gateName, string completedLevelId)
    {
        Assert.That(LevelProgressionManager.Instance == null, Is.True);
        var service = new GameObject("Hall gate progression test");
        LevelProgressionManager progression =
            service.AddComponent<LevelProgressionManager>();
        BoxCollider2D barrier = Find(hall, gateName)
            .GetComponent<BoxCollider2D>();
        LevelGate gate = barrier.GetComponent<LevelGate>();
        var flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;

        try
        {
            typeof(LevelProgressionManager).GetMethod("Awake", flags)
                .Invoke(progression, null);
            typeof(LevelGate).GetMethod("Start", flags)
                .Invoke(gate, null);
            Assert.That(barrier.enabled, Is.True);

            bool progressionPublished = false;
            progression.OnProgressionUpdated += () =>
            {
                progressionPublished = true;
                Assert.That(barrier.enabled, Is.False,
                    "The A* refresh observes this progression event; " +
                    "the doorway must already be open.");
            };

            progression.CompleteLevel(completedLevelId);
            Assert.That(progressionPublished, Is.True);
        }
        finally
        {
            typeof(LevelGate).GetMethod("OnDestroy", flags)
                .Invoke(gate, null);
            typeof(LevelProgressionManager).GetMethod("OnDestroy", flags)
                .Invoke(progression, null);
            UnityEngine.Object.DestroyImmediate(service);
            barrier.enabled = true;
        }
    }

    [Test]
    public void RoomTransitionMovesPlayerBeforePublishingActiveScene()
    {
        string source = File.ReadAllText(
            "Assets/EsterQuest/Scripts/Core/SceneFlowManager.cs");
        int movePlayer = source.IndexOf(
            "player.transform.position = spawnPoint.transform.position",
            System.StringComparison.Ordinal);
        int activateScene = source.IndexOf(
            "SceneManager.SetActiveScene(targetScene)",
            System.StringComparison.Ordinal);

        Assert.That(movePlayer, Is.GreaterThanOrEqualTo(0));
        Assert.That(activateScene, Is.GreaterThanOrEqualTo(0));
        Assert.That(movePlayer, Is.LessThan(activateScene),
            "The labmate's activeSceneChanged callback must see the " +
            "destination player position.");
    }

    private void AssertRoute(Scene scene, string roomId, string levelId)
    {
        FellowLabmateRoute2D matching = null;
        int count = 0;

        foreach (FellowLabmateRoute2D route in
            ComponentsInScene<FellowLabmateRoute2D>(scene))
        {
            if (route.Matches(roomId, levelId))
            {
                matching = route;
                count++;
            }
        }

        Assert.That(count, Is.EqualTo(1), $"Route {roomId}/{levelId}");
        Assert.That(matching.Validate(out string message),
            Is.True, message);
        Assert.That(matching.RoamingBounds.isTrigger, Is.True);

        var routePoints = new List<Transform>(matching.Waypoints) { matching.CompanionEntry };
        foreach (Transform point in routePoints)
        {
            foreach (Collider2D overlap in
                Physics2D.OverlapCircleAll(point.position, 0.45f))
            {
                if (overlap.gameObject.scene == scene && !overlap.isTrigger)
                {
                    Assert.Fail(
                        $"{matching.name}/{point.name} overlaps " +
                        $"solid collider {overlap.name}.");
                }
            }
        }
    }

    private static void AssertNavigationArea(Scene scene)
    {
        FellowLabmateNavigationArea2D[] areas =
            ComponentsInScene<FellowLabmateNavigationArea2D>(scene);
        Assert.That(areas, Has.Length.EqualTo(1), scene.name);
        Assert.That(areas[0].Validate(out string error), Is.True, error);
        Assert.That(areas[0].ObstacleMask.value, Is.Not.Zero);
    }

    private void AssertMistakeSource(string objectName, string expected)
    {
        GenericSampleAnalyzer analyzer = Find(hall, objectName)
            .GetComponent<GenericSampleAnalyzer>();
        Assert.That(analyzer, Is.Not.Null, objectName);
        SerializedObject serialized = new SerializedObject(analyzer);
        Assert.That(serialized.FindProperty("mistakeSourceId").stringValue,
            Is.EqualTo(expected));
    }

    private Scene Open(string path)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        if (scene.IsValid() && scene.isLoaded)
        {
            return scene;
        }

        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        openedScenes.Add(scene);
        return scene;
    }

    private static T[] ComponentsInScene<T>(Scene scene) where T : Component
    {
        var components = new List<T>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            components.AddRange(root.GetComponentsInChildren<T>(true));
        }

        return components.ToArray();
    }

    private static GameObject Find(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in
                root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                {
                    return child.gameObject;
                }
            }
        }

        Assert.Fail($"Scene {scene.name} is missing {objectName}.");
        return null;
    }
}
