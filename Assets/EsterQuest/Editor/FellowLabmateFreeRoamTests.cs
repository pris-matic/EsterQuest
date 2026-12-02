using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Pathfinding;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class FellowLabmateFreeRoamTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance |
        BindingFlags.NonPublic;

    [TestCase("room1", "room1_level1", "hub")]
    [TestCase("room2", "room2_level0", "room2_0")]
    [TestCase("room2", "room2_level2", "room2_2")]
    [TestCase("room3", "room3_level0", "room3_1")]
    [TestCase("room4", "room4_level0", "room4_1")]
    [TestCase("room4", "room4_level2", "room4_2")]
    [TestCase("room5", "room5_level2", "room5_2")]
    [TestCase("room6", "room6_level1", "application")]
    public void RoamingUsesTheCurrentCameraChamber(
        string roomId, string levelId, string expected)
    {
        Assert.That(FellowLabmateDirector2D.RoamZoneIdForLevel(
            roomId, levelId), Is.EqualTo(expected));
    }

    [Test]
    public void FreeRoamUsesTheFullChamberInsteadOfTheOldPatrolStrip()
    {
        var labmate = new GameObject("Labmate free roam test");
        var routeObject = new GameObject("Room 4 route");
        var zoneObject = new GameObject("Room 4 camera zone");
        try
        {
            labmate.AddComponent<Rigidbody2D>();
            labmate.AddComponent<Seeker>();
            labmate.AddComponent<AIPath>();
            var navigator =
                labmate.AddComponent<FellowLabmateAStarNavigator2D>();
            var patrol = labmate.AddComponent<NpcPatrol2D>();
            var follower = labmate.AddComponent<FellowLabmateFollower2D>();
            var director = labmate.AddComponent<FellowLabmateDirector2D>();

            var strip = routeObject.AddComponent<BoxCollider2D>();
            strip.isTrigger = true;
            strip.size = new Vector2(12f, 2f);
            Transform entry = new GameObject("Entry").transform;
            entry.SetParent(routeObject.transform);
            entry.localPosition = Vector3.zero;
            var route = routeObject.AddComponent<FellowLabmateRoute2D>();
            route.Configure("room4", "room4_level1", entry, strip,
                new[] { entry, entry });

            var chamber = zoneObject.AddComponent<BoxCollider2D>();
            chamber.size = new Vector2(20f, 20f);
            zoneObject.AddComponent<RoomCameraZone2D>().Configure(
                "room4_1", chamber, null);

            Set(director, "currentRoute", route);
            Set(director, "patrol", patrol);
            Set(director, "follower", follower);
            Set(director, "navigator", navigator);
            var zone = (Collider2D)typeof(FellowLabmateDirector2D)
                .GetMethod("FindRoamZone", PrivateInstance)
                .Invoke(director, null);
            Assert.That(zone, Is.SameAs(chamber));
            Assert.That(zone.bounds.size.y,
                Is.GreaterThan(strip.bounds.size.y * 5f));

            typeof(FellowLabmateDirector2D).GetMethod(
                "ApplyMode", PrivateInstance).Invoke(director,
                new object[] { FellowLabmateMode.Roam });
            Assert.That(patrol.enabled, Is.False);
            Assert.That(navigator.MovementEnabled, Is.True);
        }
        finally
        {
            Object.DestroyImmediate(labmate);
            Object.DestroyImmediate(routeObject);
            Object.DestroyImmediate(zoneObject);
        }
    }

    [UnityTest]
    public IEnumerator FreeRoamCanSelectReachableFloorOutsidePatrolStrip()
    {
        yield return new EnterPlayMode();
        Scene original = SceneManager.GetActiveScene();
        Scene room = SceneManager.CreateScene("Free roam chamber test");
        SceneManager.SetActiveScene(room);
        var routeObject = new GameObject("Route");
        var zoneObject = new GameObject("Camera zone");
        var areaObject = new GameObject("Navigation area");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            routeObject.transform.position = new Vector2(0f, -8f);
            var strip = routeObject.AddComponent<BoxCollider2D>();
            strip.isTrigger = true;
            strip.size = new Vector2(12f, 2f);
            Transform entry = new GameObject("Entry").transform;
            entry.SetParent(routeObject.transform);
            entry.localPosition = Vector3.zero;
            var route = routeObject.AddComponent<FellowLabmateRoute2D>();
            route.Configure("room4", "room4_level1", entry, strip,
                new[] { entry, entry });

            var chamber = zoneObject.AddComponent<BoxCollider2D>();
            chamber.size = new Vector2(20f, 20f);
            zoneObject.AddComponent<RoomCameraZone2D>().Configure(
                "room4_1", chamber, null);
            var area = areaObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(20f, 20f);
            areaObject.AddComponent<FellowLabmateNavigationArea2D>()
                .Configure(area, 0.5f, 1 << 8);

            labmate.transform.position = entry.position;
            labmate.AddComponent<BoxCollider2D>().size = Vector2.one;
            labmate.AddComponent<Rigidbody2D>().bodyType =
                RigidbodyType2D.Kinematic;
            labmate.AddComponent<AstarPath>();
            labmate.AddComponent<Seeker>();
            labmate.AddComponent<AIPath>();
            var navigator =
                labmate.AddComponent<FellowLabmateAStarNavigator2D>();
            var director = labmate.AddComponent<FellowLabmateDirector2D>();
            Set(director, "currentRoute", route);
            Set(director, "navigator", navigator);
            Assert.That(navigator.ScanForScene(room), Is.True);

            MethodInfo sample = typeof(FellowLabmateDirector2D).GetMethod(
                "TryChooseFreeRoamTarget", PrivateInstance);
            bool sampledOutsideStrip = false;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                object[] arguments = { Vector2.zero };
                Assert.That((bool)sample.Invoke(director, arguments), Is.True);
                Vector2 point = (Vector2)arguments[0];
                Assert.That(chamber.OverlapPoint(point), Is.True);
                Assert.That(navigator.IsReachable(entry.position, point),
                    Is.True);
                sampledOutsideStrip |= !strip.OverlapPoint(point);
            }
            Assert.That(sampledOutsideStrip, Is.True,
                "The labmate must be able to pick floor outside the " +
                "two-waypoint patrol strip.");
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            Object.Destroy(labmate);
            Object.Destroy(routeObject);
            Object.Destroy(zoneObject);
            Object.Destroy(areaObject);
        }
        yield return SceneManager.UnloadSceneAsync(room);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StalledLabmateRefreshesPathAfterPuzzleObstacleMoves()
    {
        yield return new EnterPlayMode();
        Scene original = SceneManager.GetActiveScene();
        Scene room = SceneManager.CreateScene("Moved apparatus navigation test");
        SceneManager.SetActiveScene(room);
        var routeObject = new GameObject("Route");
        var areaObject = new GameObject("Navigation area");
        var obstacle = new GameObject("Moved apparatus");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            var routeBounds = routeObject.AddComponent<BoxCollider2D>();
            routeBounds.isTrigger = true;
            routeBounds.size = new Vector2(20f, 20f);
            Transform entry = new GameObject("Entry").transform;
            entry.SetParent(routeObject.transform);
            var route = routeObject.AddComponent<FellowLabmateRoute2D>();
            route.Configure("room4", "room4_level2", entry, routeBounds,
                new[] { entry });

            var areaBounds = areaObject.AddComponent<BoxCollider2D>();
            areaBounds.isTrigger = true;
            areaBounds.size = new Vector2(20f, 20f);
            areaObject.AddComponent<FellowLabmateNavigationArea2D>()
                .Configure(areaBounds, 0.5f, 1 << 8);
            obstacle.layer = 8;
            obstacle.transform.position = new Vector2(-4f, 0f);
            obstacle.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);

            labmate.AddComponent<BoxCollider2D>().size = Vector2.one;
            labmate.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            labmate.AddComponent<AstarPath>();
            labmate.AddComponent<Seeker>();
            labmate.AddComponent<AIPath>();
            var navigator = labmate.AddComponent<FellowLabmateAStarNavigator2D>();
            var follower = labmate.AddComponent<FellowLabmateFollower2D>();
            var director = labmate.AddComponent<FellowLabmateDirector2D>();
            Set(director, "currentRoute", route);
            Set(director, "navigator", navigator);
            Set(director, "follower", follower);
            typeof(FellowLabmateDirector2D).GetMethod("ApplyMode", PrivateInstance)
                .Invoke(director, new object[] { FellowLabmateMode.Roam });
            Assert.That(navigator.ScanForScene(room), Is.True);
            Assert.That(navigator.IsReachable(Vector2.zero, new Vector2(-4f, 0f)),
                Is.False, "The original apparatus position must block the graph.");

            obstacle.transform.position = new Vector2(2f, 0f);
            Physics2D.SyncTransforms();
            Set(director, "hasFreeRoamTarget", true);
            Set(director, "freeRoamTarget", new Vector2(5f, 0f));
            Set(director, "stallWatchStarted", true);
            Set(director, "stallAnchor", Vector2.zero);
            Set(director, "stallGoal", new Vector2(5f, 0f));
            Set(director, "stallReferenceDistance", 5f);
            Set(director, "stallDuration", 2f);
            typeof(FellowLabmateDirector2D).GetMethod("RecoverIfStalled", PrivateInstance)
                .Invoke(director, null);

            Assert.That(navigator.IsReachable(Vector2.zero, new Vector2(-4f, 0f)),
                Is.True, "Moving an apparatus should free its old path on the next stall recovery.");
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            Object.Destroy(labmate);
            Object.Destroy(obstacle);
            Object.Destroy(routeObject);
            Object.Destroy(areaObject);
        }
        yield return SceneManager.UnloadSceneAsync(room);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Room4GraphRoutesAroundChemistCAtTheCheckingTable()
    {
        yield return new EnterPlayMode();
        Scene original = SceneManager.GetActiveScene();
        Scene room = SceneManager.CreateScene("Room 4 chemist corridor test");
        SceneManager.SetActiveScene(room);
        var areaObject = new GameObject("Navigation area");
        var chemist = new GameObject("Senior Chemist C");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            var areaBounds = areaObject.AddComponent<BoxCollider2D>();
            areaBounds.isTrigger = true;
            areaBounds.size = new Vector2(20f, 12f);
            areaObject.AddComponent<FellowLabmateNavigationArea2D>()
                .Configure(areaBounds, 0.5f, 1 << 0);

            chemist.transform.position = Vector2.zero;
            chemist.AddComponent<BoxCollider2D>().size = new Vector2(1.5f, 1.5f);
            chemist.AddComponent<NpcInkInteractable>();
            chemist.AddComponent<Room4ChemistCPlacement2D>();

            labmate.transform.position = new Vector2(-4f, 0f);
            labmate.AddComponent<BoxCollider2D>().size = Vector2.one;
            labmate.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            labmate.AddComponent<AstarPath>();
            labmate.AddComponent<Seeker>();
            labmate.AddComponent<AIPath>();
            var navigator = labmate.AddComponent<FellowLabmateAStarNavigator2D>();
            Assert.That(navigator.ScanForScene(room), Is.True);
            Assert.That(navigator.IsReachable(labmate.transform.position,
                chemist.transform.position), Is.False,
                "The graph must not direct the labmate through C's solid body.");
            Assert.That(navigator.IsReachable(labmate.transform.position,
                new Vector2(4f, 0f)), Is.True,
                "The corridor should still have a route around C.");
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            Object.Destroy(labmate);
            Object.Destroy(chemist);
            Object.Destroy(areaObject);
        }
        yield return SceneManager.UnloadSceneAsync(room);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ChemistCTravelWaitsForLabmateBlockingTheCorridor()
    {
        yield return new EnterPlayMode();
        Scene original = SceneManager.GetActiveScene();
        Scene room = SceneManager.CreateScene("Chemist C travel collision test");
        SceneManager.SetActiveScene(room);
        var fixture = new GameObject("Chemist travel fixture");
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        bool createdProgress = progress == null;
        if (createdProgress)
            progress = fixture.AddComponent<LevelProgressionManager>();
        string previousRoom = progress.State.currentRoomId;
        string previousLevel = progress.State.currentLevelId;
        var chemistObject = new GameObject("Senior Chemist C");
        var blocker = new GameObject("Labmate in corridor");
        try
        {
            progress.SetCurrentLocation("room4", "room4_level1");
            DialogueBoxUI.Instance?.HideDialogue();
            Transform entrance = new GameObject("Entrance stand").transform;
            entrance.SetParent(fixture.transform);
            entrance.position = new Vector2(-5f, 0f);
            Transform first = new GameObject("First stand").transform;
            first.SetParent(fixture.transform);
            first.position = new Vector2(-3f, 0f);
            Transform second = new GameObject("Second stand").transform;
            second.SetParent(fixture.transform);
            second.position = new Vector2(24f, 0f);

            chemistObject.transform.position = first.position;
            var chemistBody = chemistObject.AddComponent<BoxCollider2D>();
            chemistBody.size = Vector2.one;
            chemistObject.AddComponent<Room4ChemistCPlacement2D>()
                .Configure(entrance, first, second);
            blocker.transform.position = new Vector2(-1f, 0f);
            var blockerBody = blocker.AddComponent<BoxCollider2D>();
            blockerBody.size = Vector2.one;

            yield return null; // Allow C to take the first checking position.
            progress.SetCurrentLocation("room4", "room4_level2");
            float deadline = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                Physics2D.SyncTransforms();
                Assert.That(chemistBody.Distance(blockerBody).isOverlapped, Is.False,
                    $"C must wait rather than walk through a labmate in the corridor. " +
                    $"C={chemistObject.transform.position}, blocker={blocker.transform.position}, " +
                    $"distance={chemistBody.Distance(blockerBody).distance}");
            }
            Assert.That(chemistObject.transform.position.x, Is.GreaterThan(-2.7f),
                "C should approach the obstruction before waiting.");
            blocker.transform.position = new Vector2(-1f, 4f);
            Physics2D.SyncTransforms();
            deadline = Time.realtimeSinceStartup + 8f;
            while (Vector2.Distance(chemistObject.transform.position,
                       second.position) > 0.1f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(Vector2.Distance(chemistObject.transform.position,
                second.position), Is.LessThan(0.1f),
                "C should resume travel after the labmate moves away.");
        }
        finally
        {
            if (!createdProgress)
                progress.SetCurrentLocation(previousRoom, previousLevel);
            SceneManager.SetActiveScene(original);
            Object.Destroy(chemistObject);
            Object.Destroy(blocker);
            Object.Destroy(fixture);
        }
        yield return SceneManager.UnloadSceneAsync(room);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Room4GraphKeepsRandomRoutesOffTheEntireHeaterRail()
    {
        yield return new EnterPlayMode();
        Scene original = SceneManager.GetActiveScene();
        Scene room = SceneManager.CreateScene("Room 4 heater rail navigation test");
        SceneManager.SetActiveScene(room);
        var areaObject = new GameObject("Navigation area");
        var railObject = new GameObject("Heater rail");
        var heater = new GameObject("Heater carriage");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            var area = areaObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(20f, 12f);
            areaObject.AddComponent<FellowLabmateNavigationArea2D>()
                .Configure(area, 0.5f, (1 << 0) | (1 << 3));
            var rail = railObject.AddComponent<BoxCollider2D>();
            rail.isTrigger = true;
            rail.size = new Vector2(8f, 1.4f);
            heater.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 1.2f);
            heater.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            heater.AddComponent<PushableObject>();
            heater.AddComponent<ReactionSetupHeaterCarriage2D>()
                .Configure(null, rail, new Vector2(-3f, 0f), new Vector2(3f, 0f));

            labmate.transform.position = new Vector2(0f, -4f);
            labmate.AddComponent<BoxCollider2D>().size = Vector2.one;
            labmate.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            labmate.AddComponent<AstarPath>();
            labmate.AddComponent<Seeker>();
            labmate.AddComponent<AIPath>();
            var navigator = labmate.AddComponent<FellowLabmateAStarNavigator2D>();
            Assert.That(navigator.ScanForScene(room), Is.True);
            Assert.That(navigator.IsReachable(labmate.transform.position,
                new Vector2(2f, 0f)), Is.False,
                "The empty stretch of moving-heater rail must be excluded from random paths.");
            Assert.That(navigator.IsReachable(labmate.transform.position,
                new Vector2(5f, 3f)), Is.True,
                "The labmate must still roam elsewhere in the chamber.");
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            Object.Destroy(labmate);
            Object.Destroy(heater);
            Object.Destroy(railObject);
            Object.Destroy(areaObject);
        }
        yield return SceneManager.UnloadSceneAsync(room);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LabmateMovesToNearbyClearFloorWhenRoom4HeaterOverlapsIt()
    {
        yield return new EnterPlayMode();
        Scene original = SceneManager.GetActiveScene();
        Scene room = SceneManager.CreateScene("Room 4 heater overlap test");
        SceneManager.SetActiveScene(room);
        var routeObject = new GameObject("Room 4 route");
        var areaObject = new GameObject("Navigation area");
        var railObject = new GameObject("Heater rail");
        var heater = new GameObject("Heater carriage");
        var labmate = new GameObject("Fellow labmate");
        try
        {
            var routeBounds = routeObject.AddComponent<BoxCollider2D>();
            routeBounds.isTrigger = true;
            routeBounds.size = new Vector2(20f, 12f);
            Transform entry = new GameObject("Entry").transform;
            entry.SetParent(routeObject.transform);
            var route = routeObject.AddComponent<FellowLabmateRoute2D>();
            route.Configure("room4", "room4_level1", entry, routeBounds,
                new[] { entry });
            var area = areaObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(20f, 12f);
            areaObject.AddComponent<FellowLabmateNavigationArea2D>()
                .Configure(area, 0.5f, (1 << 0) | (1 << 3));
            var rail = railObject.AddComponent<BoxCollider2D>();
            rail.isTrigger = true;
            rail.size = new Vector2(8f, 1.4f);
            var heaterBody = heater.AddComponent<BoxCollider2D>();
            heaterBody.size = new Vector2(1.8f, 1.2f);
            heater.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            heater.AddComponent<PushableObject>();
            heater.AddComponent<ReactionSetupHeaterCarriage2D>()
                .Configure(null, rail, new Vector2(-3f, 0f), new Vector2(3f, 0f));

            labmate.transform.position = new Vector2(-3f, 0f);
            var labmateBody = labmate.AddComponent<BoxCollider2D>();
            labmateBody.size = Vector2.one;
            labmate.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var follower = labmate.AddComponent<FellowLabmateFollower2D>();
            var director = labmate.AddComponent<FellowLabmateDirector2D>();
            Set(director, "currentRoute", route);
            Set(director, "follower", follower);
            Physics2D.SyncTransforms();
            Assert.That(labmateBody.Distance(heaterBody).isOverlapped, Is.True);
            typeof(FellowLabmateDirector2D).GetMethod("FixedUpdate", PrivateInstance)
                .Invoke(director, null);
            Physics2D.SyncTransforms();
            Assert.That(labmateBody.Distance(heaterBody).isOverlapped, Is.False,
                "A returning heater must not leave the labmate wedged inside it.");
            Assert.That(Vector2.Distance(labmate.transform.position,
                new Vector2(-3f, 0f)),
                Is.LessThan(3f), "Recovery should be a small local displacement.");
        }
        finally
        {
            SceneManager.SetActiveScene(original);
            Object.Destroy(labmate);
            Object.Destroy(heater);
            Object.Destroy(railObject);
            Object.Destroy(areaObject);
            Object.Destroy(routeObject);
        }
        yield return SceneManager.UnloadSceneAsync(room);
        yield return new ExitPlayMode();
    }

    private static void Set(object target, string field, object value)
    {
        typeof(FellowLabmateDirector2D).GetField(field, PrivateInstance)
            .SetValue(target, value);
    }
}
