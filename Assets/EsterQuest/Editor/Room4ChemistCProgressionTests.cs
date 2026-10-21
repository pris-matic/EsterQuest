using NUnit.Framework;
using System.Reflection;
using UnityEngine;

public sealed class Room4ChemistCProgressionTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private Room4ChemistCPlacement2D chemist;
    private Transform secondStand;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 4 Chemist C progression fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        Assert.That(LevelProgressionManager.Instance, Is.EqualTo(progress));
        progress.SetCurrentLocation("room4", "room4_level1");
        Transform entrance = Stand("Entrance", new Vector2(-5f, 3f));
        Transform first = Stand("First table", new Vector2(-3f, -6f));
        secondStand = Stand("Second table", new Vector2(22f, -6f));
        chemist = new GameObject("Senior Chemist C").AddComponent<Room4ChemistCPlacement2D>();
        chemist.transform.SetParent(root.transform);
        chemist.Configure(entrance, first, secondStand);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    [Test]
    public void AcceptedFirstBayProductSendsChemistToSecondBayBeforePlayerCrosses()
    {
        Assert.That(chemist.CatchUpToSecondBay(), Is.False);
        progress.CompleteLevel("room4_level1");
        Assert.That(progress.State.currentLevelId, Is.EqualTo("room4_level1"));
        Assert.That(chemist.CatchUpToSecondBay(), Is.True);
        Assert.That(chemist.transform.position, Is.EqualTo(secondStand.position));
    }

    [Test]
    public void UnclearedFirstBayKeepsChemistAtCurrentCheckingTable()
    {
        Assert.That(chemist.CatchUpToSecondBay(), Is.False);
        Assert.That(progress.IsLevelCleared("room4_level1"), Is.False);
    }

    [Test]
    public void CatchUpDoesNotPlaceChemistInsideLabmateAtSecondTable()
    {
        var chemistBody = chemist.gameObject.AddComponent<BoxCollider2D>();
        chemistBody.size = Vector2.one;
        var labmate = new GameObject("Labmate blocking second stand");
        labmate.transform.SetParent(root.transform);
        labmate.transform.position = secondStand.position;
        var labmateBody = labmate.AddComponent<BoxCollider2D>();
        labmateBody.size = Vector2.one;
        Physics2D.SyncTransforms();

        progress.CompleteLevel("room4_level1");
        Assert.That(chemist.CatchUpToSecondBay(), Is.True);
        Physics2D.SyncTransforms();
        Assert.That(chemistBody.Distance(labmateBody).isOverlapped, Is.False,
            "Catch-up must use a free place near C's checking table.");
        Assert.That(Vector2.Distance(chemist.transform.position, secondStand.position),
            Is.LessThan(3f));
    }

    private Transform Stand(string name, Vector2 position)
    {
        var item = new GameObject(name).transform;
        item.SetParent(root.transform);
        item.position = position;
        return item;
    }
}
