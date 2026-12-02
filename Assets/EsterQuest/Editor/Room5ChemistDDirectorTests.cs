using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class Room5ChemistDDirectorTests
{
    [Test]
    public void CatchUpRestoresNameLabelHiddenDuringTravel()
    {
        var root = new GameObject("Chemist D catch-up fixture");
        try
        {
            var progress = root.AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
            progress.SetCurrentLocation("room5", "room5_level1");

            Transform first = Stand(root.transform, "First stand", Vector3.zero);
            Transform second = Stand(root.transform, "Second stand", new Vector3(45f, -12f));
            var actor = new GameObject("SeniorChemistD");
            actor.transform.SetParent(root.transform);
            var label = new GameObject("NameLabel");
            label.transform.SetParent(actor.transform);
            var director = actor.AddComponent<Room5ChemistDDirector2D>();
            director.Configure(null, first, second);
            Invoke(director, "Start");

            progress.CompleteLevel("room5_level1");
            Invoke(director, "Update");
            Assert.That(label.activeSelf, Is.False, "Normal travel hides D's label.");

            Assert.That(director.CatchUpToSecondBay(), Is.True);
            Assert.That(actor.transform.position, Is.EqualTo(second.position));
            Assert.That(label.activeSelf, Is.True,
                "Catch-up must restore the label that normal arrival restores.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void CrossBayWalkKeepsChemistDBodyClearOfBothBaysButtons()
    {
        var root = new GameObject("Chemist D route fixture");
        try
        {
            var progress = root.AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
            progress.SetCurrentLocation("room5", "room5_level1");

            Transform first = Stand(root.transform, "First stand", new Vector3(18.45f, -7.4f));
            Transform second = Stand(root.transform, "Second stand", new Vector3(58.75f, -9.3f));
            var actor = new GameObject("SeniorChemistD");
            actor.transform.SetParent(root.transform);
            actor.AddComponent<BoxCollider2D>().size = Vector2.one;
            var director = actor.AddComponent<Room5ChemistDDirector2D>();
            director.Configure(null, first, second);
            Invoke(director, "Start");

            BoxCollider2D[] buttons = {
                Obstacle(root.transform, "Feed", -3f, -10.2f, 2.2f, 1.1f),
                Obstacle(root.transform, "Cool outlet", 3.5f, -10.2f, 2.2f, 1.1f),
                Obstacle(root.transform, "Filter outlet", 10f, -10.2f, 2.2f, 1.1f),
                Obstacle(root.transform, "First reset", 15f, -11.8f, 1.7f, 1.4f),
                Obstacle(root.transform, "First view", 12f, -7f, 2f, 1.5f),
                Obstacle(root.transform, "First send", 15f, -7f, 2.6f, 1.5f),
                Obstacle(root.transform, "Outlet lever", 39f, -12.3f, 1.05f, 1.2f),
                Obstacle(root.transform, "Second reset", 46f, -14f, 0.8f, 1.4f),
                Obstacle(root.transform, "Second view", 51f, -11.5f, 2f, 1.5f),
                Obstacle(root.transform, "Second send", 54f, -11.5f, 2.6f, 1.5f)
            };
            Physics2D.SyncTransforms();

            progress.CompleteLevel("room5_level1");
            Invoke(director, "Update");
            var route = (Vector3[])typeof(Room5ChemistDDirector2D)
                .GetField("route", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(director);
            Vector2 from = first.position;
            foreach (Vector3 waypoint in route)
            {
                Vector2 movement = (Vector2)waypoint - from;
                if (movement.sqrMagnitude > 0.001f)
                    foreach (RaycastHit2D hit in Physics2D.BoxCastAll(
                        from, Vector2.one, 0f, movement.normalized, movement.magnitude))
                        foreach (BoxCollider2D button in buttons)
                            Assert.That(hit.collider, Is.Not.EqualTo(button),
                                "Chemist D crosses " + button.name);
                from = waypoint;
            }
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static BoxCollider2D Obstacle(Transform parent, string name,
        float x, float y, float width, float height)
    {
        Transform item = Stand(parent, name, new Vector3(x, y));
        BoxCollider2D collider = item.gameObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(width, height);
        return collider;
    }

    private static Transform Stand(Transform parent, string name, Vector3 position)
    {
        Transform stand = new GameObject(name).transform;
        stand.SetParent(parent);
        stand.position = position;
        return stand;
    }

    private static void Invoke(Room5ChemistDDirector2D director, string method)
    {
        typeof(Room5ChemistDDirector2D).GetMethod(method,
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(director, null);
    }
}
