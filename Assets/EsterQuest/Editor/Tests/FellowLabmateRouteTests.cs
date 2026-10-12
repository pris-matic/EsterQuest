using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FellowLabmateRouteTests
{
    private const BindingFlags PublicInstance =
        BindingFlags.Instance | BindingFlags.Public;
    private const BindingFlags PublicStatic =
        BindingFlags.Static | BindingFlags.Public;

    private Scene activeRouteScene;
    private Scene otherScene;
    private string activeSceneAssetPath;
    private Type routeType;
    private Type directorType;

    [SetUp]
    public void CreateScenes()
    {
        routeType = Type.GetType(
            "FellowLabmateRoute2D, Assembly-CSharp");
        directorType = Type.GetType(
            "FellowLabmateDirector2D, Assembly-CSharp");

        Assert.That(
            routeType,
            Is.Not.Null,
            "Stage 2 requires FellowLabmateRoute2D.");
        Assert.That(
            directorType,
            Is.Not.Null,
            "Stage 2 requires FellowLabmateDirector2D.");

        activeRouteScene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single);
        activeSceneAssetPath =
            $"Assets/__LabmateRouteTest_{Guid.NewGuid():N}.unity";
        Assert.That(
            EditorSceneManager.SaveScene(
                activeRouteScene,
                activeSceneAssetPath),
            Is.True);
        otherScene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Additive);
        SceneManager.SetActiveScene(activeRouteScene);
    }

    [TearDown]
    public void CloseScenes()
    {
        if ((otherScene.IsValid() && otherScene.isLoaded) ||
            (activeRouteScene.IsValid() && activeRouteScene.isLoaded))
        {
            // Switch scenes as a unit. Closing the last loaded test scene
            // individually leaves Unity with no scene and logs a warning.
            EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        if (!string.IsNullOrWhiteSpace(activeSceneAssetPath))
        {
            AssetDatabase.DeleteAsset(activeSceneAssetPath);
        }
    }

    [Test]
    public void SelectsTheMatchingRouteOnlyFromTheActiveScene()
    {
        Component expected = CreateValidRoute(
            activeRouteScene,
            "Active route",
            "room2",
            "room2_level1",
            Vector2.zero);
        Component wrongScene = CreateValidRoute(
            otherScene,
            "Wrong scene route",
            "room2",
            "room2_level1",
            new Vector2(20f, 20f));
        Component wrongLevel = CreateValidRoute(
            activeRouteScene,
            "Wrong level route",
            "room2",
            "room2_level2",
            new Vector2(10f, 10f));

        Array routes = Array.CreateInstance(routeType, 3);
        routes.SetValue(wrongScene, 0);
        routes.SetValue(wrongLevel, 1);
        routes.SetValue(expected, 2);

        MethodInfo select = directorType.GetMethod(
            "SelectRouteForLocation",
            PublicStatic);
        Assert.That(select, Is.Not.Null);

        object selected = select.Invoke(
            null,
            new object[] {
                routes,
                activeRouteScene,
                "room2",
                "room2_level1"
            });

        Assert.That(selected, Is.SameAs(expected));
    }

    [Test]
    public void RouteValidationRejectsAWaypointOutsideItsBounds()
    {
        Component route = CreateValidRoute(
            activeRouteScene,
            "Invalid route",
            "room2",
            "room2_level1",
            Vector2.zero,
            new Vector2(8f, 0f));
        MethodInfo validate = routeType.GetMethod("Validate", PublicInstance);
        Assert.That(validate, Is.Not.Null);

        object[] arguments = { null };
        bool isValid = (bool)validate.Invoke(route, arguments);

        Assert.That(isValid, Is.False);
        Assert.That((string)arguments[0], Does.Contain("Waypoint"));
    }

    [TestCase(true, true, true, true, "Follow")]
    [TestCase(true, true, false, true, "Follow")]
    [TestCase(true, true, false, false, "Roam")]
    [TestCase(true, false, true, false, "TravelToRoute")]
    [TestCase(true, false, false, false, "Roam")]
    [TestCase(false, true, true, true, "Roam")]
    [TestCase(false, false, true, true, "TravelToRoute")]
    [TestCase(false, false, false, true, "Roam")]
    public void ResolvesModeFromCompletionAndAreaChange(
        bool objectiveComplete,
        bool insideRoute,
        bool routeChangedWithinScene,
        bool playerInChamber,
        string expectedMode)
    {
        MethodInfo resolve = directorType.GetMethod(
            "ResolveMode",
            PublicStatic);
        Assert.That(resolve, Is.Not.Null);

        object mode = resolve.Invoke(
            null,
            new object[] {
                objectiveComplete,
                insideRoute,
                routeChangedWithinScene,
                playerInChamber
            });

        Assert.That(mode.ToString(), Is.EqualTo(expectedMode));
    }

    [Test]
    public void ClearedRoom3LabmateStaysInCurrentRouteWhenPlayerBacktracks()
    {
        var progressionObject = new GameObject("Room 3 progression");
        var player = new GameObject("Player");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            SceneManager.MoveGameObjectToScene(progressionObject,
                activeRouteScene);
            LevelProgressionManager progression = progressionObject
                .AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(progression, null);
            progression.SetCurrentLocation("room3", "room3_level2");
            progression.CompleteLevel("room3_level2");

            // Room 3 patrol routes occupy the lower strip, while the player
            // normally walks around y=0 in the same chamber.
            CreateValidRoute(activeRouteScene, "Current chamber",
                "room3", "room3_level2", new Vector2(0f, -7.5f));
            SceneManager.MoveGameObjectToScene(player, activeRouteScene);
            player.transform.position = Vector2.zero;
            SceneManager.MoveGameObjectToScene(labmate, activeRouteScene);
            labmate.transform.position = new Vector2(0f, -7.5f);
            labmate.AddComponent<Rigidbody2D>().bodyType =
                RigidbodyType2D.Kinematic;
            NpcPatrol2D patrol = labmate.AddComponent<NpcPatrol2D>();
            FellowLabmateFollower2D follower =
                labmate.AddComponent<FellowLabmateFollower2D>();
            FellowLabmateDirector2D director =
                labmate.AddComponent<FellowLabmateDirector2D>();
            director.Configure(player.transform, patrol, follower);
            Physics2D.SyncTransforms();
            typeof(FellowLabmateDirector2D).GetMethod("Start",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, null);
            Assert.That(director.CurrentMode,
                Is.EqualTo(FellowLabmateMode.Follow));

            player.transform.position = new Vector2(-6f, 0f);
            follower.RecordPlayerPosition(player.transform.position);
            typeof(FellowLabmateDirector2D).GetMethod("Update",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, null);
            Assert.That(director.CurrentMode,
                Is.EqualTo(FellowLabmateMode.Roam));
            Assert.That(follower.IsFollowing, Is.False);
            Assert.That(progression.State.currentLevelId,
                Is.EqualTo("room3_level2"));

            player.transform.position = Vector2.zero;
            follower.RecordPlayerPosition(player.transform.position);
            typeof(FellowLabmateDirector2D).GetMethod("Update",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, null);
            Assert.That(director.CurrentMode,
                Is.EqualTo(FellowLabmateMode.Follow));
            Assert.That(follower.IsFollowing, Is.True);
            Assert.That(follower.RecordedPositionCount, Is.EqualTo(1));
            Assert.That(follower.SelectCurrentTrailTarget(),
                Is.EqualTo(Vector2.zero));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(labmate);
            UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(progressionObject);
        }
    }

    [Test]
    public void WiderNextRouteDoesNotEndTravelBeforeCompanionEntry()
    {
        var progressionObject = new GameObject("Room 3 progression");
        var player = new GameObject("Player");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            SceneManager.MoveGameObjectToScene(progressionObject,
                activeRouteScene);
            LevelProgressionManager progression = progressionObject
                .AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(progression, null);
            progression.SetCurrentLocation("room3", "room3_level1");

            CreateValidRoute(activeRouteScene, "Previous chamber",
                "room3", "room3_level1", new Vector2(0f, -10f));
            FellowLabmateRoute2D nextRoute = (FellowLabmateRoute2D)
                CreateValidRoute(activeRouteScene, "Next chamber",
                    "room3", "room3_level2", new Vector2(4f, -10f));
            SceneManager.MoveGameObjectToScene(player, activeRouteScene);
            player.transform.position = new Vector2(4f, 0f);
            SceneManager.MoveGameObjectToScene(labmate, activeRouteScene);
            labmate.AddComponent<Rigidbody2D>().bodyType =
                RigidbodyType2D.Kinematic;
            NpcPatrol2D patrol = labmate.AddComponent<NpcPatrol2D>();
            FellowLabmateFollower2D follower =
                labmate.AddComponent<FellowLabmateFollower2D>();
            FellowLabmateDirector2D director =
                labmate.AddComponent<FellowLabmateDirector2D>();
            director.Configure(player.transform, patrol, follower);
            Physics2D.SyncTransforms();
            typeof(FellowLabmateDirector2D).GetMethod("Start",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(director, null);

            labmate.transform.position = new Vector2(2f, -10f);
            Physics2D.SyncTransforms();
            Assert.That(nextRoute.Contains(labmate.transform.position),
                Is.True, "The widened next route covers the old approach.");
            Assert.That(Vector2.Distance(labmate.transform.position,
                nextRoute.CompanionEntry.position), Is.GreaterThan(1f));

            progression.SetCurrentLocation("room3", "room3_level2");
            Assert.That(director.CurrentMode,
                Is.EqualTo(FellowLabmateMode.TravelToRoute),
                "The labmate should reach the next chamber's entry before " +
                "switching to patrol inside its broad roaming bounds.");

            director.RefreshForCurrentLocation(false);
            Assert.That(director.CurrentMode,
                Is.EqualTo(FellowLabmateMode.TravelToRoute),
                "Refreshing the same route must not cancel travel before " +
                "the labmate reaches its entry.");

            labmate.transform.position = nextRoute.CompanionEntry.position;
            Physics2D.SyncTransforms();
            director.RefreshForCurrentLocation(false);
            Assert.That(director.CurrentMode,
                Is.EqualTo(FellowLabmateMode.Roam),
                "The labmate should start the new patrol once it reaches " +
                "the current chamber's entry.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(labmate);
            UnityEngine.Object.DestroyImmediate(player);
            UnityEngine.Object.DestroyImmediate(progressionObject);
        }
    }

    [Test]
    public void LateLocationUpdateStillTeleportsToTheNewSceneEntry()
    {
        var progressionObject = new GameObject("Progression");
        SceneManager.MoveGameObjectToScene(
            progressionObject, activeRouteScene);
        LevelProgressionManager progression =
            progressionObject.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(progression, null);
        progression.SetCurrentLocation("room2", "room2_level0");

        var player = new GameObject("Player");
        SceneManager.MoveGameObjectToScene(player, activeRouteScene);
        player.transform.position = new Vector2(10f, 10f);

        var labmate = new GameObject("Fellow labmate");
        SceneManager.MoveGameObjectToScene(labmate, activeRouteScene);
        labmate.AddComponent<Rigidbody2D>().bodyType =
            RigidbodyType2D.Kinematic;
        NpcPatrol2D patrol = labmate.AddComponent<NpcPatrol2D>();
        FellowLabmateFollower2D follower =
            labmate.AddComponent<FellowLabmateFollower2D>();
        FellowLabmateDirector2D director =
            labmate.AddComponent<FellowLabmateDirector2D>();
        director.Configure(player.transform, patrol, follower);
        typeof(FellowLabmateDirector2D).GetMethod(
                "Start",
                BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(director, null);

        Component route = CreateValidRoute(
            activeRouteScene,
            "Late route",
            "room2",
            "room2_level0",
            new Vector2(3f, 4f));

        progression.SetCurrentLocation("room2", "room2_level0");

        Transform entry = (Transform)routeType.GetProperty(
                "CompanionEntry",
                PublicInstance)
            .GetValue(route);
        Assert.That(
            Vector2.Distance(labmate.transform.position, entry.position),
            Is.LessThan(0.001f),
            "A delayed LevelManager update must finish the room-entry " +
            "teleport instead of starting an across-room trail.");

        UnityEngine.Object.DestroyImmediate(labmate);
        UnityEngine.Object.DestroyImmediate(player);
        UnityEngine.Object.DestroyImmediate(progressionObject);
    }

    private Component CreateValidRoute(
        Scene scene,
        string name,
        string roomId,
        string levelId,
        Vector2 center,
        Vector2? secondWaypoint = null)
    {
        var routeObject = new GameObject(name);
        SceneManager.MoveGameObjectToScene(routeObject, scene);
        Component route = routeObject.AddComponent(routeType);

        Transform entry = CreateChild(routeObject, "Entry", center);
        GameObject boundsObject = new GameObject("Bounds");
        boundsObject.transform.SetParent(routeObject.transform);
        boundsObject.transform.position = center;
        BoxCollider2D bounds = boundsObject.AddComponent<BoxCollider2D>();
        bounds.isTrigger = true;
        bounds.size = new Vector2(6f, 6f);

        Transform first = CreateChild(
            routeObject,
            "Waypoint 1",
            center + Vector2.left);
        Transform second = CreateChild(
            routeObject,
            "Waypoint 2",
            secondWaypoint ?? center + Vector2.right);

        MethodInfo configure = routeType.GetMethod(
            "Configure",
            PublicInstance);
        Assert.That(configure, Is.Not.Null);

        Array waypointArray = Array.CreateInstance(typeof(Transform), 2);
        waypointArray.SetValue(first, 0);
        waypointArray.SetValue(second, 1);
        configure.Invoke(
            route,
            new object[] {
                roomId,
                levelId,
                entry,
                bounds,
                waypointArray
            });
        return route;
    }

    private static Transform CreateChild(
        GameObject parent,
        string name,
        Vector2 worldPosition)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform);
        child.transform.position = worldPosition;
        return child.transform;
    }
}

