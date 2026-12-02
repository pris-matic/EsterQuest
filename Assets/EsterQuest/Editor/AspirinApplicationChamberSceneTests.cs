using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public sealed class AspirinApplicationChamberSceneTests
{
    [Test]
    public void RebuiltTrialHasMeasuredPreparationAndSeparateCrudeAndRecrystallizationControls()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");

        foreach (string name in new[] { "StarterToPreparationBelt", "PreparationIntake",
            "PreparationBalance", "PreparationAddStarter",
            "PreparationRemoveStarter", "PreparationFlask", "PreparationDryFlask",
            "PreparationLoad", "PreparedFlaskBelt", "ReactionFlaskIntake",
            "LiquidGraduatedCylinder", "LiquidDiscard", "LiquidPour",
            "CatalystPhosphoricBottle", "CatalystWaterBottle",
            "CatalystChargeTray", "CatalystDropper",
            "Station4VialReceiver", "Station4IceWaterSource",
            "Station4QuenchReceiver",
            "WorkupWarmEthanol", "WorkupCooling", "WorkupFilter",
            "WorkupColdRinseWater", "WorkupHotRinseWater",
            "WorkupSpecimenVisual" })
            Assert.That(trial.Find(name), Is.Not.Null, name);
        Assert.That(trial.Find("PreparationTare"), Is.Null,
            "The balance hold performs a visible tare before weighing.");
        Assert.That(trial.Find("CatalystLever") == null ||
            !trial.Find("CatalystLever").gameObject.activeSelf, Is.True,
            "The rotating lever must not bypass the two source bottles.");
        Assert.That(trial.Find("StructureAnalyzer"), Is.Null);
        Assert.That(trial.Find("SiteChoice"), Is.Null);
        Assert.That(trial.Find("WorkupColdRinse"), Is.Null,
            "The first rinse belongs at Station 4's crude collector.");
        Assert.That(trial.GetComponentsInChildren<AspirinTrialHandoffBelt2D>(true).Length,
            Is.EqualTo(4));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialDosingStand2D>(true).Length,
            Is.GreaterThanOrEqualTo(7));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialCrudeRinse2D>(true).Length,
            Is.EqualTo(1));

        Bounds crude = Pad("Station4Area");
        Bounds recrystallization = Pad("Station5Area");
        Assert.That(trial.Find("CrudeColdRinse"), Is.Null);
        Assert.That(trial.Find("CrudeHotRinse"), Is.Null);
        Assert.That(recrystallization.Contains(trial.Find("WorkupColdRinseWater").position), Is.True);
        Assert.That(recrystallization.Contains(trial.Find("WorkupHotRinseWater").position), Is.True);
        Assert.That(recrystallization.size.x, Is.GreaterThanOrEqualTo(24f));
        Assert.That(recrystallization.size.y, Is.GreaterThanOrEqualTo(22f));
    }

    [Test]
    public void RebuiltEarlyHandoffsAndVesselDockHaveClearWorldPositions()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Bounds selection = Pad("Station1Area");
        Bounds preparation = Pad("Station2Area");
        Bounds reaction = Pad("Station3Area");
        Transform firstInput = trial.Find("StarterDispatchPad");
        Transform firstOutput = trial.Find("PreparationIntake");
        Transform secondInput = trial.Find("PreparationLoad");
        Transform secondOutput = trial.Find("ReactionFlaskIntake");
        Assert.That(selection.Contains(firstInput.position), Is.True);
        Assert.That(preparation.Contains(firstOutput.position), Is.True);
        Assert.That(preparation.Contains(secondInput.position), Is.True);
        Assert.That(reaction.Contains(secondOutput.position), Is.True);
        Assert.That(firstOutput.position.x, Is.GreaterThan(firstInput.position.x));
        Assert.That(secondOutput.position.x, Is.GreaterThan(secondInput.position.x));
        Assert.That(Vector2.Distance(trial.Find("PartnerDock").position,
            trial.Find("VesselArtSlot").position), Is.InRange(2f, 5f));
        Assert.That(reaction.Contains(trial.Find("LiquidGraduatedCylinder").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("CatalystDropper").position), Is.True);
        Assert.That(Vector2.Distance(trial.Find("Station4IceWaterSource").position,
            trial.Find("OneSampleConveyor/AqueousStepArtSlot").position),
            Is.GreaterThanOrEqualTo(2f), "Water control must sit beside the route, not on its track.");
    }

    [Test]
    public void RebuiltReactionRigStartsLooseAndGroupsReagentControls()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Transform bath = trial.Find("Push_WarmBath");
        Transform vessel = trial.Find("Push_ReactionVessel");
        Assert.That(bath?.GetComponent<AspirinTrialPushApparatus2D>(), Is.Not.Null);
        Assert.That(vessel?.GetComponent<AspirinTrialPushApparatus2D>(), Is.Not.Null);
        Assert.That(bath.GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(vessel.GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(trial.Find("BathArtSlot").GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(trial.Find("VesselArtSlot").GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(Vector2.Distance(vessel.position,
            trial.Find("PartnerDockLabel").position), Is.GreaterThan(2f),
            "The loose vessel must not cover the partner dock caption.");
        Bounds rigPushArea = trial.Find("RigPushBounds")
            .GetComponent<BoxCollider2D>().bounds;
        foreach (string name in new[] { "Push_WarmBath", "Push_ReactionVessel",
            "BathArtSlot", "VesselArtSlot", "Push_Heater",
            "Push_ETHANOIC_ANHYDRIDE", "Push_PROPANOIC_ANHYDRIDE",
            "Push_ETHANOIC_ACID", "Push_ETHANOL", "PartnerDock" })
            Assert.That(rigPushArea.Contains(trial.Find(name).position), Is.True,
                name + " must remain inside the pushable rig area.");
        Assert.That(Vector2.Distance(trial.Find("PartnerDock").position,
            trial.Find("LiquidGraduatedCylinder").position), Is.LessThan(4.2f));
        Assert.That(Vector2.Distance(trial.Find("LiquidGraduatedCylinder").position,
            trial.Find("LiquidPour").position), Is.LessThan(4.2f));
        Assert.That(Vector2.Distance(trial.Find("CatalystPhosphoricBottle").position,
            trial.Find("CatalystChargeTray").position), Is.LessThan(4.5f));
        Assert.That(Vector2.Distance(trial.Find("CatalystChargeTray").position,
            trial.Find("CatalystDropper").position), Is.LessThan(4.5f));
    }

    [Test]
    public void RebuiltFirstFilterSetupIsVisibleAndReachableAboveTheGuard()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Bounds guard = trial.Find("Station4ProcessGuard")
            .GetComponent<BoxCollider2D>().bounds;
        foreach (string name in new[] { "Station4PaperFeedLever",
            "Station4VacuumCoupler" })
        {
            Transform control = trial.Find(name);
            Assert.That(control?.GetComponent<AspirinTrialFilterSetup2D>(),
                Is.Not.Null, name);
            Assert.That(control.GetComponent<BoxCollider2D>().isTrigger,
                Is.False, name);
            Assert.That(control.position.y, Is.GreaterThan(guard.max.y + 1f),
                name + " must be reachable without crossing the track.");
            Assert.That(Pad("Station4Area").Contains(control.position), Is.True,
                name);
        }
        Assert.That(trial.Find("Station4FittedPaper")
            ?.GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(trial.Find("Station4VacuumHose")
            ?.GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(trial.Find("Station4ReceivingFlask")
            ?.GetComponent<SpriteRenderer>(), Is.Not.Null);
        Assert.That(trial.Find("Station4EarlyReceivingFlask")
            ?.GetComponent<SpriteRenderer>(), Is.Not.Null);
        Assert.That(trial.Find("Station4EarlyFittedPaper")
            ?.GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(trial.Find("Station4EarlyVacuumHose")
            ?.GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(Vector2.Distance(trial.Find("Station4PaperFeedLever").position,
            trial.Find("Station4VacuumCoupler").position),
            Is.GreaterThanOrEqualTo(4f));
        foreach (string railName in new[] { "Station4MatchingPaperFeedRail",
            "Station4SmallPaperFeedRail" })
        {
            AspirinTrialRail2D rail = trial.Find(railName)
                ?.GetComponent<AspirinTrialRail2D>();
            Assert.That(rail, Is.Not.Null, railName);
            Assert.That(rail.Waypoints.Length, Is.GreaterThanOrEqualTo(2));
            foreach (Vector2 point in rail.Waypoints)
                Assert.That(point.y, Is.GreaterThan(guard.max.y), railName);
        }
        Assert.That(LabelRect("ConveyorStatus").xMin -
            LabelRect("Station4VacuumCoupler/StateLabel").xMax,
            Is.GreaterThanOrEqualTo(0.5f));
        Assert.That(trial.Find("Station4PaperButton"), Is.Null);
        Assert.That(trial.Find("Station4VacuumButton"), Is.Null);
        Assert.That(trial.Find("Station4FunnelService"), Is.Null);
        Assert.That(trial.Find("Station4MatchingPaper"), Is.Null);
        Assert.That(trial.Find("Station4UndersizedPaper"), Is.Null);
    }

    [Test]
    public void RebuiltStationHeadersUseOneWallPaletteAndPreserveEquipmentCues()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        string[] titles = { "MoveTitle", "InspectTitle", "RigTitle",
            "RouteTitle", "PolishTitle", "ReviewTitle" };
        for (int station = 1; station <= 6; station++)
        {
            Transform pad = trial.Find("Station" + station + "Area");
            Transform header = trial.Find("Station" + station + "Header");
            Transform title = trial.Find(titles[station - 1]);
            Assert.That(header.position.x, Is.EqualTo(pad.position.x).Within(0.05f),
                "Station " + station + " header is offset from its work area.");
            Assert.That(title.position.x, Is.EqualTo(pad.position.x).Within(0.05f),
                "Station " + station + " title is offset from its header.");
            Assert.That(header.GetComponent<SpriteRenderer>().bounds.size.x,
                Is.EqualTo(14.5f).Within(0.08f));
            Assert.That(pad.GetComponent<SpriteRenderer>().enabled, Is.False);
            AssertSameTint("Station1Header", "Station" + station + "Header");
        }
        AssertSameTint("Station4PaperFeedLever/SwitchArt", "ReactionToIsolationBelt/Rail_1A");
        AssertSameTint("Station4VacuumCoupler/SwitchArt", "ReactionToIsolationBelt/Rail_1A");
    }

    private void AssertSameTint(string artPath, string headerPath)
    {
        Color actual = trial.Find(artPath).GetComponent<SpriteRenderer>().color;
        Color accent = trial.Find(headerPath).GetComponent<SpriteRenderer>().color;
        Assert.That(actual.r, Is.EqualTo(accent.r).Within(0.02f), artPath);
        Assert.That(actual.g, Is.EqualTo(accent.g).Within(0.02f), artPath);
        Assert.That(actual.b, Is.EqualTo(accent.b).Within(0.02f), artPath);
    }

    [Test]
    public void LighterPreparationKeepsRecoveryControlsAboveItsMainRoute()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Assert.That(trial.Find("PreparationTare"), Is.Null);
        float balanceY = trial.Find("PreparationAddStarter").position.y;
        foreach (string name in new[] { "PreparationRemoveStarter",
            "PreparationWetFlask", "PreparationDryFlask", "PreparationReset" })
        {
            Transform utility = trial.Find(name);
            Assert.That(utility, Is.Not.Null, name);
            Assert.That(utility.position.y, Is.GreaterThan(balanceY + 5f), name);
            Assert.That(Pad("Station2Area").Contains(utility.position), Is.True, name);
        }
        Assert.That(trial.Find("PreparationRecipe").gameObject.activeInHierarchy,
            Is.False, "The balance readout already posts the 1.0 g reference.");
        Assert.That(trial.Find("LiquidDiscard").position.y,
            Is.LessThan(trial.Find("LiquidGraduatedCylinder").position.y - 2f));
        Assert.That(trial.Find("WorkupColdRinseWater"), Is.Not.Null);
        Assert.That(trial.Find("CrudeColdRinse"), Is.Null);
    }

    [Test]
    public void SavedSceneRuntimeRefreshDisablesRedundantTareControl()
    {
        Transform oldTare = trial.Find("PreparationTare");
        Assert.That(oldTare == null || !oldTare.gameObject.activeInHierarchy,
            Is.True, "An older saved Room 6 copy must use the new balance hold.");
    }

    [Test]
    public void RebuiltWorkupControlsHaveThreeUnitSpacingAndOpenWalkingLanes()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Physics2D.SyncTransforms();
        Bounds area = Pad("Station5Area");
        string[] names = { "PolishFeed", "WorkupWarmEthanol",
            "WorkupCooling", "WorkupFilter", "WorkupColdRinseWater",
            "WorkupHotRinseWater", "WorkupRestart" };
        foreach (string name in names)
        {
            Transform control = trial.Find(name);
            Assert.That(control, Is.Not.Null, name);
            Assert.That(area.Contains(control.position), Is.True, name);
            Assert.That(control.GetComponent<BoxCollider2D>()?.isTrigger, Is.True, name);
        }
        for (int i = 0; i < names.Length; i++)
            for (int j = i + 1; j < names.Length; j++)
            {
                BoxCollider2D a = trial.Find(names[i]).GetComponent<BoxCollider2D>();
                BoxCollider2D b = trial.Find(names[j]).GetComponent<BoxCollider2D>();
                float centerDistance = Vector2.Distance(a.bounds.center, b.bounds.center);
                Assert.That(centerDistance, Is.GreaterThanOrEqualTo(3f),
                    names[i] + " / " + names[j]);
                if (Mathf.Abs(a.bounds.center.x - b.bounds.center.x) < 0.5f ||
                    Mathf.Abs(a.bounds.center.y - b.bounds.center.y) < 0.5f)
                {
                    float clearDistance = Mathf.Abs(a.bounds.center.x - b.bounds.center.x) < 0.5f
                        ? Mathf.Abs(a.bounds.center.y - b.bounds.center.y) -
                          (a.bounds.extents.y + b.bounds.extents.y)
                        : Mathf.Abs(a.bounds.center.x - b.bounds.center.x) -
                          (a.bounds.extents.x + b.bounds.extents.x);
                    Assert.That(clearDistance, Is.GreaterThanOrEqualTo(2.5f),
                        names[i] + " / " + names[j] + " walking lane");
                }
            }
        Assert.That(trial.Find("PolishFeed").position.x,
            Is.GreaterThan(trial.Find("WorkupWarmEthanol").position.x));
        Assert.That(trial.Find("WorkupWarmEthanol").position.x,
            Is.GreaterThan(trial.Find("WorkupCooling").position.x));
        Assert.That(trial.Find("WorkupCooling").position.x,
            Is.GreaterThan(trial.Find("WorkupFilter").position.x));
        AspirinTrialSample2D shelf = trial.Find("PolishedSampleShelf")
            .GetComponent<AspirinTrialSample2D>();
        Assert.That(shelf.DryWorkupPosition.x,
            Is.LessThan(trial.Find("WorkupFilter").position.x));
        Assert.That(shelf.DryWorkupPosition.y,
            Is.LessThan(trial.Find("WorkupFilter").position.y));
    }

    [Test]
    public void MigratedRoomHasSixSeparatedWorldStationsAndCarrierHandoffs()
    {
        Assert.That(Pad("Station6Area"), Is.Not.Null);
        foreach (string name in new[] { "StarterDispatchPad",
            "StarterToPreparationBelt", "PreparationIntake", "PreparationBalance",
            "PreparationLoad", "PreparedFlaskBelt", "ReactionFlaskIntake" })
            Assert.That(trial.Find(name), Is.Not.Null, name);
        Assert.That(trial.Find("StarterDispatchPad")
            .GetComponent<AspirinTrialControl2D>().Kind,
            Is.EqualTo(AspirinTrialControlKind.DispatchHeldStarter));
        Assert.That(trial.Find("StructureAnalyzer"), Is.Null);
        Assert.That(trial.Find("SiteChoice"), Is.Null);
        Assert.That(trial.Find("PartnerDock").position.x,
            Is.GreaterThan(trial.Find("ReactionFlaskIntake").position.x));
    }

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
        // Exercise the same old-scene replacement path used on room entry.
        // The licensed scene setup command persists this rebuilt hierarchy.
        AspirinTrialRoomBuilder2D.Build(room);
        trial = room.Find("Room6_ConnectedTrial");
        AspirinTrialRoomBuilder2D.RefreshExistingWayfinding(room, trial);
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
        Assert.That(trial.GetComponentsInChildren<AspirinTrialStarterRackItem2D>(true).Length,
            Is.EqualTo(4));
        AspirinTrialModel2D[] models =
            trial.GetComponentsInChildren<AspirinTrialModel2D>(true);
        Assert.That(models.Length, Is.EqualTo(4));
        Assert.That(models.Select(item => item.Partner), Is.EquivalentTo(new[] {
            AspirinTrialPartner.EthanoicAnhydride,
            AspirinTrialPartner.PropanoicAnhydride,
            AspirinTrialPartner.EthanoicAcid,
            AspirinTrialPartner.Ethanol
        }));
        Assert.That(models.All(item => !item.IsStarter), Is.True);
        Assert.That(models.All(item => item.GetComponent<PushableObject>() != null),
            Is.True);
        AspirinTrialDock2D[] docks =
            trial.GetComponentsInChildren<AspirinTrialDock2D>(true);
        Assert.That(docks.Length, Is.EqualTo(1));
        Assert.That(docks[0].IsStarterDock, Is.False);
        Assert.That(docks[0].name, Is.EqualTo("PartnerDock"));
        Assert.That(trial.Find("StarterDock"), Is.Null);
        Assert.That(trial.Find("StarterDockLabel"), Is.Null);
        Assert.That(trial.GetComponentsInChildren<AspirinTrialSample2D>(true).Length,
            Is.EqualTo(3));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialRail2D>(true).Length,
            Is.EqualTo(12));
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
        float mainlineY = rails.Single(item => item.Kind == AspirinTrialRailKind.Aqueous)
            .Waypoints[0].y;
        Assert.That(rails.Single(item => item.Kind == AspirinTrialRailKind.Cooling)
            .Waypoints.Any(point => point.y > mainlineY + 2f), Is.True);
        Assert.That(rails.Single(item => item.Kind == AspirinTrialRailKind.Distillation)
            .Waypoints.Any(point => point.y < mainlineY - 2f), Is.True);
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
        Assert.That(tableArt.sprite.name, Is.EqualTo("MentorReviewDesk"));
        Assert.That(tableArt.bounds.size.x,
            Is.GreaterThan(tableArt.bounds.size.y * 3f));
        Assert.That(room.Find("PlayerSpawn")?.CompareTag("PlayerSpawn"), Is.True);
        Assert.That(room.Find("ArrivalTrigger")?.GetComponent<LevelEntryTrigger>(),
            Is.Not.Null);
        Assert.That(room.Find("Route_room6_level1")
            ?.GetComponent<FellowLabmateRoute2D>()?.Validate(out _), Is.True);
        Assert.That(room.GetComponent<LevelManager>()?.GetLevelId(),
            Is.EqualTo("room6_level1"));
    }

    [Test]
    public void SavedArtistConveyorsCoverTheFourHandoffsAndIsolationRoutes()
    {
        Transform art = trial.Find("Artist Conveyor Artwork");
        Assert.That(art, Is.Not.Null);
        foreach (string name in new[] { "StarterToPreparationBelt", "PreparedFlaskBelt",
            "ReactionToIsolationBelt", "CrudeToWorkupBelt", "Isolation Tracks", "Paper Feed Tracks" })
        {
            SpriteRenderer[] parts = art.Find(name).GetComponentsInChildren<SpriteRenderer>();
            Assert.That(parts, Is.Not.Empty, name);
            foreach (SpriteRenderer part in parts)
                Assert.That(part.sprite.texture.name, Does.StartWith("conveyor_"), part.name);
        }
        foreach (var belt in trial.GetComponentsInChildren<AspirinTrialHandoffBelt2D>())
            Assert.That(belt.GetComponentsInChildren<SpriteRenderer>().Any(part => part.enabled &&
                (part.name.StartsWith("Rail") || part.name.StartsWith("Tie_"))), Is.False, belt.name);
        foreach (var rail in trial.GetComponentsInChildren<AspirinTrialRail2D>())
            Assert.That(rail.GetComponentsInChildren<SpriteRenderer>().Any(part => part.enabled), Is.False, rail.name);
        Assert.That(art.Find("Isolation Tracks").GetComponentsInChildren<SpriteRenderer>()
            .Count(part => Vector2.Distance(part.transform.position, new Vector2(29f, -12f)) < 0.001f),
            Is.EqualTo(1), "A shared crossing must have one junction, without stacked rails.");
    }

    [Test]
    public void SavedDoorsUseDirectionalArtAndOneSouthThreshold()
    {
        Transform layout = room.Find("Room6StationRooms");
        string[] art = { "door_east_open", "door_east_open", "door_north_open", "door_west_open", "door_west_open" };
        for (int index = 1; index <= 5; index++)
        {
            Transform doorway = layout.Find("Station" + index + "Doorway");
            SpriteRenderer door = doorway.Find("OpenDoorArt").GetComponent<SpriteRenderer>();
            Assert.That(door.sprite.name, Is.EqualTo(art[index - 1]));
            Assert.That(doorway.GetComponent<BoxCollider2D>(), Is.Null);
            if (index == 3)
            {
                SpriteRenderer threshold = doorway.Find("Threshold").GetComponent<SpriteRenderer>();
                Assert.That(threshold.sprite.name, Is.EqualTo("door_south_threshold"));
                Assert.That(threshold.drawMode, Is.EqualTo(SpriteDrawMode.Simple));
            }
            else
            {
                Assert.That(doorway.Find("Threshold"), Is.Null, "Only the south view uses that sprite.");
                Assert.That(doorway.Find("NorthJamb"), Is.Not.Null);
                Assert.That(doorway.Find("SouthJamb"), Is.Not.Null);
            }
        }
    }

    [Test]
    public void SavedStationRoomsFrameTheSixStepsOfTheSameTrial()
    {
        RoomCameraZone2D[] zones = scene.GetRootGameObjects()
            .SelectMany(item => item.GetComponentsInChildren<RoomCameraZone2D>(true))
            .ToArray();
        Assert.That(zones.Length, Is.EqualTo(6));
        Transform layout = room.Find("Room6StationRooms");
        string[] floors = { "floor_2_thin", "floor_3_thin", "floor_4_thin", "floor_5_thin",
            "floor_6_thin", "floors_walls" };
        for (int index = 1; index <= 6; index++)
        {
            RoomCameraZone2D zone = zones.Single(item => item.ZoneId == "room6_station" + index);
            Transform pad = trial.Find("Station" + index + "Area");
            Assert.That(zone.Contains(pad.position), Is.True, zone.ZoneId);
            Assert.That(zones.Count(item => item.Contains(pad.position)), Is.EqualTo(1));
            Assert.That(pad.GetComponent<SpriteRenderer>().enabled, Is.False, pad.name);
            var floor = layout.Find("Station" + index + "Tiles").GetComponent<SpriteRenderer>();
            Assert.That(floor.sprite.texture.name, Is.EqualTo(floors[index - 1]));
            Assert.That(floor.drawMode, Is.EqualTo(SpriteDrawMode.Tiled));
        }
        Assert.That(zones.Single(item => item.ZoneId == "room6_station1")
            .Contains(room.Find("PlayerSpawn").position), Is.True);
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
    public void RebuildingTwiceRetainsOneGuideWallAndTheConnectedEnding()
    {
        AspirinCaseEndScreen2D ending = trial.Find("EndingCanvas")
            ?.GetComponent<AspirinCaseEndScreen2D>();
        Assert.That(ending, Is.Not.Null);
        var narrativeField = typeof(AspirinCaseEndScreen2D).GetField("trialNarrative",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        Assert.That(narrativeField, Is.Not.Null);

        for (int i = 0; i < 2; i++)
        {
            AspirinTrialController2D rebuilt = AspirinTrialRoomBuilder2D.Rebuild(room);
            trial = room.Find("Room6_ConnectedTrial");
            Assert.That(rebuilt, Is.SameAs(trial?.GetComponent<AspirinTrialController2D>()));
            Assert.That(room.GetComponentsInChildren<AspirinTrialController2D>(true).Length,
                Is.EqualTo(1));
            Assert.That(trial.GetComponentsInChildren<BoxCollider2D>(true)
                .Count(item => item.name == "Room6GuideWall"), Is.EqualTo(1));
            Assert.That(room.GetComponentsInChildren<AspirinCaseEndScreen2D>(true).Length,
                Is.EqualTo(1));
            Assert.That(trial.Find("EndingCanvas")?.GetComponent<AspirinCaseEndScreen2D>(),
                Is.SameAs(ending));
            Assert.That(narrativeField.GetValue(ending),
                Is.SameAs(trial.GetComponent<AspirinTrialNarrative2D>()));
        }
    }

    [Test]
    public void SixStationPadsContainTheirEquipmentAndLeaveOpenWalkingGaps()
    {
        Bounds starter = Pad("Station1Area");
        Bounds inspect = Pad("Station2Area");
        Bounds reaction = Pad("Station3Area");
        Bounds purification = Pad("Station4Area");
        Bounds polishing = Pad("Station5Area");
        Bounds review = Pad("Station6Area");

        Assert.That(inspect.size.x, Is.LessThanOrEqualTo(18.5f),
            "Station 2 should be compact enough to give Station 3 more space.");
        Assert.That(reaction.size.x, Is.GreaterThanOrEqualTo(31.5f),
            "Station 3 needs a wider apparatus and reagent workspace.");

        Assert.That(inspect.min.x - starter.max.x, Is.GreaterThanOrEqualTo(4f));
        Assert.That(reaction.min.x - inspect.max.x, Is.GreaterThanOrEqualTo(4f));
        Assert.That(polishing.min.x - review.max.x, Is.GreaterThanOrEqualTo(2.5f));
        Assert.That(purification.min.x - polishing.max.x, Is.GreaterThanOrEqualTo(3.5f));
        Assert.That(reaction.min.y - purification.max.y, Is.GreaterThanOrEqualTo(5f));
        Assert.That(starter.min.y, Is.GreaterThan(review.max.y));
        Assert.That(inspect.min.y, Is.GreaterThan(polishing.max.y));

        foreach (AspirinTrialStarterRackItem2D item in
                 trial.GetComponentsInChildren<AspirinTrialStarterRackItem2D>(true))
            Assert.That(starter.Contains(item.transform.position), Is.True, item.name);
        foreach (AspirinTrialModel2D model in
                 trial.GetComponentsInChildren<AspirinTrialModel2D>(true))
            Assert.That(reaction.Contains(model.transform.position), Is.True, model.name);
        Assert.That(starter.Contains(trial.Find("StarterDispatchPad").position), Is.True);
        foreach (string name in new[] { "PreparationIntake", "PreparationBalance",
            "PreparationAddStarter", "PreparationRemoveStarter",
            "PreparationFlask", "PreparationLoad" })
            Assert.That(inspect.Contains(trial.Find(name).position), Is.True, name);
        Assert.That(reaction.Contains(trial.Find("ReactionFlaskIntake").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("PartnerDock").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("LiquidGraduatedCylinder").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("CatalystDropper").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("BathArtSlot").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("RunButton").position), Is.True);
        Assert.That(reaction.Contains(trial.Find("ReactionVialShelf").position), Is.True);
        Assert.That(purification.Contains(trial.Find("Station4IceWaterSource").position), Is.True);
        Assert.That(purification.Contains(trial.Find("Station4QuenchReceiver").position), Is.True);
        Assert.That(trial.Find("CrudeColdRinse"), Is.Null);
        Assert.That(trial.Find("CrudeHotRinse"), Is.Null);
        Assert.That(purification.Contains(trial.Find("Station4VialReceiver").position), Is.True);
        Assert.That(trial.Find("FeedLever").gameObject.activeInHierarchy, Is.False);
        Assert.That(purification.Contains(trial.Find("SendButton").position), Is.True);
        Assert.That(purification.Contains(trial.Find("ResultJarShelf").position), Is.True);
        Assert.That(polishing.Contains(trial.Find("PolishFeed").position), Is.True);
        foreach (string name in new[] { "WorkupWarmEthanol",
            "WorkupCooling", "WorkupFilter", "WorkupColdRinseWater",
            "WorkupHotRinseWater", "WorkupRestart" })
            Assert.That(polishing.Contains(trial.Find(name).position), Is.True, name);
        Assert.That(polishing.Contains(trial.Find("PolishedSampleShelf").position), Is.True);
        Assert.That(review.Contains(trial.Find("MentorCheckingTable").position), Is.True);
        Assert.That(review.Contains(trial.Find("Mentor_Aspirin_Trial").position), Is.True);
    }

    [Test]
    public void OneGuideWallDirectsTravelThroughAnEastOpeningInsideOneRoom()
    {
        Transform wall = trial.Find("Room6GuideWall");
        Assert.That(wall, Is.Not.Null);
        BoxCollider2D collider = wall.GetComponent<BoxCollider2D>();
        Assert.That(collider, Is.Not.Null);
        Assert.That(collider.isTrigger, Is.False);
        Assert.That(collider.bounds.min.x, Is.LessThanOrEqualTo(Pad("Station1Area").min.x));
        Assert.That(collider.bounds.max.x, Is.LessThan(30f));
        Assert.That(room.Find("WallEast").position.x - collider.bounds.max.x,
            Is.GreaterThanOrEqualTo(10f));
        Assert.That(collider.bounds.center.y, Is.GreaterThan(Pad("Station4Area").max.y));
        Assert.That(collider.bounds.center.y, Is.LessThan(Pad("Station3Area").min.y));
        Assert.That(trial.GetComponentsInChildren<BoxCollider2D>(true)
            .Count(item => item.name == "Room6GuideWall"), Is.EqualTo(1));
    }

    [Test]
    public void SavedSceneContainsNewHandoffsAndNoDarkSightlineCover()
    {
        // Read the serialized scene directly: SetUp repairs old layouts in
        // memory, so hierarchy checks alone cannot catch a stale saved file.
        string saved = File.ReadAllText(ScenePath);
        Assert.That(saved, Does.Not.Contain("m_Name: Room6LowerRowSightline"));
        Assert.That(saved, Does.Contain("m_Name: HeaterParked"));
        Assert.That(saved, Does.Contain("m_Name: ReactionToIsolationBelt"));
        Assert.That(saved, Does.Contain("m_Name: CrudeToWorkupBelt"));
        Assert.That(saved, Does.Not.Contain("m_Name: PolishedToMentorBelt"));
        Assert.That(saved, Does.Not.Contain("m_Name: CrudeDiagnosticBelt"));
        Assert.That(saved, Does.Contain("m_Name: Station4ProcessGuard"));
        Assert.That(saved, Does.Contain("m_Name: WorkupSpecimenVisual"));
        Assert.That(saved, Does.Contain("m_Name: Station4VialReceiver"));
        Assert.That(saved, Does.Contain("m_Name: Station4IceWaterSource"));
        Assert.That(saved, Does.Contain("m_Name: Station4QuenchReceiver"));
        Assert.That(saved, Does.Contain("m_Name: Station4EastWestLayoutV2"));
        Assert.That(saved, Does.Contain("m_Name: Push_WarmBath"));
        Assert.That(saved, Does.Contain("m_Name: Push_ReactionVessel"));
        Assert.That(saved, Does.Contain("m_Name: Station4PaperFeedLever"));
        Assert.That(saved, Does.Contain("m_Name: Station4MatchingPaperFeedRail"));
        Assert.That(saved, Does.Contain("m_Name: Station4SmallPaperFeedRail"));
        Assert.That(saved, Does.Contain("m_Name: Station4VacuumCoupler"));
        Assert.That(saved, Does.Contain("m_Name: Station4ReceivingFlask"));
        Assert.That(saved, Does.Contain("m_Name: Station4EarlyFittedPaper"));
        Assert.That(saved, Does.Contain("m_Name: Station4EarlyVacuumHose"));
        Assert.That(saved, Does.Contain("m_Name: Station4FilterFeedRouteV4"));
        SerializedObject feed = new SerializedObject(trial.Find("Station4PaperFeedLever")
            .GetComponent<AspirinTrialFilterSetup2D>());
        Assert.That(feed.FindProperty("matchingFeedRail").objectReferenceValue,
            Is.SameAs(trial.Find("Station4MatchingPaperFeedRail")
                .GetComponent<AspirinTrialRail2D>()));
        Assert.That(feed.FindProperty("smallFeedRail").objectReferenceValue,
            Is.SameAs(trial.Find("Station4SmallPaperFeedRail")
                .GetComponent<AspirinTrialRail2D>()));
    }

    [Test]
    public void StationFourRunsFromEastInputToWestCrudeCollector()
    {
        Transform input = trial.Find("Station4VialReceiver");
        Transform quench = trial.Find("Station4QuenchReceiver");
        Transform result = trial.Find("ResultJarShelf");
        AspirinTrialRail2D feed = trial.Find("OneSampleConveyor")
            .GetComponentsInChildren<AspirinTrialRail2D>(true)
            .Single(rail => rail.Kind == AspirinTrialRailKind.Feed);
        AspirinTrialRail2D solid = trial.Find("OneSampleConveyor")
            .GetComponentsInChildren<AspirinTrialRail2D>(true)
            .Single(rail => rail.Kind == AspirinTrialRailKind.RetainedSolid);
        Assert.That(input.position.x, Is.EqualTo(quench.position.x).Within(0.1f),
            "The receiving, water, and quench controls share a clear east-side lane.");
        Assert.That(input.position.y, Is.GreaterThan(quench.position.y));
        Assert.That(quench.position.x, Is.GreaterThan(result.position.x));
        Assert.That(feed.Waypoints[0].x,
            Is.GreaterThan(feed.Waypoints[feed.Waypoints.Length - 1].x));
        Assert.That(solid.Waypoints[0].x,
            Is.GreaterThan(solid.Waypoints[solid.Waypoints.Length - 1].x));
        Assert.That(trial.Find("Station4ProcessGuard")
            .GetComponent<BoxCollider2D>().bounds.min.x - result.position.x,
            Is.GreaterThan(1.5f));
    }

    [Test]
    public void StationFourIceWaterArtHasOnlyOneInteractableTrigger()
    {
        foreach (string name in new[] { "Station4IceWaterSource",
            "Station4QuenchReceiver" })
        {
            Transform control = trial.Find(name);
            Assert.That(control.GetComponent<BoxCollider2D>().isTrigger, Is.True);
            Assert.That(control.GetComponentsInChildren<Collider2D>(true)
                .Count(collider => collider.transform.IsChildOf(control)),
                Is.EqualTo(1), name + " must not lose E focus on a child exit");
        }
    }

    [Test]
    public void RuntimeRefreshRestoresAHeaterParkingTargetInAnOlderScene()
    {
        Object.DestroyImmediate(trial.Find("HeaterParked").gameObject);
        AspirinTrialRoomBuilder2D.RefreshExistingWayfinding(room, trial);

        Transform parked = trial.Find("HeaterParked");
        Assert.That(parked, Is.Not.Null);
        Assert.That(parked.position, Is.EqualTo(new Vector3(20f, 8.5f, 0f)));
        var heater = new SerializedObject(trial.Find("Push_Heater")
            .GetComponent<AspirinTrialHeater2D>());
        Assert.That(heater.FindProperty("parked").objectReferenceValue,
            Is.EqualTo(parked));
        var push = new SerializedObject(trial.Find("Push_Heater")
            .GetComponent<PushableObject>());
        Assert.That(push.FindProperty("lockToAxis").boolValue, Is.True);
        Assert.That(push.FindProperty("axisLock").enumValueIndex, Is.EqualTo(1));
    }

    [Test]
    public void LowerRowIsHiddenUntilThePlayerApproachesStationThree()
    {
        Transform cover = trial.Find("Room6LowerRowSightline");
        Assert.That(cover, Is.Null,
            "Camera framing should stop at the guide wall without a dark cover.");
    }

    [Test]
    public void RebuildHasNoSouthCover()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Assert.That(trial.Find("Room6LowerRowSightline"), Is.Null);
        Assert.That(room.GetComponent<Room6InteriorViewportLimit2D>(), Is.Not.Null);
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Assert.That(trial.Find("Room6LowerRowSightline"), Is.Null);
        Assert.That(room.GetComponents<Room6InteriorViewportLimit2D>().Length,
            Is.EqualTo(1));
    }

    [Test]
    public void StationThreeHeaterAndResultHaveSeparateWorkingSpots()
    {
        Transform heater = trial.Find("Push_Heater");
        Transform pour = trial.Find("LiquidPour");
        Transform park = trial.Find("HeaterParked");
        Transform stop = trial.Find("HeaterStop");
        Transform result = trial.Find("ReactionVialShelf");
        Transform dock = trial.Find("PartnerDock");
        Assert.That(heater.Find("HeaterName")?.GetComponent<TMP_Text>()?.text,
            Is.EqualTo("HEATER"));
        Assert.That(heater.position, Is.EqualTo(park.position));
        Assert.That(park.position.y, Is.EqualTo(stop.position.y).Within(0.1f));
        Assert.That(Vector2.Distance(heater.position, pour.position),
            Is.GreaterThanOrEqualTo(3.5f));
        Assert.That(heater.GetComponent<BoxCollider2D>().bounds.Intersects(
            pour.GetComponent<BoxCollider2D>().bounds), Is.False);
        Assert.That(Vector2.Distance(result.position, dock.position),
            Is.GreaterThanOrEqualTo(5f));
        Assert.That(Vector2.Distance(result.position,
            trial.Find("CatalystDropper").position), Is.GreaterThanOrEqualTo(3.5f));
        Assert.That(Vector2.Distance(trial.Find("VesselLift").position,
            dock.position), Is.GreaterThanOrEqualTo(3f));
        foreach (var pair in new[] {
            ("HeaterParkedLabel", "LiquidPourLabel"),
            ("HeaterStopLabel", "RunButtonLabel"),
            ("ReactionVialShelfLabel", "CatalystDropperLabel"),
            ("RigWarmStatus", "PartnerFragment_Ethanol"),
            ("PartnerDockLabel", "BathLabel") })
            Assert.That(LabelRect(pair.Item1).Overlaps(LabelRect(pair.Item2)),
                Is.False, pair.Item1 + " / " + pair.Item2);
    }

    [Test]
    public void RebuiltReactionAndQuenchStationsHaveCoherentPhysicalStations()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Physics2D.SyncTransforms();
        Transform bath = trial.Find("BathArtSlot");
        Transform warmStop = trial.Find("HeaterStop");
        Transform dock = trial.Find("PartnerDock");
        Transform cylinder = trial.Find("LiquidGraduatedCylinder");
        Transform pour = trial.Find("LiquidPour");
        Assert.That(Mathf.Abs(bath.position.x - warmStop.position.x),
            Is.LessThan(0.5f), "The heater should run below its own bath.");
        Assert.That(Vector2.Distance(dock.position, cylinder.position),
            Is.LessThan(5f));
        Assert.That(Vector2.Distance(dock.position, pour.position),
            Is.LessThan(6f));
        Assert.That(trial.Find("FeedLever").gameObject.activeInHierarchy,
            Is.False);
        Assert.That(trial.Find("IceWaterAddition").gameObject.activeInHierarchy,
            Is.False);
        foreach (string name in new[] { "Station4IceWaterSource",
            "Station4QuenchReceiver" })
        {
            Transform station = trial.Find(name);
            Assert.That(station.GetComponent<AspirinTrialIceWater2D>(),
                Is.Not.Null, name);
            Assert.That(station.GetComponent<BoxCollider2D>().isTrigger,
                Is.True, name);
            Assert.That(station.position.x,
                Is.GreaterThan(trial.Find("Station4ProcessGuard")
                    .GetComponent<BoxCollider2D>().bounds.max.x + 1f), name);
        }
        Assert.That(trial.Find("WorkupColdRinseWater").position.x,
            Is.GreaterThan(-8f));
        Assert.That(trial.Find("WorkupHotRinseWater").position.x,
            Is.GreaterThan(trial.Find("WorkupColdRinseWater").position.x + 4f));
    }

    [Test]
    public void StationThreeHasOneVesselLiftAndAReachableParkedHeaterLane()
    {
        Bounds station = Pad("Station3Area");
        AspirinTrialControl2D[] lifts = trial
            .GetComponentsInChildren<AspirinTrialControl2D>(true)
            .Where(item => item.Kind == AspirinTrialControlKind.LiftVessel)
            .ToArray();
        Assert.That(lifts.Length, Is.EqualTo(1));
        AspirinTrialControl2D lift = lifts[0];
        BoxCollider2D trigger = lift.GetComponent<BoxCollider2D>();
        Assert.That(trigger, Is.Not.Null);
        Assert.That(trigger.isTrigger, Is.True);
        Assert.That(station.Contains(lift.transform.position), Is.True);
        Assert.That(lift.PromptText, Does.Contain("lift vessel").IgnoreCase);

        Transform parked = trial.Find("HeaterParked");
        Transform dock = trial.Find("HeaterStop");
        Transform heater = trial.Find("Push_Heater");
        Assert.That(parked, Is.Not.Null);
        Assert.That(dock, Is.Not.Null);
        Assert.That(heater, Is.Not.Null);
        Assert.That(station.Contains(parked.position), Is.True);
        Assert.That(station.Contains(dock.position), Is.True);
        Assert.That(parked.position.y, Is.EqualTo(dock.position.y).Within(0.1f));
        Assert.That(Vector2.Distance(parked.position, dock.position),
            Is.GreaterThan(2f));
        Assert.That(Vector2.Distance(parked.position, trial.Find("RunButton").position),
            Is.GreaterThan(1.5f));
        Assert.That(Vector2.Distance(lift.transform.position,
            trial.Find("ReactionVialShelf").position), Is.GreaterThan(1.5f));
        Assert.That(trial.Find("RestStand"), Is.Null);
    }

    [Test]
    public void RebuildKeepsWarmStatusAndTheTwoRowsOfThreeStations()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Assert.That(trial.Find("RigWarmStatus")?.GetComponent<TMP_Text>(),
            Is.Not.Null);
        Assert.That(trial.Find("VesselLift")?.GetComponent<AspirinTrialControl2D>(),
            Is.Not.Null);
        Assert.That(trial.Find("HeaterParked"), Is.Not.Null);
        Assert.That(trial.GetComponentsInChildren<BoxCollider2D>(true)
            .Count(item => item.name == "Room6GuideWall"), Is.EqualTo(1));
        Transform[] top = { trial.Find("Station1Area"), trial.Find("Station2Area"),
            trial.Find("Station3Area") };
        Transform[] bottom = { trial.Find("Station6Area"), trial.Find("Station5Area"),
            trial.Find("Station4Area") };
        Assert.That(top.All(item => item != null), Is.True);
        Assert.That(bottom.All(item => item != null), Is.True);
        Assert.That(top.All(item => item.position.y > 0f), Is.True);
        Assert.That(bottom.All(item => item.position.y < 0f), Is.True);
        Assert.That(top[0].position.x, Is.LessThan(top[1].position.x));
        Assert.That(top[1].position.x, Is.LessThan(top[2].position.x));
        Assert.That(bottom[0].position.x, Is.LessThan(bottom[1].position.x));
        Assert.That(bottom[1].position.x, Is.LessThan(bottom[2].position.x));
    }

    [Test]
    public void MovedPushablesResetInsideTheReactionStation()
    {
        Bounds reaction = Pad("Station3Area");
        foreach (AspirinTrialModel2D model in
                 trial.GetComponentsInChildren<AspirinTrialModel2D>(true))
        {
            Assert.That(model.Home, Is.EqualTo(model.transform.position), model.name);
            Assert.That(reaction.Contains(model.Home), Is.True, model.name);
        }
        AspirinTrialHeater2D heater = trial.Find("Push_Heater")
            ?.GetComponent<AspirinTrialHeater2D>();
        Assert.That(heater, Is.Not.Null);
        var homeField = typeof(AspirinTrialHeater2D).GetField("home",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        Assert.That(homeField, Is.Not.Null);
        Vector3 heaterHome = (Vector3)homeField.GetValue(heater);
        Assert.That(heaterHome, Is.EqualTo(heater.transform.position));
        Assert.That(reaction.Contains(heaterHome), Is.True);
    }

    [Test]
    public void StarterRackOffersFourSeparateReachableETriggers()
    {
        Bounds station = Pad("Station1Area");
        AspirinTrialStarterRackItem2D[] rack =
            trial.GetComponentsInChildren<AspirinTrialStarterRackItem2D>(true)
                .OrderBy(item => item.transform.position.x).ToArray();
        Assert.That(rack.Select(item => item.Starter), Is.EquivalentTo(new[] {
            AspirinTrialStarter.SalicylicAcid,
            AspirinTrialStarter.BenzoicAcid,
            AspirinTrialStarter.MethylSalicylate,
            AspirinTrialStarter.Phenol
        }));

        BoxCollider2D previous = null;
        TMP_Text previousLabel = null;
        foreach (AspirinTrialStarterRackItem2D item in rack)
        {
            BoxCollider2D trigger = item.GetComponent<BoxCollider2D>();
            var jar = item.transform.Find("SampleArtSlot").GetComponent<SpriteRenderer>();
            var worktop = item.transform.Find("StarterWorktop").GetComponent<SpriteRenderer>();
            Assert.That(jar.sprite.name, Is.EqualTo(item.Starter switch
            {
                AspirinTrialStarter.MethylSalicylate => "JARS_39",
                AspirinTrialStarter.Phenol => "tinyAssets_13",
                _ => "JARS_34"
            }));
            Assert.That(jar.bounds.center.x, Is.EqualTo(worktop.bounds.center.x).Within(0.01f));
            Assert.That(worktop.bounds.max.y - jar.bounds.min.y, Is.InRange(0.2f, 0.4f));
            var formula = (RectTransform)trial.Find("StarterGroups_" + item.Starter);
            Assert.That(formula.anchoredPosition.y, Is.LessThan(
                trial.InverseTransformPoint(worktop.bounds.min).y - 0.4f));
            TMP_Text label = trial.Find("StarterRackLabel_" + item.Starter)
                ?.GetComponent<TMP_Text>();
            Assert.That(item.gameObject.activeInHierarchy, Is.True, item.name);
            Assert.That(trigger, Is.Not.Null, item.name);
            Assert.That(label, Is.Not.Null, item.name);
            Assert.That(trigger.enabled && trigger.isTrigger, Is.True, item.name);
            Assert.That(item.PromptText, Does.StartWith("E: "), item.name);
            Assert.That(trigger.bounds.min.x, Is.GreaterThan(station.min.x), item.name);
            Assert.That(trigger.bounds.max.x, Is.LessThan(station.max.x), item.name);
            Assert.That(trigger.bounds.min.y, Is.GreaterThan(station.min.y), item.name);
            Assert.That(trigger.bounds.max.y, Is.LessThan(station.max.y), item.name);
            if (previous != null)
                Assert.That(trigger.bounds.min.x - previous.bounds.max.x,
                    Is.GreaterThanOrEqualTo(1f), item.name);
            if (previousLabel != null)
                Assert.That(label.transform.position.x - label.rectTransform.sizeDelta.x * 0.5f -
                    (previousLabel.transform.position.x +
                     previousLabel.rectTransform.sizeDelta.x * 0.5f),
                    Is.GreaterThanOrEqualTo(0.05f), item.name);
            previous = trigger;
            previousLabel = label;
        }

        AspirinTrialControl2D dispatch =
            trial.Find("StarterDispatchPad")?.GetComponent<AspirinTrialControl2D>();
        Assert.That(dispatch, Is.Not.Null);
        BoxCollider2D padTrigger = dispatch.GetComponent<BoxCollider2D>();
        Assert.That(padTrigger.enabled && padTrigger.isTrigger, Is.True);
        Assert.That(dispatch.PromptText, Does.StartWith("E: "));
        Assert.That(station.Contains(dispatch.transform.position), Is.True);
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

    [Test]
    public void StationSixHasOnlyMentorAsTheQualityReviewer()
    {
        TMP_Text mentor = trial.Find("MentorTableLabel")?.GetComponent<TMP_Text>();
        Assert.That(mentor, Is.Not.Null);
        foreach (string name in new[] { "QualityCheck", "QualityCheckLabel",
            "QualityAnalyzerArtSlot", "QualityReferenceLabel" })
        {
            Transform legacy = trial.Find(name);
            Assert.That(legacy == null || !legacy.gameObject.activeInHierarchy,
                Is.True, name + " should not be visible or interactive");
        }
    }

    [Test]
    public void ResultJarLabelSitsBesideTheShelfInsteadOfOnTheTracks()
    {
        TMP_Text label = trial.Find("ResultJarShelfLabel")?.GetComponent<TMP_Text>();
        Transform shelf = trial.Find("ResultJarShelf");
        Assert.That(label, Is.Not.Null);
        Assert.That(shelf, Is.Not.Null);
        BoxCollider2D process = trial.Find("Station4ProcessGuard")
            ?.GetComponent<BoxCollider2D>();
        Assert.That(process, Is.Not.Null);
        Physics2D.SyncTransforms();
        float labelLeft = label.transform.position.x -
            label.rectTransform.sizeDelta.x * 0.5f;
        float labelRight = label.transform.position.x +
            label.rectTransform.sizeDelta.x * 0.5f;
        Assert.That(process.bounds.min.x - labelRight,
            Is.GreaterThanOrEqualTo(0.08f),
            "The result label belongs in the west alcove, outside the track guard.");
        Assert.That(labelLeft - Pad("Station5Area").max.x,
            Is.GreaterThanOrEqualTo(1f));
        Assert.That(label.transform.position.y, Is.LessThan(shelf.position.y));
    }

    [Test]
    public void PolishedShelfLabelDoesNotCoverWorkupLabels()
    {
        Rect shelf = LabelRect("PolishedSampleShelfLabel");
        foreach (string name in new[] { "WorkupSpecimenStatus",
            "WorkupWaterChoiceGuide", "WorkupColdRinseWaterLabel",
            "WorkupHotRinseWaterLabel" })
        {
            if (name == "WorkupWaterChoiceGuide" && trial.Find(name) == null)
                continue;
            Assert.That(shelf.Overlaps(LabelRect(name)), Is.False,
                "The output label must not cover the specimen cue or water choices: " + name);
        }
    }

    [Test]
    public void WorkupAndQualityEachHaveNearbyWorldFeedback()
    {
        TMP_Text workup = trial.Find("PolishingNotice")?.GetComponent<TMP_Text>();
        TMP_Text quality = trial.Find("QualityNotice")?.GetComponent<TMP_Text>();
        Assert.That(workup, Is.Not.Null);
        Assert.That(quality, Is.Not.Null);
        Bounds polishing = Pad("Station5Area");
        Assert.That(workup.transform.position.x,
            Is.InRange(polishing.min.x, polishing.max.x));
        Assert.That(workup.transform.position.y,
            Is.InRange(polishing.min.y, polishing.max.y),
            "Polishing status stays inside its expanded work area.");
        Assert.That(Pad("Station6Area").Contains(quality.transform.position), Is.True);
        TMP_Text option = trial.Find("WorkupStep2")?.GetComponent<TMP_Text>();
        Assert.That(option, Is.Not.Null);
        float optionTop = option.transform.position.y + option.rectTransform.sizeDelta.y * 0.5f;
        float noticeBottom = workup.transform.position.y - workup.rectTransform.sizeDelta.y * 0.5f;
        Assert.That(noticeBottom - optionTop, Is.GreaterThanOrEqualTo(0.14f));
    }

    [Test]
    public void StationFiveHasPhysicalHoldActionsAndNoActiveSelectorPanel()
    {
        foreach (string name in new[] { "RinseChoice", "SolventChoice",
            "RecollectChoice", "PolishRun", "DryingRack" })
        {
            Transform old = trial.Find(name);
            Assert.That(old == null || !old.gameObject.activeInHierarchy,
                Is.True, name);
        }
        string[] actions = { "WorkupWarmEthanol", "WorkupCooling",
            "WorkupFilter", "WorkupColdRinseWater",
            "WorkupHotRinseWater", "WorkupRestart" };
        foreach (string name in actions)
        {
            Transform point = trial.Find(name);
            Assert.That(point, Is.Not.Null, name);
            Assert.That(point.GetComponent<AspirinTrialWorkupStation2D>(), Is.Not.Null);
            Assert.That(point.GetComponent<BoxCollider2D>().isTrigger, Is.True);
            Assert.That(point.Find("LocalProgressFill"), Is.Not.Null);
        }
        foreach (var pair in actions.SelectMany((left, i) =>
                     actions.Skip(i + 1).Select(right => (left, right))))
            Assert.That(Vector2.Distance(trial.Find(pair.left).position,
                    trial.Find(pair.right).position),
                Is.GreaterThanOrEqualTo(3f), pair.left + " / " + pair.right);
        Assert.That(trial.Find("WorkupCoolingVessel"), Is.Not.Null);
        Assert.That(trial.Find("WorkupStep4"), Is.Not.Null);
        Assert.That(trial.Find("WorkupStep7"), Is.Null,
            "Washing and drying are successive actions at one filter unit.");
        Assert.That(trial.GetComponentsInChildren<AspirinTrialWorkupVisual2D>(true).Length,
            Is.EqualTo(1));
    }

    [Test]
    public void WorkupRouteFlowsFromIncomingJarTowardMentor()
    {
        float jarX = trial.Find("ResultJarShelf").position.x;
        float feedX = trial.Find("PolishFeed").position.x;
        float solventX = trial.Find("WarmSolventArtSlot").position.x;
        float coolingX = trial.Find("WorkupCooling").position.x;
        float filterX = trial.Find("WorkupFilter").position.x;
        float mentorX = trial.Find("MentorCheckingTable").position.x;
        Assert.That(jarX, Is.GreaterThan(feedX));
        Assert.That(feedX, Is.GreaterThan(solventX));
        Assert.That(solventX, Is.GreaterThan(coolingX));
        Assert.That(coolingX, Is.GreaterThan(filterX));
        Assert.That(filterX, Is.GreaterThan(mentorX));
        Assert.That(trial.Find("WorkupColdRinseWater").position.y,
            Is.LessThan(trial.Find("WorkupFilter").position.y));
        Assert.That(trial.Find("WorkupHotRinseWater").position.y,
            Is.LessThan(trial.Find("WorkupFilter").position.y));
        AspirinTrialSample2D output = trial.Find("PolishedSampleShelf")
            .GetComponent<AspirinTrialSample2D>();
        Assert.That(output.WetWorkupPosition.y,
            Is.LessThan(trial.Find("WorkupFilter").position.y));
        Assert.That(output.DryWorkupPosition.y,
            Is.LessThan(trial.Find("WorkupColdRinseWater").position.y));
        Assert.That(trial.Find("WorkupArrow1"), Is.Not.Null);
    }

    [Test]
    public void ShortBeltsConnectStationOneTwoAndThree()
    {
        float dispatchX = trial.Find("StarterDispatchPad").position.x;
        float prepX = trial.Find("PreparationIntake").position.x;
        float loadX = trial.Find("PreparationLoad").position.x;
        float rigX = trial.Find("ReactionFlaskIntake").position.x;
        Assert.That(dispatchX, Is.LessThan(prepX));
        Assert.That(prepX, Is.LessThan(loadX));
        Assert.That(loadX, Is.LessThan(rigX));
        Assert.That(trial.Find("StarterToPreparationBelt")
            ?.GetComponent<AspirinTrialHandoffBelt2D>(), Is.Not.Null);
        Assert.That(trial.Find("PreparedFlaskBelt")
            ?.GetComponent<AspirinTrialHandoffBelt2D>(), Is.Not.Null);
    }

    private Bounds Pad(string name)
    {
        SpriteRenderer visual = trial.Find(name)?.GetComponent<SpriteRenderer>();
        Assert.That(visual, Is.Not.Null, name);
        Assert.That(visual.GetComponent<Collider2D>(), Is.Null,
            "Station pads must not block walking or the labmate.");
        return visual.bounds;
    }

    private Rect LabelRect(string name)
    {
        TMP_Text text = trial.Find(name)?.GetComponent<TMP_Text>();
        Assert.That(text, Is.Not.Null, name);
        Vector2 center = text.transform.position;
        Vector2 size = text.rectTransform.sizeDelta;
        return new Rect(center - size * 0.5f, size);
    }
}
