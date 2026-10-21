using NUnit.Framework;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PurificationWorldStationsSceneTests
{
    private const float TrackVisualHalfWidth = 0.34f;
    private Scene lab;

    [SetUp]
    public void Open()
    {
        lab = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity", OpenSceneMode.Additive);
    }

    [TearDown]
    public void Close()
    {
        if (lab.IsValid() && lab.isLoaded) EditorSceneManager.CloseScene(lab, true);
    }

    [Test]
    public void BothBaysOfferAWorldResultJarAndChemistDTable()
    {
        Transform first = Find("Room5_Level1");
        Transform second = Find("Room5_Level2");
        Assert.That(first.Find("ProductCollectionSlot")
            ?.GetComponent<PurificationResultSample2D>(), Is.Not.Null);
        Assert.That(second.Find("WorkupResultShelf")
            ?.GetComponent<PurificationResultSample2D>(), Is.Not.Null);
        foreach (Transform bay in new[] { first, second })
        {
            Choice(bay, "ChemistDInspectionTable");
            Choice(bay, "SendSampleControl");
            Assert.That(bay.Find("InspectResult"), Is.Null,
                "The former result monitor must not disclose the verdict before D.");
            Assert.That(bay.Find("BenchPanel"), Is.Null);
            Assert.That(bay.GetComponent<PurificationBenchController2D>(), Is.Not.Null);
        }
    }

    [Test]
    public void AspirinBayKeepsThreePhysicalConveyorSwitches()
    {
        Transform bay = Find("Room5_Level1");
        Transform[] controls = {
            Choice(bay, "SourceStation/FeedSelector"),
            Choice(bay, "CoolingStation/CoolOutletSelector"),
            Choice(bay, "FilterStation/FilterOutletSelector")
        };
        AssertSeparated(controls);
        Assert.That(bay.GetComponentsInChildren<PurificationConveyorSegment2D>(true).Length,
            Is.GreaterThanOrEqualTo(8));
        Assert.That(Vector2.Distance(bay.Find("SourceStation").position,
            Find("PlayerSpawn").position), Is.LessThan(8f));
    }

    [Test]
    public void AspirinSwitchesOccupyClearFloorAwayFromTracksAndActions()
    {
        Transform bay = Find("Room5_Level1");
        AssertOpenFloor(bay, new[] {
            Choice(bay, "SourceStation/FeedSelector"),
            Choice(bay, "CoolingStation/CoolOutletSelector"),
            Choice(bay, "FilterStation/FilterOutletSelector")
        }, new[] { "ChemistDInspectionTable", "ResetTrial", "OverviewControl",
            "SendSampleControl" }, new Bounds(Find("PlayerSpawn").position, Vector3.one));
    }

    [Test]
    public void EsterBayHasFiveSeparatedLeversAndVisibleOptionalStations()
    {
        Transform bay = Find("Room5_Level2");
        Transform[] controls = {
            Choice(bay, "PreFilterLever"),
            Choice(bay, "WashLever"),
            Choice(bay, "OutletLever"),
            Choice(bay, "DryingLever"),
            Choice(bay, "DistillationLever")
        };
        AssertSeparated(controls);
        foreach (string station in new[] { "WorkupPreFilter", "WorkupFunnel",
            "WorkupDryer", "WorkupDistillation", "AqueousWasteReceiver" })
            Assert.That(bay.Find(station), Is.Not.Null, station);
        Assert.That(bay.Find("ConveyorSegments")
            ?.GetComponentsInChildren<PurificationConveyorSegment2D>(true).Length,
            Is.GreaterThanOrEqualTo(10));
        Assert.That(bay.Find("ExtractionPass1"), Is.Null);
        Assert.That(bay.Find("FractionDiverters"), Is.Null);
        Assert.That(bay.Find("BenzoateReceiverArtSlot"), Is.Null);
        Assert.That(bay.Find("OtherMethodsControl"), Is.Null);
    }

    [Test]
    public void EsterLeversOccupyClearFloorAwayFromTracksAndActions()
    {
        Transform bay = Find("Room5_Level2");
        AssertOpenFloor(bay, new[] {
            Choice(bay, "PreFilterLever"), Choice(bay, "WashLever"),
            Choice(bay, "OutletLever"), Choice(bay, "DryingLever"),
            Choice(bay, "DistillationLever")
        }, new[] { "ChemistDInspectionTable", "ResetTrial", "OverviewControl",
            "SendSampleControl", "Mentor_Purification_Final" });
    }

    [Test]
    public void EsterBayStationsHaveRoomForTheirLabelsAndStayInsideTheCamera()
    {
        Transform bay = Find("Room5_Level2");
        string[] stations = { "SourceStation", "WorkupPreFilter", "WorkupFunnel",
            "WorkupDryer", "WorkupDistillation" };
        for (int i = 1; i < stations.Length; i++)
            Assert.That(bay.Find(stations[i]).position.x - bay.Find(stations[i - 1]).position.x,
                Is.GreaterThanOrEqualTo(5.8f), stations[i] + " crowds " + stations[i - 1]);

        float resultX = bay.Find("WorkupResultShelf").position.x;
        float eastWallX = Find("WallEastUpper").position.x;
        Bounds camera = Find("CameraZone_room5_2")
            .GetComponent<RoomCameraZone2D>().VisibleWallBounds.bounds;
        Assert.That(resultX - bay.Find("WorkupDistillation").position.x,
            Is.GreaterThanOrEqualTo(3f));
        Assert.That(eastWallX - resultX, Is.GreaterThanOrEqualTo(2f));
        Assert.That(camera.max.x - resultX, Is.GreaterThanOrEqualTo(2f));
    }

    [Test]
    public void EsterBayCheckingTableIsAWideShallowSurfaceWithMatchingReach()
    {
        Transform table = Find("Room5_Level2").Find("ChemistDInspectionTable");
        Physics2D.SyncTransforms();
        Bounds art = table.Find("TableArtSlot/Visual")
            .GetComponent<SpriteRenderer>().bounds;
        Bounds reach = table.GetComponent<BoxCollider2D>().bounds;
        Assert.That(table.position.x, Is.GreaterThan(35f));
        Assert.That(art.size.x, Is.GreaterThanOrEqualTo(3f));
        Assert.That(art.size.y, Is.LessThanOrEqualTo(1.1f));
        Assert.That(reach.size.x, Is.GreaterThanOrEqualTo(art.size.x));
        Assert.That(reach.size.y, Is.GreaterThanOrEqualTo(art.size.y));
        Assert.That(Vector2.Distance(reach.center, art.center), Is.LessThan(0.05f));
    }

    [Test]
    public void AspirinBayCheckingTableMatchesTheEsterBayTable()
    {
        Transform first = Find("Room5_Level1").Find("ChemistDInspectionTable");
        Transform second = Find("Room5_Level2").Find("ChemistDInspectionTable");
        Physics2D.SyncTransforms();
        Vector3 firstArt = first.Find("TableArtSlot/Visual")
            .GetComponent<SpriteRenderer>().bounds.size;
        Vector3 secondArt = second.Find("TableArtSlot/Visual")
            .GetComponent<SpriteRenderer>().bounds.size;
        Vector3 firstReach = first.GetComponent<BoxCollider2D>().bounds.size;
        Vector3 secondReach = second.GetComponent<BoxCollider2D>().bounds.size;
        Assert.That(firstArt.x, Is.EqualTo(secondArt.x).Within(0.05f));
        Assert.That(firstArt.y, Is.EqualTo(secondArt.y).Within(0.05f));
        Assert.That(firstReach.x, Is.EqualTo(secondReach.x).Within(0.05f));
        Assert.That(firstReach.y, Is.EqualTo(secondReach.y).Within(0.05f));
        Assert.That(Vector2.Distance(first.position,
            Find("Room5_Level1").Find("SeniorChemistDStand").position),
            Is.LessThan(3.2f));
    }

    [Test]
    public void BothChemistDStandsAreCenteredSouthOfTheirCheckingTables()
    {
        Physics2D.SyncTransforms();
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(bayName);
            Transform table = bay.Find("ChemistDInspectionTable");
            Transform stand = bay.Find("SeniorChemistDStand");
            Bounds tableReach = table.GetComponent<BoxCollider2D>().bounds;
            Bounds chemistBody = new Bounds(stand.position, Vector3.one);
            Assert.That(stand.position.x, Is.EqualTo(table.position.x).Within(0.05f), bayName);
            Assert.That(chemistBody.max.y, Is.LessThan(tableReach.min.y - 0.75f),
                bayName + " needs Chemist D below the horizontal table with a walking gap");
            Assert.That(chemistBody.min.y, Is.GreaterThan(-14.5f),
                bayName + " places Chemist D inside the south wall");
        }
        Assert.That(Find("SeniorChemistD").position,
            Is.EqualTo(Find("Room5_Level1").Find("SeniorChemistDStand").position));
    }

    [Test]
    public void AspirinBayExtendsFourUnitsWestWithCameraAndLabmateAccess()
    {
        Physics2D.SyncTransforms();
        Transform first = Find("Room5_Level1");
        Transform table = first.Find("ChemistDInspectionTable");
        Transform spawn = Find("PlayerSpawn");
        Assert.That(Find("WallWest").position.x, Is.EqualTo(-14f).Within(0.05f));
        Assert.That(Find("Floor").GetComponentInChildren<SpriteRenderer>().bounds.min.x,
            Is.EqualTo(-14f).Within(0.05f));
        Assert.That(Find("WallNorth").GetComponent<BoxCollider2D>().bounds.min.x,
            Is.EqualTo(-14.5f).Within(0.05f));
        Assert.That(Find("WallSouth").GetComponent<BoxCollider2D>().bounds.min.x,
            Is.EqualTo(-14.5f).Within(0.05f));
        RoomCameraZone2D camera = Find("CameraZone_room5_1")
            .GetComponent<RoomCameraZone2D>();
        Assert.That(camera.VisibleWallBounds.bounds.min.x,
            Is.EqualTo(-14.5f).Within(0.05f));
        Assert.That(camera.Contains(table.position), Is.True);
        Bounds secondCamera = Find("CameraZone_room5_2")
            .GetComponent<RoomCameraZone2D>().VisibleWallBounds.bounds;
        Assert.That(secondCamera.min.x, Is.EqualTo(22f).Within(0.05f));
        Assert.That(secondCamera.max.x, Is.EqualTo(62.5f).Within(0.05f));
        Assert.That(table.position.x, Is.LessThan(spawn.position.x - 2f));
        Assert.That(Find("Room5_NavigationArea").GetComponent<BoxCollider2D>()
            .OverlapPoint(new Vector2(-12f, -10f)), Is.True);
        FellowLabmateRoute2D route = Find("Room5_FellowLabmate_Routes")
            .Find("Route_room5_level1").GetComponent<FellowLabmateRoute2D>();
        Assert.That(route.Contains(table.position), Is.True);
        Assert.That(route.CompanionEntry.position,
            Is.EqualTo(new Vector3(-7f, -13f, 0f)));
    }

    [Test]
    public void EachBayHasASeparateWorldOverviewControlBesideSend()
    {
        Physics2D.SyncTransforms();
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(bayName);
            Transform send = bay.Find("SendSampleControl");
            Transform overview = bay.Find("OverviewControl");
            Assert.That(overview, Is.Not.Null, bayName);
            Assert.That(overview.GetComponent<PurificationWorldOverview2D>(), Is.Not.Null);
            BoxCollider2D reach = overview.GetComponent<BoxCollider2D>();
            Assert.That(reach, Is.Not.Null);
            Assert.That(reach.isTrigger, Is.True);
            Assert.That(reach.bounds.Intersects(send.GetComponent<BoxCollider2D>().bounds),
                Is.False, bayName + " overview and SEND cannot share an interaction region");
            Assert.That(send.position.x - overview.position.x,
                Is.InRange(2.8f, 3.2f), bayName);
            Assert.That(overview.position.y, Is.EqualTo(send.position.y).Within(0.05f));
        }
    }

    [Test]
    public void RoomFiveArrivalLeavesClearSpaceBetweenPlayerChemistAndLabmate()
    {
        Transform spawn = Find("PlayerSpawn");
        Transform chemist = Find("SeniorChemistD");
        Transform companion = Find("Room5_FellowLabmate_Routes")
            .Find("Route_room5_level1/CompanionEntry");
        Assert.That(companion, Is.Not.Null);
        Physics2D.SyncTransforms();
        Bounds playerBody = new Bounds(spawn.position, Vector3.one);
        Bounds chemistBody = chemist.GetComponent<BoxCollider2D>().bounds;
        Bounds companionBody = new Bounds(companion.position, Vector3.one);
        AssertBodyGap(playerBody, chemistBody, "player and Chemist D");
        AssertBodyGap(playerBody, companionBody, "player and labmate");
        AssertBodyGap(chemistBody, companionBody, "Chemist D and labmate");
    }

    [Test]
    public void EsterBayMentorIntroducesTheFinalActivity()
    {
        Transform mentor = Find("Room5_Level2").Find("Mentor_Purification_Final");
        Assert.That(mentor, Is.Not.Null);
        Assert.That(mentor.GetComponent<BoxCollider2D>()?.isTrigger, Is.False);
        NpcInkInteractable interaction = mentor.GetComponent<NpcInkInteractable>();
        Assert.That(interaction, Is.Not.Null);
        var serialized = new SerializedObject(interaction);
        Assert.That(serialized.FindProperty("inkKnot").stringValue,
            Is.EqualTo("mentor_purification_final"));
        Assert.That(serialized.FindProperty("autoStart").boolValue, Is.True);
        Assert.That(serialized.FindProperty("autoStartLevelId").stringValue,
            Is.EqualTo("room5_level2"));
        Assert.That(serialized.FindProperty("automaticDialogueKey").stringValue,
            Is.EqualTo("mentor_purification_final_once"));
    }

    [Test]
    public void EveryDisplayedConveyorTrackHasOnlyRightAngleLegs()
    {
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            PurificationConveyorSegment2D[] tracks = Find(bayName)
                .GetComponentsInChildren<PurificationConveyorSegment2D>(true);
            Assert.That(tracks.Length, Is.EqualTo(bayName == "Room5_Level1" ? 9 : 11));
            foreach (PurificationConveyorSegment2D track in tracks)
            {
                Assert.That(track.Waypoints.Count, Is.GreaterThanOrEqualTo(2), track.name);
                for (int index = 1; index < track.Waypoints.Count; index++)
                {
                    Vector2 start = track.Waypoints[index - 1];
                    Vector2 end = track.Waypoints[index];
                    float dx = Mathf.Abs(end.x - start.x);
                    float dy = Mathf.Abs(end.y - start.y);
                    Assert.That(dx + dy, Is.GreaterThan(0.05f), track.name);
                    Assert.That(dx < 0.01f || dy < 0.01f, Is.True,
                        $"{bayName}/{track.name} cuts a diagonal corner: {start} to {end}");
                }
            }
        }
    }

    [Test]
    public void SeparateConveyorBranchesDoNotShareOrCrowdParallelRuns()
    {
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            var tracks = Find(bayName)
                .GetComponentsInChildren<PurificationConveyorSegment2D>(true);
            for (int first = 0; first < tracks.Length; first++)
                for (int second = first + 1; second < tracks.Length; second++)
                    foreach (TrackLeg a in Legs(tracks[first]))
                        foreach (TrackLeg b in Legs(tracks[second]))
                        {
                            if (a.Horizontal != b.Horizontal)
                            {
                                TrackLeg horizontal = a.Horizontal ? a : b;
                                TrackLeg vertical = a.Horizontal ? b : a;
                                float crossX = vertical.Start.x;
                                float crossY = horizontal.Start.y;
                                bool insideHorizontal = crossX > Mathf.Min(horizontal.Start.x,
                                    horizontal.End.x) + 0.05f &&
                                    crossX < Mathf.Max(horizontal.Start.x,
                                    horizontal.End.x) - 0.05f;
                                bool insideVertical = crossY > Mathf.Min(vertical.Start.y,
                                    vertical.End.y) + 0.05f &&
                                    crossY < Mathf.Max(vertical.Start.y,
                                    vertical.End.y) - 0.05f;
                                Assert.That(insideHorizontal && insideVertical, Is.False,
                                    $"{bayName}: {tracks[first].name} and {tracks[second].name} " +
                                    $"cross at ({crossX:0.0}, {crossY:0.0})");
                                continue;
                            }
                            float laneGap = a.Horizontal
                                ? Mathf.Abs(a.Start.y - b.Start.y)
                                : Mathf.Abs(a.Start.x - b.Start.x);
                            float overlap = a.Horizontal
                                ? IntervalOverlap(a.Start.x, a.End.x, b.Start.x, b.End.x)
                                : IntervalOverlap(a.Start.y, a.End.y, b.Start.y, b.End.y);
                            if (overlap < 0.8f) continue;
                            Assert.That(laneGap, Is.GreaterThanOrEqualTo(1f),
                                $"{bayName}: {tracks[first].name} and {tracks[second].name} " +
                                $"share crowded parallel track for {overlap:0.0} units");
                        }
        }
    }

    private static IEnumerable<TrackLeg> Legs(PurificationConveyorSegment2D track)
    {
        for (int i = 1; i < track.Waypoints.Count; i++)
        {
            Vector2 start = track.Waypoints[i - 1];
            Vector2 end = track.Waypoints[i];
            yield return new TrackLeg(start, end);
        }
    }

    private readonly struct TrackLeg
    {
        public readonly Vector2 Start;
        public readonly Vector2 End;
        public readonly bool Horizontal;
        public TrackLeg(Vector2 start, Vector2 end)
        {
            Start = start;
            End = end;
            Horizontal = Mathf.Abs(end.y - start.y) < 0.01f;
        }
    }

    private static float IntervalOverlap(float firstStart, float firstEnd,
        float secondStart, float secondEnd) =>
        Mathf.Min(Mathf.Max(firstStart, firstEnd), Mathf.Max(secondStart, secondEnd)) -
        Mathf.Max(Mathf.Min(firstStart, firstEnd), Mathf.Min(secondStart, secondEnd));

    private static void AssertBodyGap(Bounds first, Bounds second, string actors)
    {
        float horizontal = Mathf.Max(0f, Mathf.Max(first.min.x - second.max.x,
            second.min.x - first.max.x));
        float vertical = Mathf.Max(0f, Mathf.Max(first.min.y - second.max.y,
            second.min.y - first.max.y));
        Assert.That(new Vector2(horizontal, vertical).magnitude,
            Is.GreaterThanOrEqualTo(0.75f), actors + " start crowded together");
    }

    private static Transform Choice(Transform bay, string path)
    {
        Transform item = bay?.Find(path);
        Assert.That(item, Is.Not.Null, path);
        Assert.That(item.GetComponent<InteractableObject>(), Is.Not.Null, path);
        BoxCollider2D collider = item.GetComponent<BoxCollider2D>();
        Assert.That(collider, Is.Not.Null, path);
        Assert.That(collider.isTrigger, Is.True, path);
        return item;
    }

    private static void AssertSeparated(Transform[] controls)
    {
        Physics2D.SyncTransforms();
        for (int i = 0; i < controls.Length; i++)
            for (int j = i + 1; j < controls.Length; j++)
            {
                Bounds first = controls[i].GetComponent<BoxCollider2D>().bounds;
                Bounds second = controls[j].GetComponent<BoxCollider2D>().bounds;
                Assert.That(first.Intersects(second), Is.False,
                    controls[i].name + " overlaps " + controls[j].name);
                Assert.That(Vector2.Distance(first.ClosestPoint(second.center),
                    second.ClosestPoint(first.center)), Is.GreaterThan(0.8f));
            }
    }

    private static void AssertOpenFloor(Transform bay, Transform[] controls,
        string[] nearbyActions, Bounds? additionalObstacle = null)
    {
        Physics2D.SyncTransforms();
        var tracks = bay.GetComponentsInChildren<PurificationConveyorSegment2D>(true);
        foreach (Transform control in controls)
        {
            Bounds reach = control.GetComponent<BoxCollider2D>().bounds;
            Assert.That(reach.min.y, Is.GreaterThan(-14.5f), control.name);
            foreach (PurificationConveyorSegment2D track in tracks)
                for (int i = 1; i < track.Waypoints.Count; i++)
                    Assert.That(DistanceToLeg(reach, track.Waypoints[i - 1],
                        track.Waypoints[i]) - TrackVisualHalfWidth,
                        Is.GreaterThanOrEqualTo(0.75f),
                        $"{control.name} crowds track {track.name}");

            foreach (string action in nearbyActions)
            {
                Bounds obstacle = bay.Find(action).GetComponent<BoxCollider2D>().bounds;
                Assert.That(BoundsGap(reach, obstacle), Is.GreaterThanOrEqualTo(0.75f),
                    $"{control.name} crowds {action}");
            }
            if (additionalObstacle.HasValue)
                Assert.That(BoundsGap(reach, additionalObstacle.Value),
                    Is.GreaterThanOrEqualTo(0.75f),
                    $"{control.name} crowds the player spawn");
        }
    }

    private static float DistanceToLeg(Bounds reach, Vector2 start, Vector2 end)
    {
        bool horizontal = Mathf.Abs(end.y - start.y) < 0.01f;
        float dx = horizontal
            ? Mathf.Max(0f, Mathf.Max(Mathf.Min(start.x, end.x) - reach.max.x,
                reach.min.x - Mathf.Max(start.x, end.x)))
            : Mathf.Max(0f, Mathf.Max(start.x - reach.max.x, reach.min.x - start.x));
        float dy = horizontal
            ? Mathf.Max(0f, Mathf.Max(start.y - reach.max.y, reach.min.y - start.y))
            : Mathf.Max(0f, Mathf.Max(Mathf.Min(start.y, end.y) - reach.max.y,
                reach.min.y - Mathf.Max(start.y, end.y)));
        return new Vector2(dx, dy).magnitude;
    }

    private static float BoundsGap(Bounds first, Bounds second)
    {
        float dx = Mathf.Max(0f, Mathf.Max(first.min.x - second.max.x,
            second.min.x - first.max.x));
        float dy = Mathf.Max(0f, Mathf.Max(first.min.y - second.max.y,
            second.min.y - first.max.y));
        return new Vector2(dx, dy).magnitude;
    }

    private Transform Find(string name)
    {
        foreach (GameObject root in lab.GetRootGameObjects())
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item;
        Assert.Fail("Missing " + name + " in " + lab.name);
        return null;
    }
}
