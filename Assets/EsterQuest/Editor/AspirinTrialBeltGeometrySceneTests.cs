using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinTrialBeltGeometrySceneTests
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private static readonly string[] BeltNames = {
        "StarterToPreparationBelt", "PreparedFlaskBelt",
        "ReactionToIsolationBelt", "CrudeToWorkupBelt"
    };

    private Scene scene;
    private Transform room;
    private Transform trial;

    [SetUp]
    public void Open()
    {
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        room = scene.GetRootGameObjects().Single(item =>
            item.name == "Room6-AspirinApplicationChamber").transform;
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Physics2D.SyncTransforms();
    }

    [TearDown]
    public void Close()
    {
        if (scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void AllFourVisibleBeltSegmentsBlockPlayerAndLabmateBodies()
    {
        foreach (string name in BeltNames)
        {
            AspirinTrialHandoffBelt2D belt = Belt(name);
            Vector2[] points = belt.Waypoints;
            Assert.That(points, Is.Not.Null.And.Length.GreaterThanOrEqualTo(2), name);
            for (int index = 1; index < points.Length; index++)
            {
                Vector2 a = points[index - 1], b = points[index];
                Vector2 midpoint = (a + b) * 0.5f;
                Vector2 normal = Mathf.Abs(a.y - b.y) < 0.001f
                    ? Vector2.up : Vector2.right;
                BoxCollider2D[] solids = BeltSolids(belt);
                Assert.That(solids.Any(collider =>
                    collider.OverlapPoint(midpoint) &&
                    collider.bounds.size.x >=
                        (Mathf.Abs(a.x - b.x) < 0.001f ? 0.72f : 0f) &&
                    collider.bounds.size.y >=
                        (Mathf.Abs(a.y - b.y) < 0.001f ? 0.72f : 0f)),
                    Is.True, name + " segment " + index + " has no solid footprint");
                foreach (float radius in new[] { 0.35f, 0.5f })
                    Assert.That(Physics2D.CircleCastAll(midpoint + normal, radius,
                        -normal, 2f).Any(hit =>
                        hit.collider != null && solids.Contains(hit.collider)),
                        Is.True, name + " segment " + index +
                        " lets an actor cross");
            }
        }
    }

    [Test]
    public void OrthogonalTracksLeaveTheEastTurnAtLeastTwoPointFiveUnitsWide()
    {
        foreach (string name in BeltNames)
        {
            Vector2[] points = Belt(name).Waypoints;
            for (int index = 1; index < points.Length; index++)
            {
                Vector2 delta = points[index] - points[index - 1];
                Assert.That(Mathf.Abs(delta.x) < 0.001f ||
                    Mathf.Abs(delta.y) < 0.001f, Is.True,
                    name + " has a diagonal segment");
                if (index < 2) continue;
                Vector2 previous = points[index - 1] - points[index - 2];
                Assert.That(Mathf.Abs(Vector2.Dot(previous.normalized,
                    delta.normalized)), Is.LessThan(0.001f),
                    name + " has a non-square corner");
            }
        }

        BoxCollider2D guide = trial.Find("Room6GuideWall")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D guard = trial.Find("Station4ProcessGuard")
            .GetComponent<BoxCollider2D>();
        float upperBeltLeft = EastBeltEdgeAt(0f);
        Assert.That(upperBeltLeft - guide.bounds.max.x,
            Is.GreaterThanOrEqualTo(2.5f));
        Assert.That(AspirinTrialRoomBuilder2D.East - guard.bounds.max.x,
            Is.GreaterThanOrEqualTo(4.5f));
        Transform doorway = room.Find("Room6StationRooms/Station3Doorway");
        Assert.That(doorway, Is.Not.Null);
        Vector2 door = doorway.position;
        AssertWalkingClear(door + Vector2.up * 2f, door + Vector2.down * 3f, 0.5f);
        for (float y = -5f; y >= -22f; y -= 1f)
            AssertStandingClear(new Vector2(36.2f, y), 0.5f);
    }

    [Test]
    public void ReceivingPortsAndFrontWalkingRouteStayAccessible()
    {
        AssertReceiverApproach("StarterToPreparationBelt", new Vector2(-14f, 5.2f));
        AssertReceiverApproach("PreparedFlaskBelt", new Vector2(12f, 5.2f));
        AssertReceiverApproach("ReactionToIsolationBelt", new Vector2(36.5f, -6.4f));
        AssertReceiverApproach("CrudeToWorkupBelt", new Vector2(3.5f, -18.7f));

        Vector2[] route = {
            new Vector2(36.2f, -21.5f), new Vector2(36.2f, -7.5f),
            new Vector2(6.7f, -7.5f), new Vector2(6.7f, -16.5f),
            new Vector2(-13f, -16.5f), new Vector2(-16f, -19f),
            new Vector2(-22f, -19f), new Vector2(-26.5f, -21.5f), new Vector2(-31f, -21.5f)
        };
        for (int index = 1; index < route.Length; index++)
            AssertWalkingClear(route[index - 1], route[index], 0.5f);
    }

    [Test]
    public void StationDoorwaysAllowRetriesWithoutCrossingTheBelts()
    {
        Transform layout = room.Find("Room6StationRooms");
        Assert.That(layout, Is.Not.Null);
        for (int index = 1; index <= 5; index++)
        {
            Transform opening = layout.Find("Station" + index + "Doorway");
            Assert.That(opening, Is.Not.Null);
            Vector2 direction = index == 3 ? Vector2.up : Vector2.right;
            Vector2 center = opening.position;
            AssertWalkingClear(center - direction * 1.5f, center + direction * 1.5f, 0.5f);
            AssertWalkingClear(center + direction * 1.5f, center - direction * 1.5f, 0.5f);
        }

        string[] hatches = { "StarterBeltHatch", "PreparationBeltHatch", "ReactionBeltHatch", "CrudeBeltHatch" };
        for (int index = 0; index < hatches.Length; index++)
        {
            var barrier = layout.Find(hatches[index])?.GetComponent<BoxCollider2D>();
            Assert.That(barrier, Is.Not.Null);
            Assert.That(barrier.enabled && !barrier.isTrigger, Is.True);
            Assert.That(BeltSolids(Belt(BeltNames[index])).Any(track => track.OverlapPoint(barrier.transform.position)),
                Is.True, hatches[index] + " must frame the existing track.");
        }
    }

    [Test]
    public void RuntimeRefreshDoesNotDuplicateOrLoseSolidTrackSegments()
    {
        int[] before = BeltNames.Select(name => BeltSolids(Belt(name)).Length).ToArray();
        AspirinTrialRoomBuilder2D.RefreshExistingWayfinding(room, trial);
        AspirinTrialRoomBuilder2D.RefreshExistingWayfinding(room, trial);
        Physics2D.SyncTransforms();
        for (int index = 0; index < BeltNames.Length; index++)
        {
            AspirinTrialHandoffBelt2D belt = Belt(BeltNames[index]);
            Assert.That(BeltSolids(belt).Length, Is.EqualTo(before[index]),
                BeltNames[index] + " duplicated its geometry");
            Assert.That(before[index], Is.EqualTo(belt.Waypoints.Length - 1));
        }
    }

    private AspirinTrialHandoffBelt2D Belt(string name)
    {
        AspirinTrialHandoffBelt2D belt = trial.Find(name)
            ?.GetComponent<AspirinTrialHandoffBelt2D>();
        Assert.That(belt, Is.Not.Null, name);
        return belt;
    }

    private static BoxCollider2D[] BeltSolids(AspirinTrialHandoffBelt2D belt) =>
        belt.GetComponentsInChildren<BoxCollider2D>(true)
            .Where(collider => collider.enabled && !collider.isTrigger &&
                collider.gameObject.activeInHierarchy).ToArray();

    private float EastBeltEdgeAt(float y) =>
        BeltNames.SelectMany(name => BeltSolids(Belt(name)))
            .Where(collider => collider.bounds.min.y <= y &&
                collider.bounds.max.y >= y && collider.bounds.min.x > 34f)
            .Select(collider => collider.bounds.min.x).DefaultIfEmpty(float.PositiveInfinity)
            .Min();

    private void AssertReceiverApproach(string name, Vector2 stance)
    {
        Transform receiver = trial.Find(name + "/ReceivingEnd");
        Assert.That(receiver, Is.Not.Null, name + " receiver is missing");
        Assert.That(Vector2.Distance(stance, receiver.position),
            Is.LessThanOrEqualTo(1.8f), name + " receiver is too far from its approach");
        AssertStandingClear(stance, 0.5f);
    }

    private void AssertStandingClear(Vector2 point, float radius)
    {
        Collider2D[] blocked = Physics2D.OverlapCircleAll(point, radius)
            .Where(IsRoomSolid).ToArray();
        Assert.That(blocked, Is.Empty,
            "No actor-sized standing space at " + point + ": " +
            string.Join(", ", blocked.Select(item => item.name)));
    }

    private void AssertWalkingClear(Vector2 from, Vector2 to, float radius)
    {
        Vector2 displacement = to - from;
        Collider2D[] blocked = Physics2D.CircleCastAll(from, radius,
                displacement.normalized, displacement.magnitude)
            .Select(hit => hit.collider).Where(IsRoomSolid).Distinct().ToArray();
        Assert.That(blocked, Is.Empty,
            "Walking route " + from + " → " + to + " is blocked by " +
            string.Join(", ", blocked.Select(item => item.name)));
    }

    private bool IsRoomSolid(Collider2D collider) => collider != null &&
        collider.enabled && collider.gameObject.activeInHierarchy &&
        !collider.isTrigger && collider.gameObject.scene == scene;
}
