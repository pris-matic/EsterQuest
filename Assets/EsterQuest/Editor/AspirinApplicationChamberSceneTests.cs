using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinApplicationChamberSceneTests
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private Scene scene;
    private Transform room;
    private Transform trial;

    [SetUp]
    public void Open()
    {
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        room = scene.GetRootGameObjects().Single(
            item => item.name == "Room6-AspirinApplicationChamber").transform;
        trial = room.Find("Room6_ConnectedTrial");
    }

    [TearDown]
    public void Close()
    {
        if (scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void SavedChamberContainsOneConnectedTrialInsteadOfEvidenceCards()
    {
        Assert.That(trial, Is.Not.Null);
        Assert.That(room.Find("Room6_Capstone"), Is.Null);
        Assert.That(trial.GetComponentsInChildren<AspirinEvidenceCard2D>(true), Is.Empty);
        Assert.That(trial.GetComponentsInChildren<AspirinTrialModel2D>(true).Length,
            Is.EqualTo(6));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialDock2D>(true).Length,
            Is.EqualTo(2));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialSample2D>(true).Length,
            Is.EqualTo(2));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialRail2D>(true).Length,
            Is.EqualTo(10));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialReviewTable2D>(true).Length,
            Is.EqualTo(1));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialNarrative2D>(true).Length,
            Is.EqualTo(1));
        Assert.That(trial.GetComponentsInChildren<AspirinCaseEndScreen2D>(true).Length,
            Is.EqualTo(1));
    }

    [Test]
    public void TracksUseOnlyRightAngleTurnsAndSeparateBranchHeights()
    {
        Assert.That(trial, Is.Not.Null);
        foreach (AspirinTrialRail2D rail in
                 trial.GetComponentsInChildren<AspirinTrialRail2D>(true))
        {
            for (int i = 1; i < rail.Waypoints.Length; i++)
            {
                Vector2 delta = rail.Waypoints[i] - rail.Waypoints[i - 1];
                Assert.That(Mathf.Abs(delta.x) < 0.001f ||
                    Mathf.Abs(delta.y) < 0.001f, Is.True, rail.Kind.ToString());
            }
        }
        AspirinTrialRail2D[] rails =
            trial.GetComponentsInChildren<AspirinTrialRail2D>(true);
        Assert.That(rails.Single(item => item.Kind == AspirinTrialRailKind.Cooling)
            .Waypoints.Any(point => point.y > 6f), Is.True);
        Assert.That(rails.Single(item => item.Kind == AspirinTrialRailKind.Distillation)
            .Waypoints.Any(point => point.y < -3f), Is.True);
    }

    [Test]
    public void MentorIsBelowHorizontalTableAndArrivalRemainsPlayable()
    {
        Assert.That(trial, Is.Not.Null);
        Transform table = trial.Find("MentorCheckingTable");
        Transform mentor = trial.Find("Mentor_Aspirin_Trial");
        Assert.That(table, Is.Not.Null);
        Assert.That(mentor, Is.Not.Null);
        Assert.That(mentor.position.x, Is.EqualTo(table.position.x).Within(0.01f));
        Assert.That(mentor.position.y, Is.LessThan(table.position.y - 1f));
        SpriteRenderer tableArt = table.Find("TableArtSlot")
            ?.GetComponent<SpriteRenderer>();
        Assert.That(tableArt, Is.Not.Null);
        Assert.That(tableArt.bounds.size.x,
            Is.GreaterThan(tableArt.bounds.size.y * 4f));
        Assert.That(room.Find("PlayerSpawn")?.CompareTag("PlayerSpawn"), Is.True);
        Assert.That(room.Find("ArrivalTrigger")?.GetComponent<LevelEntryTrigger>(),
            Is.Not.Null);
        Assert.That(room.Find("Route_room6_level1")
            ?.GetComponent<FellowLabmateRoute2D>()?.Validate(out _), Is.True);
        Assert.That(room.GetComponent<LevelManager>()?.GetLevelId(),
            Is.EqualTo("room6_level1"));
    }

    [Test]
    public void ApplyingBuilderTwiceKeepsOneTrialHierarchy()
    {
        Assert.That(trial, Is.Not.Null);
        AspirinTrialController2D original = trial.GetComponent<AspirinTrialController2D>();
        Assert.That(AspirinTrialRoomBuilder2D.Build(room), Is.SameAs(original));
        Assert.That(AspirinTrialRoomBuilder2D.Build(room), Is.SameAs(original));
        Assert.That(room.GetComponentsInChildren<AspirinTrialController2D>(true).Length,
            Is.EqualTo(1));
    }

    [Test]
    public void FourStationPadsContainTheirEquipmentAndLeaveOpenWalkingGaps()
    {
        Bounds inspect = Pad("Station1Area");
        Bounds reaction = Pad("Station2Area");
        Bounds purification = Pad("Station3Area");
        Bounds review = Pad("Station4Area");

        Assert.That(reaction.min.x - inspect.max.x, Is.GreaterThanOrEqualTo(3f));
        Assert.That(purification.min.x - reaction.max.x, Is.GreaterThanOrEqualTo(3f));
        Assert.That(purification.min.y - review.max.y, Is.GreaterThanOrEqualTo(3f));

        foreach (AspirinTrialModel2D model in
                 trial.GetComponentsInChildren<AspirinTrialModel2D>(true))
            Assert.That(inspect.Contains(model.transform.position), Is.True, model.name);
        Assert.That(inspect.Contains(trial.Find("StarterDock").position), Is.True);
        Assert.That(inspect.Contains(trial.Find("PartnerDock").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("BathArtSlot").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("RunButton").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("ReactionVialShelf").position), Is.True);
        Assert.That(purification.Contains(trial.Find("FeedLever").position), Is.True);
        Assert.That(purification.Contains(trial.Find("SendButton").position), Is.True);
        Assert.That(purification.Contains(trial.Find("ResultJarShelf").position), Is.True);
        Assert.That(review.Contains(trial.Find("MentorCheckingTable").position), Is.True);
        Assert.That(review.Contains(trial.Find("Mentor_Aspirin_Trial").position), Is.True);
    }

    [Test]
    public void SavedFloorFitsInsideTheFourRoomWalls()
    {
        SpriteRenderer floor = room.Find("Floor/Visual")?.GetComponent<SpriteRenderer>();
        Transform north = room.Find("WallNorth");
        Transform south = room.Find("WallSouth");
        Transform west = room.Find("WallWest");
        Transform east = room.Find("WallEast");
        Assert.That(floor, Is.Not.Null);
        Assert.That(north, Is.Not.Null);
        Assert.That(south, Is.Not.Null);
        Assert.That(west, Is.Not.Null);
        Assert.That(east, Is.Not.Null);

        Assert.That(floor.bounds.min.x, Is.EqualTo(west.position.x).Within(0.05f));
        Assert.That(floor.bounds.max.x, Is.EqualTo(east.position.x).Within(0.05f));
        Assert.That(floor.bounds.min.y, Is.EqualTo(south.position.y).Within(0.05f));
        Assert.That(floor.bounds.max.y, Is.EqualTo(north.position.y).Within(0.05f));
    }

    private Bounds Pad(string name)
    {
        SpriteRenderer visual = trial.Find(name)?.GetComponent<SpriteRenderer>();
        Assert.That(visual, Is.Not.Null, name);
        Assert.That(visual.GetComponent<Collider2D>(), Is.Null,
            "Station pads must not block walking or the labmate.");
        return visual.bounds;
    }
}
