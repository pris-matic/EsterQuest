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
