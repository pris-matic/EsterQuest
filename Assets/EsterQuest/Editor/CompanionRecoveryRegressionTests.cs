using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class CompanionRecoveryRegressionTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance |
        BindingFlags.NonPublic;

    private GameObject labmate;
    private GameObject routeObject;
    private GameObject wall;
    private GameObject player;
    private SimulationMode2D previousSimulation;
    private Rigidbody2D body;
    private BoxCollider2D solid;
    private FellowLabmateDirector2D director;
    private FellowLabmateRoute2D route;
    private NpcPatrol2D patrol;
    private FellowLabmateFollower2D follower;

    [SetUp]
    public void SetUp()
    {
        previousSimulation = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;

        labmate = new GameObject("Labmate");
        labmate.transform.position = new Vector3(-3f, 0f, 0f);
        solid = labmate.AddComponent<BoxCollider2D>();
        solid.size = Vector2.one;
        body = labmate.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        follower = labmate.AddComponent<FellowLabmateFollower2D>();
        patrol = labmate.AddComponent<NpcPatrol2D>();
        director = labmate.AddComponent<FellowLabmateDirector2D>();
        Invoke(follower, "Awake");
        Invoke(patrol, "Awake");

        routeObject = new GameObject("Current room route");
        BoxCollider2D bounds = routeObject.AddComponent<BoxCollider2D>();
        bounds.isTrigger = true;
        bounds.size = new Vector2(12f, 10f);
        Transform entry = new GameObject("Entry").transform;
        entry.SetParent(routeObject.transform);
        entry.position = new Vector3(-3f, 0f, 0f);
        Transform farWaypoint = new GameObject("Far waypoint").transform;
        farWaypoint.SetParent(routeObject.transform);
        farWaypoint.position = new Vector3(3f, 0f, 0f);
        route = routeObject.AddComponent<FellowLabmateRoute2D>();
        route.Configure("room2", "room2_level1", entry, bounds,
            new[] { farWaypoint, entry });

        wall = new GameObject("Wall across patrol line");
        wall.transform.position = new Vector3(-1f, 0f, 0f);
        wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 10f);
        player = new GameObject("Player");
        player.transform.position = new Vector3(3f, 0f, 0f);
        player.AddComponent<BoxCollider2D>().size = Vector2.one;

        SetField(director, "currentRoute", route);
        SetField(director, "patrol", patrol);
        SetField(director, "follower", follower);
        SetField(director, "player", player.transform);
        follower.Configure(player.transform, 2.2f, 3.6f);
        Physics2D.SyncTransforms();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(player);
        Object.DestroyImmediate(wall);
        Object.DestroyImmediate(routeObject);
        Object.DestroyImmediate(labmate);
        Physics2D.simulationMode = previousSimulation;
    }

    [Test]
    public void BlockedPatrolRecoversWithoutOverlappingWallOrPlayer()
    {
        Invoke(director, "ApplyMode", FellowLabmateMode.Roam);
        Tick(180, true);

        Assert.That(body.position.x, Is.GreaterThan(0f));
        Assert.That(route.Contains(body.position), Is.True);
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
        Assert.That(solid.Distance(player.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
    }

    [Test]
    public void PlayerBlockingPatrolMakesLabmateWalkAroundWithoutTeleporting()
    {
        wall.SetActive(false);
        player.tag = "Player";
        player.transform.position = new Vector3(-1f, 0f, 0f);
        Physics2D.SyncTransforms();
        Invoke(director, "ApplyMode", FellowLabmateMode.Roam);

        float largestStep = 0f;
        for (int tick = 0; tick < 300; tick++)
        {
            Vector2 before = body.position;
            Invoke(patrol, "FixedUpdate");
            Invoke(director, "FixedUpdate");
            Physics2D.Simulate(Time.fixedDeltaTime);
            largestStep = Mathf.Max(largestStep,
                Vector2.Distance(before, body.position));
            Assert.That(solid.Distance(player.GetComponent<Collider2D>())
                .isOverlapped, Is.False,
                $"The labmate crossed the player at tick {tick}.");
        }

        Assert.That(largestStep, Is.LessThan(0.15f),
            "Rerouting must use walking steps rather than relocation.");
        Assert.That(body.position.x, Is.GreaterThan(0.5f),
            "The labmate should get past a stationary player.");
    }

    [Test]
    public void RecoveryOnReturnLegKeepsReturnWaypoint()
    {
        body.position = new Vector2(3f, 0f);
        labmate.transform.position = body.position;
        player.transform.position = new Vector3(3f, 4f, 0f);
        Physics2D.SyncTransforms();
        Invoke(director, "ApplyMode", FellowLabmateMode.Roam);

        bool crossedWall = false;
        for (int tick = 0; tick < 300; tick++)
        {
            Invoke(patrol, "FixedUpdate");
            Invoke(director, "FixedUpdate");
            Physics2D.Simulate(Time.fixedDeltaTime);
            if (body.position.x < -2f)
            {
                crossedWall = true;
                break;
            }
        }

        Assert.That(crossedWall, Is.True,
            "The labmate should clear the wall on the return leg.");
        Assert.That(patrol.CurrentWaypoint,
            Is.EqualTo(new Vector2(-3f, 0f)),
            "Recovery must retain the return waypoint.");
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
    }

    [Test]
    public void HoldModeNeverRepositions()
    {
        Invoke(director, "ApplyMode", FellowLabmateMode.Hold);
        Tick(180, false);
        Assert.That(body.position, Is.EqualTo(new Vector2(-3f, 0f)));
    }

    [Test]
    public void Room6CompanionRoamsBeforeTheObjectiveIsCleared()
    {
        route.Configure("room6", "room6_level1", route.CompanionEntry,
            route.RoamingBounds, route.Waypoints);
        LevelProgressionManager progression =
            LevelProgressionManager.Instance;
        bool created = progression == null;
        GameObject progressObject = created
            ? new GameObject("Room 6 companion progress") : null;
        if (created)
            progression = progressObject.AddComponent<LevelProgressionManager>();
        string previousRoom = progression.State.currentRoomId;
        string previousLevel = progression.State.currentLevelId;
        try
        {
            progression.SetCurrentLocation("room6", "room6_level1");
            SetField(director, "boundProgression", progression);
            Assert.That(route.Validate(out string routeError), Is.True, routeError);
            director.RefreshForCurrentLocation(false);
            Assert.That(director.CurrentMode, Is.EqualTo(FellowLabmateMode.Roam),
                "The labmate should choose reachable points in the player's current station.");
            Assert.That(follower.IsFollowing, Is.False);
        }
        finally
        {
            if (created) Object.DestroyImmediate(progressObject);
            else progression.SetCurrentLocation(previousRoom, previousLevel);
        }
    }

    [Test]
    public void Room6RoamingTargetsTheStationContainingThePlayer()
    {
        GameObject chamber = new GameObject("Room6-AspirinApplicationChamber");
        Texture2D texture = new Texture2D(1, 1);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f), 1f);
        try
        {
            routeObject.transform.SetParent(chamber.transform);
            route.Configure("room6", "room6_level1", route.CompanionEntry,
                route.RoamingBounds, route.Waypoints);
            GameObject trial = new GameObject("Room6_ConnectedTrial");
            trial.transform.SetParent(chamber.transform);
            for (int number = 1; number <= 6; number++)
            {
                GameObject area = new GameObject("Station" + number + "Area");
                area.transform.SetParent(trial.transform);
                area.transform.position = new Vector2(number * 10f, 0f);
                area.transform.localScale = new Vector3(8f, 8f, 1f);
                area.AddComponent<SpriteRenderer>().sprite = sprite;
            }
            player.transform.position = new Vector2(20f, 0f);
            SpriteRenderer selected = (SpriteRenderer)
                typeof(FellowLabmateDirector2D).GetMethod("FindRoom6Station",
                    PrivateInstance).Invoke(director, null);
            Assert.That(selected.name, Is.EqualTo("Station2Area"));
            player.transform.position = new Vector2(50f, 0f);
            selected = (SpriteRenderer)
                typeof(FellowLabmateDirector2D).GetMethod("FindRoom6Station",
                    PrivateInstance).Invoke(director, null);
            Assert.That(selected.name, Is.EqualTo("Station5Area"));
        }
        finally
        {
            routeObject.transform.SetParent(null);
            Object.DestroyImmediate(chamber);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void Room6StallRecoveryNeverTeleportsAcrossTheGuideWall()
    {
        route.Configure("room6", "room6_level1", route.CompanionEntry,
            route.RoamingBounds, route.Waypoints);
        follower.RecordPlayerPosition(player.transform.position);
        Invoke(director, "ApplyMode", FellowLabmateMode.Follow);
        SetField(director, "stallWatchStarted", true);
        SetField(director, "stallAnchor", body.position);
        SetField(director, "stallGoal", new Vector2(3f, 0f));
        SetField(director, "stallReferenceDistance", 6f);
        SetField(director, "stallDuration", 2f);

        Vector2 before = body.position;
        Invoke(director, "RecoverIfStalled");
        Assert.That(body.position, Is.EqualTo(before),
            "A Room 6 blockage must cause rerouting, never a sudden relocation.");
    }

    [Test]
    public void OverlappedPuzzleObjectReleasesLabmateToNearbyOpenFloor()
    {
        wall.transform.position = body.position;
        wall.GetComponent<BoxCollider2D>().size =
            new Vector2(1.4f, 1.4f);
        Physics2D.SyncTransforms();
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.True);

        bool recovered = (bool)typeof(FellowLabmateDirector2D)
            .GetMethod("TryRecoverEmbedded", PrivateInstance)
            .Invoke(director, new object[] { body.position });
        Physics2D.SyncTransforms();
        Assert.That(recovered, Is.True);
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
        Assert.That(solid.Distance(player.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
        Assert.That(Vector2.Distance(body.position, new Vector2(-3f, 0f)),
            Is.LessThanOrEqualTo(3.2f));
    }

    [Test]
    public void Room6RoamTargetKeepsClearOfPlayerAndEControls()
    {
        GameObject control = new GameObject("Station control");
        try
        {
            control.transform.position = new Vector2(-1f, 2f);
            BoxCollider2D reach = control.AddComponent<BoxCollider2D>();
            reach.isTrigger = true;
            reach.size = new Vector2(1.6f, 1.6f);
            InteractableObject interactable = control.AddComponent<NpcInkInteractable>();
            Physics2D.SyncTransforms();
            MethodInfo check = typeof(FellowLabmateDirector2D).GetMethod(
                "IsRoamTargetClearOfActivity", PrivateInstance);
            Assert.That(check, Is.Not.Null);
            var controls = new[] { interactable };
            Assert.That(check.Invoke(director,
                new object[] { (Vector2)player.transform.position, controls }),
                Is.False, "The labmate should not wander onto the player.");
            Assert.That(check.Invoke(director,
                new object[] { (Vector2)control.transform.position, controls }),
                Is.False, "The labmate should not occupy an E target.");
            Assert.That(check.Invoke(director,
                new object[] { new Vector2(-4f, 4f), controls }),
                Is.True, "Open station floor should remain available.");
        }
        finally
        {
            Object.DestroyImmediate(control);
        }
    }

    [Test]
    public void DeepProcessFootprintOverlapFindsOpenFloorBeyondTheNearRings()
    {
        route.RoamingBounds.GetComponent<BoxCollider2D>().size =
            new Vector2(30f, 20f);
        wall.transform.position = body.position;
        wall.GetComponent<BoxCollider2D>().size = new Vector2(9f, 6f);
        Physics2D.SyncTransforms();
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.True);

        bool recovered = (bool)typeof(FellowLabmateDirector2D)
            .GetMethod("TryRecoverEmbedded", PrivateInstance)
            .Invoke(director, new object[] { body.position });
        Physics2D.SyncTransforms();
        Assert.That(recovered, Is.True);
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
        Assert.That(Vector2.Distance(body.position, new Vector2(-3f, 0f)),
            Is.LessThanOrEqualTo(16f));
    }

    [Test]
    public void BlockedFollowRecoversWithoutOverlappingPlayer()
    {
        follower.RecordPlayerPosition(player.transform.position);
        Invoke(director, "ApplyMode", FellowLabmateMode.Follow);
        Tick(180, false);

        Assert.That(body.position.x, Is.GreaterThan(0f));
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
        Assert.That(solid.Distance(player.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
    }

    [Test]
    public void RouteTravelRecoversTowardCurrentRoomEntry()
    {
        route.CompanionEntry.position = new Vector3(3f, 0f, 0f);
        Invoke(director, "ApplyMode", FellowLabmateMode.TravelToRoute);
        Tick(180, false);

        Assert.That(body.position.x, Is.GreaterThan(0f));
        Assert.That(route.Contains(body.position), Is.True);
        Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
            .isOverlapped, Is.False);
    }

    [Test]
    public void NoSafeRecoverySpotNeverPlacesLabmateInsideObstacle()
    {
        GameObject obstacle = new GameObject("Blocked recovery area");
        try
        {
            obstacle.transform.position = new Vector3(2.5f, 0f, 0f);
            obstacle.AddComponent<BoxCollider2D>().size =
                new Vector2(5f, 10f);
            Physics2D.SyncTransforms();
            Invoke(director, "ApplyMode", FellowLabmateMode.Roam);
            Tick(180, true);

            Assert.That(solid.Distance(obstacle.GetComponent<Collider2D>())
                .isOverlapped, Is.False);
            Assert.That(solid.Distance(wall.GetComponent<Collider2D>())
                .isOverlapped, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(obstacle);
        }
    }

    private void Tick(int count, bool runPatrol)
    {
        for (int index = 0; index < count; index++)
        {
            if (runPatrol)
                Invoke(patrol, "FixedUpdate");
            Invoke(director, "FixedUpdate");
            Physics2D.Simulate(Time.fixedDeltaTime);
        }
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, PrivateInstance);
        Assert.That(field, Is.Not.Null);
        field.SetValue(target, value);
    }

    private static void Invoke(object target, string name, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(name, PrivateInstance);
        Assert.That(method, Is.Not.Null);
        method.Invoke(target, args);
    }
}
