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
