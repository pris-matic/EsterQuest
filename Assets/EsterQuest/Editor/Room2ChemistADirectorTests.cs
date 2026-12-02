using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class Room2ChemistADirectorTests
{
    private static readonly BindingFlags PrivateInstance =
        BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void EntryMovesAToFirstBayAndClearingFirstPuzzleMovesAToSecondBay()
    {
        Assert.That(LevelProgressionManager.Instance, Is.Null);
        GameObject manager = new GameObject("Progression");
        GameObject actor = new GameObject("Senior Chemist A");
        GameObject points = new GameObject("Chemist route");
        try
        {
            LevelProgressionManager progression = CreateProgression(manager);
            progression.SetCurrentLocation("room2", "room2_level0");
            actor.AddComponent<BoxCollider2D>();
            Rigidbody2D body = actor.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            NpcInkInteractable npc = actor.AddComponent<NpcInkInteractable>();
            Room2ChemistADirector2D director =
                actor.AddComponent<Room2ChemistADirector2D>();
            Invoke(director, "Awake");
            Transform entrance = Point(points.transform, "Entrance", 0f);
            Transform first = Point(points.transform, "First bay", 10f);
            Transform second = Point(points.transform, "Second bay", 20f);
            director.Configure(npc, entrance, first, second,
                new[] { first }, new[] { second });
            Invoke(director, "Start");

            Assert.That(director.CurrentBay, Is.Zero);
            Assert.That(director.IsTraveling, Is.False);

            progression.SetCurrentLocation("room2", "room2_level1");
            director.RefreshForProgression();
            Assert.That(director.DestinationBay, Is.EqualTo(1));
            Assert.That(director.IsTraveling, Is.True);
            Step(director);
            Assert.That(director.CurrentBay, Is.EqualTo(1));
            Assert.That(actor.transform.position, Is.EqualTo(first.position));

            progression.CompleteLevel("room2_level1");
            director.RefreshForProgression();
            Assert.That(director.DestinationBay, Is.EqualTo(2));
            Step(director);
            Assert.That(director.CurrentBay, Is.EqualTo(2));
            Assert.That(actor.transform.position, Is.EqualTo(second.position));
        }
        finally
        {
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(points);
            DestroyProgression(manager);
        }
    }

    [Test]
    public void ClearingFirstPuzzleWhileAIsStillCrossingQueuesSecondBay()
    {
        Assert.That(LevelProgressionManager.Instance, Is.Null);
        GameObject manager = new GameObject("Progression");
        GameObject actor = new GameObject("Senior Chemist A");
        GameObject points = new GameObject("Chemist route");
        try
        {
            LevelProgressionManager progression = CreateProgression(manager);
            progression.SetCurrentLocation("room2", "room2_level0");
            actor.AddComponent<BoxCollider2D>();
            Rigidbody2D body = actor.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            NpcInkInteractable npc = actor.AddComponent<NpcInkInteractable>();
            Room2ChemistADirector2D director =
                actor.AddComponent<Room2ChemistADirector2D>();
            Invoke(director, "Awake");
            Transform entrance = Point(points.transform, "Entrance", 0f);
            Transform first = Point(points.transform, "First bay", 10f);
            Transform second = Point(points.transform, "Second bay", 20f);
            director.Configure(npc, entrance, first, second,
                new[] { first }, new[] { second });
            Invoke(director, "Start");

            progression.SetCurrentLocation("room2", "room2_level1");
            director.RefreshForProgression();
            progression.CompleteLevel("room2_level1");
            director.RefreshForProgression();
            Assert.That(director.DestinationBay, Is.EqualTo(2));

            Step(director);
            Assert.That(director.CurrentBay, Is.EqualTo(1));
            Step(director);
            Assert.That(director.CurrentBay, Is.EqualTo(2));
        }
        finally
        {
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(points);
            DestroyProgression(manager);
        }
    }

    [Test]
    public void ChemistATravelsAtTwoPointTwoFiveUnitsPerSecond()
    {
        Assert.That(LevelProgressionManager.Instance, Is.Null);
        GameObject manager = new GameObject("Progression");
        GameObject actor = new GameObject("Senior Chemist A");
        GameObject points = new GameObject("Chemist route");
        try
        {
            LevelProgressionManager progression = CreateProgression(manager);
            progression.SetCurrentLocation("room2", "room2_level0");
            NpcInkInteractable npc = actor.AddComponent<NpcInkInteractable>();
            Room2ChemistADirector2D director =
                actor.AddComponent<Room2ChemistADirector2D>();
            Invoke(director, "Awake");
            Transform entrance = Point(points.transform, "Entrance", 0f);
            Transform first = Point(points.transform, "First bay", 10f);
            Transform second = Point(points.transform, "Second bay", 20f);
            director.Configure(npc, entrance, first, second,
                new[] { first }, new[] { second });
            Invoke(director, "Start");

            progression.SetCurrentLocation("room2", "room2_level1");
            director.RefreshForProgression();
            typeof(Room2ChemistADirector2D).GetMethod(
                    "AdvanceTravel", PrivateInstance)
                .Invoke(director, new object[] { 1f });

            Assert.That(actor.transform.position.x,
                Is.EqualTo(2.25f).Within(0.001f));
        }
        finally
        {
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(points);
            DestroyProgression(manager);
        }
    }

    [Test]
    public void OccupiedStandMakesChemistAWalkToANearbySpotInsideTheFirstBay()
    {
        Assert.That(LevelProgressionManager.Instance, Is.Null);
        GameObject manager = new GameObject("Progression");
        GameObject actor = new GameObject("Senior Chemist A");
        GameObject points = new GameObject("Chemist route");
        GameObject blocker = new GameObject("Occupied stand");
        try
        {
            LevelProgressionManager progression = CreateProgression(manager);
            progression.SetCurrentLocation("room2", "room2_level0");
            actor.AddComponent<BoxCollider2D>().size = Vector2.one;
            Rigidbody2D body = actor.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            NpcInkInteractable npc = actor.AddComponent<NpcInkInteractable>();
            Room2ChemistADirector2D director =
                actor.AddComponent<Room2ChemistADirector2D>();
            Invoke(director, "Awake");
            Transform entrance = Point(points.transform, "Entrance", 49f);
            entrance.position = new Vector3(49f, 22f);
            Transform first = Point(points.transform, "First bay", 26f);
            first.position = new Vector3(26f, 27f);
            Transform second = Point(points.transform, "Second bay", 28f);
            second.position = new Vector3(28f, 39.5f);
            blocker.transform.position = first.position;
            BoxCollider2D occupied = blocker.AddComponent<BoxCollider2D>();
            occupied.size = Vector2.one;
            director.Configure(npc, entrance, first, second,
                new[] { first }, new[] { second });
            Invoke(director, "Start");
            progression.SetCurrentLocation("room2", "room2_level1");
            director.RefreshForProgression();
            Physics2D.SyncTransforms();

            WalkToFirstBay(director, actor);
            Assert.That(director.CurrentBay, Is.EqualTo(1));
            Assert.That(occupied.bounds.Intersects(
                actor.GetComponent<BoxCollider2D>().bounds), Is.False);
            Assert.That(director.HasClearedFirstPassage, Is.True);
        }
        finally
        {
            Object.DestroyImmediate(blocker);
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(points);
            DestroyProgression(manager);
        }
    }

    [Test]
    public void ChemistAWalksAroundAPersistentBlockerBeforeTheFirstBay()
    {
        Assert.That(LevelProgressionManager.Instance, Is.Null);
        GameObject manager = new GameObject("Progression");
        GameObject actor = new GameObject("Senior Chemist A");
        GameObject points = new GameObject("Chemist route");
        GameObject blocker = new GameObject("Blocking character");
        try
        {
            LevelProgressionManager progression = CreateProgression(manager);
            progression.SetCurrentLocation("room2", "room2_level0");
            actor.AddComponent<BoxCollider2D>().size = Vector2.one;
            actor.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            NpcInkInteractable npc = actor.AddComponent<NpcInkInteractable>();
            Room2ChemistADirector2D director =
                actor.AddComponent<Room2ChemistADirector2D>();
            Invoke(director, "Awake");
            Transform entrance = Point(points.transform, "Entrance", 46f);
            entrance.position = new Vector3(46f, 22f);
            Transform approach = Point(points.transform, "Approach", 46f);
            approach.position = new Vector3(46f, 25f);
            Transform first = Point(points.transform, "First bay", 26f);
            first.position = new Vector3(26f, 27f);
            Transform second = Point(points.transform, "Second bay", 28f);
            second.position = new Vector3(28f, 39.5f);
            blocker.transform.position = new Vector3(46f, 23.2f);
            blocker.AddComponent<BoxCollider2D>().size = Vector2.one;
            director.Configure(npc, entrance, first, second,
                new[] { approach, first }, new[] { second });
            Invoke(director, "Start");
            progression.SetCurrentLocation("room2", "room2_level1");
            director.RefreshForProgression();
            Physics2D.SyncTransforms();

            WalkToFirstBay(director, actor);
            Assert.That(director.CurrentBay, Is.EqualTo(1));
            Assert.That(director.IsTraveling, Is.False);
            Assert.That(actor.GetComponent<BoxCollider2D>().bounds.Intersects(
                blocker.GetComponent<BoxCollider2D>().bounds), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(blocker);
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(points);
            DestroyProgression(manager);
        }
    }

    private static void WalkToFirstBay(Room2ChemistADirector2D director,
        GameObject actor)
    {
        const float tick = 0.05f;
        var advance = typeof(Room2ChemistADirector2D).GetMethod(
            "AdvanceTravel", PrivateInstance);
        for (int i = 0; i < 360 && director.CurrentBay == 0; i++)
        {
            Vector2 previous = actor.transform.position;
            advance.Invoke(director, new object[] { tick });
            Assert.That(Vector2.Distance(previous, actor.transform.position),
                Is.LessThanOrEqualTo(0.12f), "Chemist A moved faster than walking.");
        }
        Physics2D.SyncTransforms();
    }

    private static Transform Point(Transform parent, string name, float x)
    {
        Transform point = new GameObject(name).transform;
        point.SetParent(parent);
        point.position = new Vector3(x, 0f);
        return point;
    }

    private static LevelProgressionManager CreateProgression(GameObject owner)
    {
        var progression = owner.AddComponent<LevelProgressionManager>();
        Invoke(progression, "Awake");
        return progression;
    }

    private static void DestroyProgression(GameObject owner)
    {
        if (owner == null) return;
        LevelProgressionManager progression =
            owner.GetComponent<LevelProgressionManager>();
        if (progression != null) Invoke(progression, "OnDestroy");
        Object.DestroyImmediate(owner);
    }

    private static void Step(Room2ChemistADirector2D director)
    {
        typeof(Room2ChemistADirector2D).GetMethod(
                "AdvanceTravel", PrivateInstance)
            .Invoke(director, new object[] { 100f });
    }

    private static void Invoke(object target, string method)
    {
        target.GetType().GetMethod(method, PrivateInstance)
            .Invoke(target, null);
    }
}
