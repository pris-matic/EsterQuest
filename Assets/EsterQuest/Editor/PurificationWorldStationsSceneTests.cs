using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PurificationWorldStationsSceneTests
{
    [TestCase("Room5_Level1")]
    [TestCase("Room5_Level2")]
    public void SavedPourStationsUseDirectStreamsWithoutTransferHardware(string bayName)
    {
        Transform artwork = Find(bayName).Find(PurificationConveyorPresenter2D.SavedArtworkName);
        Assert.That(artwork.Find("Direct pour stream"), Is.Not.Null);
        Assert.That(artwork.Find("Direct pour stream").GetComponent<SpriteRenderer>().enabled, Is.False);
        Assert.That(artwork.Find("Retractable intake"), Is.Null);
        Assert.That(artwork.Find("Retractable receiver coupling"), Is.Null);
    }

    [Test]
    public void SavedRoomFiveRepairsFitTheExistingConveyors()
    {
        Transform first = Find("Room5_Level1");
        Transform second = Find("Room5_Level2");
        Transform firstArt = first.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        Transform secondArt = second.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        var pedestal = firstArt.Find("Crane pedestal")?.GetComponent<SpriteRenderer>();
        Assert.That(pedestal, Is.Not.Null);
        Assert.That(pedestal.bounds.min.y, Is.GreaterThan(first.Find("CoolingStation").position.y + 0.35f));
        Assert.That(firstArt.Find("Cooling exit tray/Tray retainer left"), Is.Not.Null);
        Assert.That(firstArt.Find("Retractable intake"), Is.Null);
        Assert.That(firstArt.Find("Collector lid"), Is.Not.Null);

        Transform bench = secondArt.Find("Off-belt pickup shelf");
        Assert.That(bench, Is.Not.Null);
        SpriteRenderer pickupArt = bench.Find("Bench").GetComponent<SpriteRenderer>();
        Assert.That(pickupArt.sprite.name, Is.EqualTo("ResultPickupBench"));
        Bounds tabletop = pickupArt.bounds;
        Assert.That(tabletop.size.x, Is.EqualTo(3.2f).Within(0.05f));
        Assert.That(bench.GetComponent<BoxCollider2D>().bounds.size.x, Is.EqualTo(3.04f).Within(0.05f));
        Transform terminal = second.Find("WorkupResultShelf");
        Assert.That(tabletop.min.x, Is.LessThan(terminal.position.x - 1.42f));
        Assert.That(tabletop.max.x, Is.LessThan(terminal.position.x - 0.4f));
        Assert.That(secondArt.Find("Transfer guide mount"), Is.Null);
        Assert.That(secondArt.Find("Transfer guide hinge"), Is.Null);
        Transform landingTray = bench.Find("Pickup landing tray");
        Assert.That(landingTray, Is.Not.Null);
        Bounds landing = landingTray.GetComponent<SpriteRenderer>().bounds;
        Assert.That(landing.min.x, Is.GreaterThan(tabletop.min.x));
        Assert.That(landing.max.x, Is.LessThan(tabletop.max.x));
        Assert.That(tabletop.max.y - landing.max.y, Is.GreaterThan(0.12f));
        Assert.That(landing.min.y - tabletop.min.y, Is.GreaterThan(tabletop.size.y * 0.50f));
    }

    [TestCase("Room5_Level1", PurificationChainStage.AspirinIsolation, "room5_level1")]
    [TestCase("Room5_Level2", PurificationChainStage.Extraction, "room5_level2")]
    public void SavedAndRuntimeApparatusParkTheirTransferFittings(
        string bayName, PurificationChainStage stage, string levelId)
    {
        Transform bay = Find(bayName);
        Transform saved = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        CheckIdleArtwork(saved);
        var bench = bay.GetComponent<PurificationBenchController2D>();
        var presenter = bay.GetComponentInChildren<PurificationConveyorPresenter2D>();
        bench.Configure(stage, levelId, presenter);
        typeof(PurificationConveyorPresenter2D).GetMethod("InstallArtwork", InstanceMember)
            .Invoke(presenter, null);
        CheckIdleArtwork(bay);

        void CheckIdleArtwork(Transform root)
        {
            var renderers = root.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer => renderer.enabled).ToArray();
            Assert.That(renderers.Any(renderer => renderer.name.StartsWith("Intake ") ||
                renderer.name.StartsWith("Filter intake ") || renderer.name == "Pickup tip" ||
                renderer.name.StartsWith("Outlet tube") || renderer.name.StartsWith("Outlet nozzle")),
                Is.False, "Transfer fittings should stay retracted until the bottle docks.");
            if (stage == PurificationChainStage.AspirinIsolation)
            {
                Assert.That(renderers.Any(renderer => renderer.name == "Crane beam"), Is.True);
                Assert.That(renderers.Any(renderer => renderer.name == "Crane cable"), Is.False);
                if (root == saved)
                    Assert.That(root.Find("Crane upright").GetComponent<SpriteRenderer>().bounds.min.y,
                        Is.LessThan(root.Find("Crane pedestal").GetComponent<SpriteRenderer>().bounds.max.y),
                        "The crane upright needs to sit inside the floor mount.");
            }
            else
                Assert.That(renderers.Any(renderer => renderer.name == "Receiver transfer arm"),
                    Is.False, "Keep the belt side of the waste receiver clear while idle.");
        }
    }

    [Test]
    public void FilterSupportsSitOnTheRearRailInEveryFrame()
    {
        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        var mounted = typeof(PurificationAnimationArt).GetMethod("MountedClip", InstanceMember);
        var handoff = typeof(PurificationAnimationArt).GetMethod("Handoff", InstanceMember);
        System.Type clips = mounted.GetParameters()[0].ParameterType;
        foreach (string name in new[] { "FilterEmpty", "FilterCrystals", "PreFilter" })
        {
            object clip = System.Enum.Parse(clips, name);
            Sprite[] frames = (Sprite[])mounted.Invoke(art, new[] { clip });
            Assert.That(frames, Has.Length.EqualTo(15));
            var (stand, flask) = ((Sprite, Sprite))handoff.Invoke(art, new[] { clip });
            foreach (Sprite frame in frames.Append(stand))
            {
                var sheet = new Texture2D(2, 2);
                try
                {
                    string path = AssetDatabase.GetAssetPath(frame.texture);
                    Assert.That(sheet.LoadImage(System.IO.File.ReadAllBytes(path)), Is.True, path);
                    Color At(int x, int y) => sheet.GetPixel((int)frame.rect.x + x, (int)frame.rect.yMax - y - 1);
                    // The rear rail spans rows 40–44 relative to the mounted frame.
                    // Both shoes reach its inside edge, where the moving belt starts.
                    Assert.That(At(13, 44).a, Is.GreaterThan(0f), frame.name);
                    Assert.That(At(34, 44).a, Is.GreaterThan(0f), frame.name);
                    for (int row = 45; row < 55; row++)
                    for (int x = 9; x < 16; x++)
                    {
                        Assert.That(At(x, row).a, Is.Zero, $"{frame.name} left support ({x}, {row})");
                        Assert.That(At(47 - x, row).a, Is.Zero, $"{frame.name} right support ({47 - x}, {row})");
                    }
                }
                finally { Object.DestroyImmediate(sheet); }
            }
            Assert.That(flask, Is.Not.Null);
        }

        Transform saved = Find("Room5_Level1").Find(PurificationConveyorPresenter2D.SavedArtworkName);
        Assert.That(saved.Find("Cooling exit tray").gameObject.activeSelf, Is.False);
        Assert.That(saved.Find("FilterSolidOut receiving tray").gameObject.activeSelf, Is.False);
    }

    [Test]
    public void SavedWorkupEquipmentMountsKeepTheBeltClearAndReceiverHasNoTable()
    {
        Transform bay = Find("Room5_Level2");
        Transform artwork = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        Transform dryer = bay.Find("WorkupDryer");
        SpriteRenderer dryingArt = artwork.GetComponentsInChildren<SpriteRenderer>()
            .Single(item => item.name == "StationArtwork" &&
                Mathf.Abs(item.transform.position.x - dryer.position.x) < 0.001f);
        Assert.That(dryingArt.bounds.min.y, Is.EqualTo(dryer.position.y + 0.18f).Within(0.001f));
        Assert.That(artwork.Find("Receiver stand"), Is.Null);
        Assert.That(artwork.Find("Receiver neck clamp"), Is.Not.Null);
        Assert.That(artwork.Find("Receiver flask"), Is.Not.Null);
        Assert.That(artwork.Find("WorkupOrganicOut receiving tray"), Is.Null,
            "The moving carrier supplies the bottle under the wash tap.");
        Assert.That(artwork.Find("WorkupDryerOut receiving tray"), Is.Null,
            "The dryer should return the liquid to the incoming conveyor bottle.");
        Assert.That(artwork.Find("WorkupDistillOut receiving tray"), Is.Null,
            "Only the distillation rig's own glassware should be visible when idle.");
        Transform distillation = bay.Find("WorkupDistillation");
        SpriteRenderer distillationArt = artwork.GetComponentsInChildren<SpriteRenderer>()
            .Single(item => item.name == "StationArtwork" &&
                Mathf.Abs(item.transform.position.x - distillation.position.x) < 0.001f);
        Assert.That(distillationArt.bounds.min.y,
            Is.EqualTo(distillation.position.y + 0.18f).Within(0.001f));
        CheckFoot("Separator left rail shoe", bay.Find("WorkupFunnel"), -0.465f);
        CheckFoot("Separator right rail shoe", bay.Find("WorkupFunnel"), 0.465f);
        CheckConveyorHousing("Dryer conveyor housing", dryer, dryingArt.bounds);
        CheckConveyorHousing("Distillation conveyor housing", distillation, distillationArt.bounds);

        void CheckConveyorHousing(string name, Transform station, Bounds equipment)
        {
            Transform housing = artwork.Find(name);
            Assert.That(housing, Is.Not.Null, name);
            Bounds rear = housing.Find("Rear deck").GetComponent<SpriteRenderer>().bounds;
            Bounds front = housing.Find("Front casing").GetComponent<SpriteRenderer>().bounds;
            Assert.That(rear.min.y, Is.EqualTo(station.position.y + 0.18f).Within(0.001f));
            Assert.That(front.max.y, Is.EqualTo(station.position.y - 0.18f).Within(0.001f));
            Assert.That(front.min.x, Is.EqualTo(rear.min.x).Within(0.001f));
            Assert.That(front.max.x, Is.EqualTo(rear.max.x).Within(0.001f));
            Assert.That(rear.min.x, Is.LessThan(equipment.min.x));
            Assert.That(rear.max.x, Is.GreaterThan(equipment.max.x));
            foreach (SpriteRenderer track in artwork.GetComponentsInChildren<SpriteRenderer>())
            {
                if (track.name != "Belt middle" || track.sprite.texture.name != "conveyor_side" ||
                    Mathf.Abs(track.transform.position.y - station.position.y) > 0.001f) continue;
                Assert.That(track.bounds.min.x >= rear.max.x - 0.001f ||
                    track.bounds.max.x <= rear.min.x + 0.001f,
                    Is.True, name + " must sit in a break in the main conveyor");
            }

            SpriteRenderer[] tread = housing.GetComponentsInChildren<SpriteRenderer>()
                .Where(item => item.name == "Insert tread")
                .OrderBy(item => item.bounds.min.x).ToArray();
            Assert.That(tread, Is.Not.Empty, name);
            float seam = rear.min.x;
            foreach (SpriteRenderer tile in tread)
            {
                Assert.That(tile.bounds.min.x, Is.EqualTo(seam).Within(0.001f));
                Assert.That(tile.bounds.min.y, Is.EqualTo(front.max.y).Within(0.001f));
                Assert.That(tile.bounds.max.y, Is.EqualTo(rear.min.y).Within(0.001f));
                seam = tile.bounds.max.x;
            }
            Assert.That(seam, Is.EqualTo(rear.max.x).Within(0.001f));
        }

        void CheckFoot(string name, Transform station, float x)
        {
            Transform foot = artwork.Find(name);
            Assert.That(foot, Is.Not.Null, name);
            Bounds bounds = foot.GetComponent<SpriteRenderer>().bounds;
            Assert.That(bounds.center.x - station.position.x, Is.EqualTo(x).Within(0.001f));
            Transform lip = artwork.Find(name + " lip");
            Assert.That(lip, Is.Not.Null, name);
            Bounds front = lip.GetComponent<SpriteRenderer>().bounds;
            Assert.That(front.min.y - station.position.y, Is.InRange(0.15f, 0.18f));
            Assert.That(front.max.y, Is.GreaterThan(bounds.min.y));
            Assert.That(bounds.max.y - station.position.y, Is.GreaterThan(0.34f));
        }

        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        var mounted = typeof(PurificationAnimationArt).GetMethod("MountedClip", InstanceMember);
        foreach (string name in new[] { "WashNone", "WashWater", "WashBicarbonate", "WashHydroxide" })
        {
            object clip = System.Enum.Parse(mounted.GetParameters()[0].ParameterType, name);
            Sprite[] frames = (Sprite[])mounted.Invoke(art, new[] { clip });
            foreach (Sprite frame in frames)
            {
                var sheet = new Texture2D(2, 2);
                try
                {
                    string path = AssetDatabase.GetAssetPath(frame.texture);
                    Assert.That(sheet.LoadImage(System.IO.File.ReadAllBytes(path)), Is.True, path);
                    Color At(int x, int y) => sheet.GetPixel((int)frame.rect.x + x, (int)frame.rect.yMax - y - 1);
                    Assert.That(At(24, 79).a, Is.GreaterThan(0f), frame.name);
                    Assert.That(At(55, 79).a, Is.GreaterThan(0f), frame.name);
                    for (int row = 67; row < 82; row++)
                    for (int column = 34; column < 46; column++)
                        Assert.That(At(column, row).a, Is.Zero, $"{frame.name} under the tap");
                    for (int x = 0; x < 64; x++)
                    {
                        Assert.That(At(x, 80).a, Is.Zero, frame.name);
                        Assert.That(At(x, 81).a, Is.Zero, frame.name);
                    }
                }
                finally { Object.DestroyImmediate(sheet); }
            }
        }
    }

    [Test]
    public void SavedCoolingBathFillsTheGapBetweenIndependentEndCaps()
    {
        Transform bay = Find("Room5_Level1");
        float stationX = bay.Find("CoolingStation").position.x;
        float railY = bay.Find("CoolingStation").position.y;
        Transform saved = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        SpriteRenderer[] belts = saved.GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.sprite.texture.name == "conveyor_side" &&
                Mathf.Abs(renderer.transform.position.y - railY) < 0.001f).ToArray();

        Assert.That(belts.Any(renderer => renderer.bounds.min.x < stationX + 0.579f &&
            renderer.bounds.max.x > stationX - 0.579f), Is.False,
            "The conveyor surface must stop on both sides of the bath.");
        SpriteRenderer infeed = belts.Single(renderer => renderer.name == "End cap" &&
            Mathf.Abs(renderer.bounds.max.x - (stationX - 0.58f)) < 0.001f);
        SpriteRenderer outfeed = belts.Single(renderer => renderer.name == "End cap" &&
            Mathf.Abs(renderer.bounds.min.x - (stationX + 0.58f)) < 0.001f);
        Assert.That(infeed.sprite.rect.x, Is.EqualTo(32f));
        Assert.That(outfeed.sprite.rect.x, Is.EqualTo(8f));

        Bounds housing = saved.Find("Cooling bath housing").GetComponent<SpriteRenderer>().bounds;
        Assert.That(housing.min.x, Is.EqualTo(infeed.bounds.max.x).Within(0.001f));
        Assert.That(housing.max.x, Is.EqualTo(outfeed.bounds.min.x).Within(0.001f));
        Assert.That(housing.max.y, Is.EqualTo(railY + 0.18f).Within(0.001f));
        Assert.That(housing.min.y, Is.LessThan(railY - 0.38f));
        Assert.That(saved.Find("Crane beam").GetComponent<SpriteRenderer>().sprite.texture.name,
            Is.EqualTo("cooling_crane"));
    }

    [TestCase("Room5_Level1", "FilterStation")]
    [TestCase("Room5_Level2", "WorkupPreFilter", "WorkupFunnel")]
    public void ConveyorKeepsItsOriginalRailAtFiltersAndSeparatingFunnel(string bayName, params string[] stations)
    {
        Transform bay = Find(bayName);
        var artwork = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        var tiles = artwork.GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.name == "Belt middle" && renderer.sprite.texture.name == "conveyor_side")
            .ToArray();
        foreach (string name in stations)
        {
            Vector3 center = bay.Find(name).position;
            SpriteRenderer[] bed = tiles.Where(renderer =>
                Mathf.Abs(renderer.transform.position.y - center.y) < 0.01f &&
                center.x > renderer.bounds.min.x - 0.001f &&
                center.x < renderer.bounds.max.x + 0.001f).ToArray();
            Assert.That(bed, Is.Not.Empty, name);
            foreach (SpriteRenderer tile in bed)
            {
                Assert.That(tile.sprite.rect.height, Is.EqualTo(28f), name);
                Assert.That(tile.bounds.max.y, Is.EqualTo(center.y + 0.33f).Within(0.001f), name);
                Assert.That(tile.bounds.min.y, Is.EqualTo(center.y - 0.51f).Within(0.001f), name);
                Assert.That(tile.transform.rotation, Is.EqualTo(Quaternion.identity), name);
            }
        }
    }

    [TestCase("Room5_Level1", 3f, 4f, 14)]
    [TestCase("Room5_Level2", 42.2f, -3f, 11)]
    [TestCase("Room5_Level2", 55f, 4.5f, 10)]
    public void SavedBeltJoinHasOneSurfaceAtTheSharedCenter(
        string bayName, float x, float y, int ports)
    {
        Transform artwork = Find(bayName).Find(PurificationConveyorPresenter2D.SavedArtworkName);
        Vector3 center = new(x, y);
        SpriteRenderer[] surfaces = artwork.GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.enabled && renderer.sprite != null &&
                renderer.sprite.texture.name.StartsWith("conveyor_") &&
                renderer.bounds.Contains(center + Vector3.forward * renderer.bounds.center.z))
            .ToArray();
        Assert.That(surfaces.Length, Is.EqualTo(1), $"{bayName} ({x}, {y})");
        Sprite sprite = surfaces[0].sprite;
        Assert.That(sprite.texture.name, Is.EqualTo("conveyor_joins"));
        Assert.That(sprite.rect.position, Is.EqualTo(new Vector2(32 * (ports % 4), 100 - 32 * (ports / 4))));
    }

    [Test]
    public void LiquidReceiverLeavesTheSharedJunctionVisibleInEveryFrame()
    {
        Transform bay = Find("Room5_Level1");
        Transform savedArt = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
        Vector3 receiverPoint = bay.Find("DirectReceiver").position;
        Sprite saved = savedArt.GetComponentsInChildren<SpriteRenderer>()
            .Single(renderer => renderer.name == "StationArtwork" &&
                Mathf.Abs(renderer.transform.position.x - receiverPoint.x) < 0.001f).sprite;
        CheckReceiverFrames(new[] { saved });

        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        var mountedClip = typeof(PurificationAnimationArt).GetMethod("MountedClip", InstanceMember);
        foreach (string name in new[] { "LiquidReceiver", "SlurryReceiver" })
        {
            object clip = System.Enum.Parse(mountedClip.GetParameters()[0].ParameterType, name);
            var frames = (Sprite[])mountedClip.Invoke(art, new[] { clip });
            Assert.That(frames, Has.Length.EqualTo(19));
            CheckReceiverFrames(frames);
        }

        static void CheckReceiverFrames(Sprite[] frames)
        {
            var sheet = new Texture2D(2, 2);
            try
            {
                string path = AssetDatabase.GetAssetPath(frames[0].texture);
                Assert.That(sheet.LoadImage(System.IO.File.ReadAllBytes(path)), Is.True, path);
                foreach (Sprite frame in frames)
                {
                    int left = (int)frame.rect.x;
                    int top = (int)frame.rect.yMax - 1;
                    Assert.That(sheet.GetPixel(left + 20, top - 33).a, Is.GreaterThan(0f), frame.name);
                    for (int row = 28; row < 43; row++)
                    for (int x = 0; x < 41; x++)
                    {
                        if (row < 38 && x >= 14 && x <= 27) continue;
                        Assert.That(sheet.GetPixel(left + x, top - row).a, Is.Zero,
                            $"{frame.name} still covers the belt at ({x}, {row}).");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(sheet);
            }
        }
    }

    [Test]
    public void WorkupBypassesTurnBeforeTheMachineFootprint()
    {
        Transform bay = Find("Room5_Level2");
        var display = bay.GetComponent<PurificationWorldRoute2D>();
        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        var apply = typeof(PurificationConveyorSegment2D).GetMethod("ApplyArtwork",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var (outlet, intake, station) in new[]
        {
            (PurificationPortId.WorkupPreFilterBypassOut, PurificationPortId.WorkupWashIn, "WorkupPreFilter"),
            (PurificationPortId.WorkupDryerBypassOut, PurificationPortId.WorkupDistillIn, "WorkupDryer"),
            (PurificationPortId.WorkupDistillBypassOut, PurificationPortId.WorkupProductIn, "WorkupDistillation")
        })
        {
            var segment = display.FindSegment(outlet, intake);
            apply.Invoke(segment, new object[] { art, bay });
            var path = (IReadOnlyList<Vector2>)typeof(PurificationConveyorSegment2D)
                .GetProperty("PlaybackWaypoints", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).GetValue(segment);
            Vector2 mount = bay.Find(station).position;
            Assert.That(path[0].x, Is.LessThan(mount.x - 1.2f), station);
            Assert.That(path.Any(point => point.y < mount.y - 2f), Is.True, station);
        }
    }

    private const float TrackVisualHalfWidth = 0.34f;
    private const System.Reflection.BindingFlags InstanceMember =
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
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

    [TestCase("Room5_Level1", "cooling_bath_mounted", "filter_without_crystal_mounted", "liquid_receiver_mounted")]
    [TestCase("Room5_Level2", "filter_amber_mounted", "washfunnel_three_mounted", "drying_cartridge_mounted", "distillation_amber")]
    public void SavedSceneShowsArtistApparatusBeforePressingPlay(string bayName,
        params string[] stationSheets)
    {
        Transform bay = Find(bayName);
        Transform artwork = bay.Find("Scene Apparatus Artwork");
        Assert.That(artwork, Is.Not.Null, bayName);
        Assert.That(artwork.gameObject.activeSelf, Is.True);
        var textures = artwork.GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.enabled && renderer.sprite != null)
            .Select(renderer => renderer.sprite.texture.name).ToArray();
        foreach (string sheet in stationSheets.Concat(new[] { "conveyor_side", "conveyor_front", "conveyor_joins" }))
            Assert.That(textures, Does.Contain(sheet), bayName);

        Assert.That(bay.Find("BenchArtSlot").GetComponentsInChildren<SpriteRenderer>()
            .Any(renderer => renderer.enabled), Is.False);
        foreach (var track in bay.GetComponentsInChildren<PurificationConveyorSegment2D>())
            Assert.That(track.GetComponentsInChildren<SpriteRenderer>()
                .Any(renderer => renderer.enabled), Is.False, track.name);
    }

    [TestCase("Room5_Level1", PurificationChainStage.AspirinIsolation, "room5_level1")]
    [TestCase("Room5_Level2", PurificationChainStage.Extraction, "room5_level2")]
    public void ConveyorArtworkKeepsTrayFeetInsideTheBeltAndScalesTheDistillationRig(
        string bayName, PurificationChainStage stage, string levelId)
    {
        Transform bay = Find(bayName);
        var bench = bay.GetComponent<PurificationBenchController2D>();
        var presenter = bay.GetComponentInChildren<PurificationConveyorPresenter2D>();
        bench.Configure(stage, levelId, presenter);
        typeof(PurificationConveyorPresenter2D).GetMethod("InstallArtwork", InstanceMember)
            .Invoke(presenter, null);
        Transform tray = bay.Find("SourceStation/Sample feed tray/Carrier tray");
        Bounds trayBase = tray.Find("Tray base").GetComponent<SpriteRenderer>().bounds;
        Assert.That(trayBase.size.x, Is.LessThan(0.42f), "Keep the tray between the rails on a vertical belt.");
        Assert.That(trayBase.min.y - tray.position.y, Is.GreaterThan(-0.18f),
            "Keep the tray above the front rail on a horizontal belt.");
        if (stage == PurificationChainStage.Extraction)
        {
            Transform station = bay.Find("WorkupDistillation");
            SpriteRenderer rig = station.Find("StationArtwork").GetComponent<SpriteRenderer>();
            Assert.That(rig.bounds.size.x, Is.EqualTo(1.872f).Within(0.01f));
            Assert.That(rig.transform.localScale.x, Is.EqualTo(rig.transform.localScale.y));
            Transform saved = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
            Assert.That(saved.GetComponentsInChildren<SpriteRenderer>(true).Any(sprite =>
                sprite.sprite != null && sprite.sprite.texture.name == "distillation_amber" &&
                Mathf.Abs(sprite.bounds.size.x - rig.bounds.size.x) < 0.01f), Is.True,
                "The saved Scene view must show the same larger rig as playback.");
        }
    }

    [TestCase("Room5_Level1", PurificationChainStage.AspirinIsolation, "room5_level1")]
    [TestCase("Room5_Level2", PurificationChainStage.Extraction, "room5_level2")]
    public void ArtistConveyorArtStaysVisibleForEveryRouteState(string bayName,
        PurificationChainStage stage, string levelId)
    {
        Transform bay = Find(bayName);
        var bench = bay.GetComponent<PurificationBenchController2D>();
        var presenter = bay.GetComponentInChildren<PurificationConveyorPresenter2D>();
        bench.Configure(stage, levelId, presenter);
        typeof(PurificationConveyorPresenter2D).GetMethod("InstallArtwork",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(presenter, null);

        Assert.That(bay.Find(PurificationConveyorPresenter2D.SavedArtworkName)
            .gameObject.activeSelf, Is.False, "Playback replaces the saved idle artwork.");
        var tracks = bay.GetComponentsInChildren<PurificationConveyorSegment2D>();
        var joins = bay.Find("Conveyor Junctions").GetComponentsInChildren<SpriteRenderer>();
        Assert.That(joins, Is.Not.Empty);
        Assert.That(joins.Select(item => item.sprite.texture.name), Is.All.EqualTo("conveyor_joins"));
        var sheets = new HashSet<string>();
        string[] conveyorSheets = { "conveyor_side", "conveyor_front" };
        Assert.That(tracks.Length, Is.GreaterThan(1), bayName);
        foreach (var track in tracks)
        {
            var toggle = typeof(PurificationConveyorSegment2D).GetMethod("SetSwitchSignal", InstanceMember);
            toggle.Invoke(track, new object[] { false });
            track.SetBright(false);
            track.SetPreviewPending(false);
            var idleSprites = VisibleSprites(track);
            Assert.That(idleSprites, Is.Not.Empty, track.name);
            Assert.That(idleSprites.Select(sprite => sprite.sprite.texture.name).Distinct(),
                Is.SubsetOf(conveyorSheets), track.name + " uses a placeholder");
            Assert.That(idleSprites.Select(sprite => sprite.color.a), Is.All.EqualTo(1f), track.name);
            sheets.UnionWith(idleSprites.Select(sprite => sprite.sprite.texture.name));

            track.SetPreviewPending(true);
            CollectionAssert.AreEquivalent(idleSprites, VisibleSprites(track), track.name);
            Assert.That(track.transform.Find("Undecided switch light").gameObject.activeSelf, Is.True);

            toggle.Invoke(track, new object[] { true });
            Assert.That(track.transform.Find("Closed switch gate").gameObject.activeSelf, Is.True);
            Assert.That(track.transform.Find("Undecided switch light").gameObject.activeSelf, Is.False);

            track.SetBright(true);
            track.SetPreviewPending(false);
            CollectionAssert.AreEquivalent(idleSprites, VisibleSprites(track), track.name);
            Assert.That(idleSprites.Select(sprite => sprite.color.a), Is.All.EqualTo(1f));
            Assert.That(track.transform.Find("Closed switch gate").gameObject.activeSelf, Is.False);
            Assert.That(track.transform.Find("Open switch arrow").gameObject.activeSelf, Is.True);

            track.SetTravelling(true);
            CollectionAssert.AreEquivalent(idleSprites, VisibleSprites(track), track.name);
            track.SetTravelling(false);
        }

        Assert.That(sheets, Is.EquivalentTo(conveyorSheets), bayName);
        Assert.That(bay.Find("BenchArtSlot").GetComponentsInChildren<SpriteRenderer>()
            .Any(sprite => sprite.enabled), Is.False, bayName + " shows the old conveyor backdrop");

        static SpriteRenderer[] VisibleSprites(PurificationConveyorSegment2D track) =>
            track.transform.Find("Conveyor Artwork").GetComponentsInChildren<SpriteRenderer>()
                .Where(sprite => sprite.enabled).ToArray();
    }

    [TestCase("Room5_Level1", PurificationPortId.CoolIn, "CoolingStation")]
    [TestCase("Room5_Level2", PurificationPortId.WorkupPreFilterIn, "WorkupPreFilter")]
    public void FeedLeadInUsesSameCenterlineAsTheFirstMachine(string bayName,
        PurificationPortId input, string station)
    {
        Transform bay = Find(bayName);
        var track = bay.GetComponentsInChildren<PurificationConveyorSegment2D>()
            .Single(segment => segment.Output == PurificationPortId.SourceOut && segment.Input == input);
        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        typeof(PurificationConveyorSegment2D).GetMethod("ApplyArtwork", InstanceMember)
            .Invoke(track, new object[] { art, bay });
        var fitted = (IReadOnlyList<Vector2>)typeof(PurificationConveyorSegment2D)
            .GetProperty("PlaybackWaypoints", InstanceMember).GetValue(track);
        Vector2 machine = bay.Find(station).position;
        Assert.That(fitted[0].x, Is.EqualTo(bay.Find("SourceStation").position.x));
        Assert.That(fitted[0].y, Is.EqualTo(machine.y));
        Assert.That(fitted[^1], Is.EqualTo(machine));
    }

    [TestCase(2, new[] { 0, 4 })]
    [TestCase(3, new[] { 0, 2, 4 })]
    [TestCase(4, new[] { 0, 1, 3, 4 })]
    public void LeverChoiceOccupiesItsOwnDetent(int count, int[] expectedFrames)
    {
        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        var method = typeof(PurificationAnimationArt).GetMethod("LeverAt", InstanceMember);
        var actual = Enumerable.Range(0, count + 1)
            .Select(choice => (Sprite)method.Invoke(art, new object[] { choice, count })).ToArray();
        Assert.That(actual.Select(pose => pose.name),
            Is.EqualTo(expectedFrames.Prepend(5).Select(frame => $"Room5Lever_{frame}")));
    }

    [Test]
    public void ArtistStraightConveyorJoinsCenterStripsBetweenTwoEndCaps()
    {
        Transform bay = Find("Room5_Level1");
        var track = bay.GetComponentsInChildren<PurificationConveyorSegment2D>()
            .Single(segment => segment.Output == PurificationPortId.CoolOut &&
                               segment.Input == PurificationPortId.FilterIn);
        track.SetBright(true);
        var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
        typeof(PurificationConveyorSegment2D).GetMethod("ApplyArtwork",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(track, new object[] { art, null });

        var tiles = track.GetComponentsInChildren<SpriteRenderer>()
            .Where(sprite => sprite.enabled && sprite.sprite.texture.name == "conveyor_side")
            .OrderBy(sprite => sprite.bounds.min.x)
            .ToArray();
        Assert.That(tiles.Length, Is.GreaterThan(3));
        Assert.That(tiles[0].sprite.rect.width, Is.LessThan(tiles[1].sprite.rect.width));
        Assert.That(tiles[^1].sprite.rect.width, Is.LessThan(tiles[1].sprite.rect.width));
        for (int i = 1; i < tiles.Length - 1; i++)
            Assert.That(tiles[i].sprite.rect.width, Is.EqualTo(16f),
                "An interior tile must use the cropped belt, without the end posts.");
        for (int i = 1; i < tiles.Length; i++)
            Assert.That(tiles[i].bounds.min.x, Is.EqualTo(tiles[i - 1].bounds.max.x).Within(0.01f));
    }

    [Test]
    public void BothBaysUseArtistLeversAndRoom3ButtonFrames()
    {
        Transform first = Find("Room5_Level1");
        Transform second = Find("Room5_Level2");
        foreach (Transform bay in new[] { first, second })
        {
            Assert.That(bay.Find("OverviewControl/ViewLabel").GetComponent<TMPro.TMP_Text>().text,
                Is.EqualTo("LOOK"));
            AssertButton(bay.Find("SendSampleControl"), "room5SendButtons_idle", "room5SendButtons_pressed");
            AssertButton(bay.Find("OverviewControl"), "buttons_1", "buttons_3");
            AssertButton(bay.Find("ResetTrial"), "buttons_0", "buttons_2");
        }

        var firstSelectors = first.GetComponentsInChildren<PurificationWorldSelector2D>();
        var secondSelectors = second.GetComponentsInChildren<PurificationEsterWorkupControl2D>();
        Assert.That(firstSelectors.Length, Is.EqualTo(3));
        Assert.That(secondSelectors.Length, Is.EqualTo(5));
        foreach (InteractableObject control in firstSelectors.Cast<InteractableObject>()
                     .Concat(secondSelectors))
        {
            var sprite = control.GetComponentInChildren<SpriteRenderer>().sprite;
            Assert.That(sprite.name, Is.EqualTo("extra_furniture (1)_17"), control.name);
            var settings = new SerializedObject(control);
            Assert.That(settings.FindProperty("alternateLever").objectReferenceValue.name,
                Is.EqualTo("extra_furniture (1)_18"), control.name);
        }

        static void AssertButton(Transform control, string idleName, string pressedName)
        {
            var renderer = control.GetComponentInChildren<SpriteRenderer>();
            Assert.That(renderer.sprite.name, Is.EqualTo(idleName), control.name);
            var press = control.GetComponent<PurificationActionButton2D>();
            Assert.That(press, Is.Not.Null, control.name);
            var settings = new SerializedObject(press);
            Assert.That(settings.FindProperty("visual").objectReferenceValue,
                Is.EqualTo(renderer), control.name);
            Assert.That(settings.FindProperty("pressed").objectReferenceValue.name,
                Is.EqualTo(pressedName), control.name);
        }
    }

    [Test]
    public void WorldButtonsBlockMovementWhileTheirInteractionTriggersStayReachable()
    {
        Physics2D.SyncTransforms();
        var navigation = Find("Room5_NavigationArea")
            .GetComponent<FellowLabmateNavigationArea2D>();
        string[][] bayButtons = {
            new[] { "SourceStation/FeedSelector", "CoolingStation/CoolOutletSelector",
                "FilterStation/FilterOutletSelector", "SendSampleControl",
                "OverviewControl", "ResetTrial" },
            new[] { "PreFilterLever", "WashLever", "OutletLever", "DryingLever",
                "DistillationLever", "SendSampleControl", "OverviewControl", "ResetTrial" }
        };
        string[] bayNames = { "Room5_Level1", "Room5_Level2" };
        for (int bayIndex = 0; bayIndex < bayNames.Length; bayIndex++)
        {
            Transform bay = Find(bayNames[bayIndex]);
            foreach (string path in bayButtons[bayIndex])
            {
                Transform button = bay.Find(path);
                Assert.That(button, Is.Not.Null, path);
                BoxCollider2D reach = button.GetComponent<BoxCollider2D>();
                Assert.That(reach?.isTrigger, Is.True, path + " needs its E reach");
                SpriteRenderer art = button.GetComponentInChildren<SpriteRenderer>();
                Assert.That(art, Is.Not.Null, path + " needs visible button art");

                Transform obstacle = button.parent.Find(button.name + "Obstacle");
                Assert.That(obstacle, Is.Not.Null, path + " has no physical obstacle");
                BoxCollider2D solid = obstacle.GetComponent<BoxCollider2D>();
                Assert.That(solid, Is.Not.Null, path);
                Assert.That(solid.isTrigger, Is.False, path);
                Assert.That(obstacle.GetComponentInParent<InteractableObject>(), Is.Null,
                    path + " obstacle must not steal E focus from the trigger");
                Assert.That((navigation.ObstacleMask.value & (1 << obstacle.gameObject.layer)) != 0,
                    Is.True, path + " must appear in the labmate navigation scan");
                Assert.That(Vector2.Distance(solid.bounds.center, art.bounds.center),
                    Is.LessThan(0.05f), path);
                Assert.That(solid.bounds.size.x, Is.GreaterThanOrEqualTo(art.bounds.size.x - 0.05f),
                    path + " remains passable horizontally");
                Assert.That(solid.bounds.size.y, Is.GreaterThanOrEqualTo(art.bounds.size.y - 0.05f),
                    path + " remains passable vertically");
                if (button.name != "SendSampleControl" &&
                    button.name != "OverviewControl")
                    Assert.That(reach.bounds.size.x, Is.GreaterThanOrEqualTo(
                        solid.bounds.size.x + 0.8f),
                        path + " needs E reach outside its solid face");
                Assert.That(reach.bounds.size.y, Is.GreaterThanOrEqualTo(
                    solid.bounds.size.y + 0.8f),
                    path + " needs E reach outside its solid face");
                Assert.That(Physics2D.OverlapPointAll(solid.bounds.center),
                    Does.Contain(solid), path + " must be present in the physics world");
            }
        }
    }

    [Test]
    public void BothProcessBaysHaveSolidGuardsAcrossTheConveyorFloor()
    {
        Physics2D.SyncTransforms();
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(bayName);
            PurificationLabRuntimeUpgrade2D.EnsureProcessBoundaries(bay,
                bayName == "Room5_Level2");
            Transform core = bay.Find("ProcessGuardCore");
            Transform resultSide = bay.Find("ProcessGuardResultSide");
            Assert.That(core, Is.Not.Null, bayName + " lacks the central process boundary");
            Assert.That(resultSide, Is.Not.Null, bayName + " lacks the result-side boundary");
            foreach (Transform guard in new[] { core, resultSide })
            {
                BoxCollider2D collider = guard.GetComponent<BoxCollider2D>();
                Assert.That(collider, Is.Not.Null, guard.name);
                Assert.That(collider.isTrigger, Is.False, guard.name);
                Assert.That(guard.GetComponentInParent<InteractableObject>(), Is.Null,
                    guard.name + " must not take E focus");
            }
            Assert.That(core.GetComponent<BoxCollider2D>().OverlapPoint(
                bay.Find("SourceStation").position), Is.True,
                bayName + " still permits walking over the sample feed");
            Vector2 walkFrom = (Vector2)bay.Find("SourceStation").position +
                Vector2.down * 10f;
            Assert.That(Physics2D.CircleCastAll(walkFrom, 0.45f,
                    Vector2.up, 20f).Any(hit =>
                    hit.collider == core.GetComponent<BoxCollider2D>()),
                Is.True, bayName + " lets a player-sized body cross the process");
            Transform send = bay.Find("SendSampleControl");
            Assert.That(core.GetComponent<BoxCollider2D>().OverlapPoint(send.position),
                Is.False, "SEND must remain in the south walking lane");
            Assert.That(resultSide.GetComponent<BoxCollider2D>().OverlapPoint(send.position),
                Is.False, "SEND must remain in the south walking lane");
            foreach (PurificationWorldSelector2D choice in
                bay.GetComponentsInChildren<PurificationWorldSelector2D>(true))
                Assert.That(core.GetComponent<BoxCollider2D>()
                    .OverlapPoint(choice.transform.position), Is.False,
                    choice.name + " must be operable from outside the process floor");
            foreach (PurificationEsterWorkupControl2D choice in
                bay.GetComponentsInChildren<PurificationEsterWorkupControl2D>(true))
                Assert.That(core.GetComponent<BoxCollider2D>()
                    .OverlapPoint(choice.transform.position), Is.False,
                    choice.name + " must be operable from outside the process floor");
        }
    }

    [Test]
    public void EveryVisibleConveyorBedHasASolidFootprint()
    {
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(bayName);
            PurificationLabRuntimeUpgrade2D.EnsureTrackObstacles(bay);
            foreach (PurificationConveyorSegment2D segment in
                bay.GetComponentsInChildren<PurificationConveyorSegment2D>(true))
                foreach (Transform piece in segment.transform)
                {
                    if (!piece.name.StartsWith("Bed_")) continue;
                    BoxCollider2D solid = piece.GetComponent<BoxCollider2D>();
                    Assert.That(solid, Is.Not.Null, piece.name);
                    Assert.That(solid.isTrigger, Is.False, piece.name);
                    Assert.That(solid.bounds.size.y, Is.GreaterThan(0.4f));
                }
        }
    }

    [Test]
    public void SecondBayResetButtonDoesNotBlockChemistDTransit()
    {
        Transform bay = Find("Room5_Level2");
        PurificationLabRuntimeUpgrade2D.EnsureButtonObstacles(bay);
        Physics2D.SyncTransforms();
        Transform reset = bay.Find("ResetTrial");
        Assert.That(reset, Is.Not.Null);
        BoxCollider2D resetSolid = reset.parent
            .Find(reset.name + "Obstacle")?.GetComponent<BoxCollider2D>();
        Assert.That(resetSolid, Is.Not.Null);
        Transform outlet = bay.Find("OutletLever");
        BoxCollider2D outletSolid = outlet.parent
            .Find(outlet.name + "Obstacle")?.GetComponent<BoxCollider2D>();
        Assert.That(outletSolid, Is.Not.Null);

        var director = Find("SeniorChemistD").GetComponent<Room5ChemistDDirector2D>();
        const System.Reflection.BindingFlags fields =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(Room5ChemistDDirector2D).GetMethod("BuildTravelRoute", fields).Invoke(director, null);
        var waypoints = (Vector3[])typeof(Room5ChemistDDirector2D).GetField("route", fields).GetValue(director);
        for (int i = 1; i < waypoints.Length; i++)
        {
            Vector2 step = waypoints[i] - waypoints[i - 1];
            if (step.sqrMagnitude < 0.001f) continue;
            Assert.That(Physics2D.BoxCastAll(waypoints[i - 1], Vector2.one, 0f,
                    step.normalized, step.magnitude)
                .Any(hit => hit.collider == resetSolid || hit.collider == outletSolid), Is.False,
                $"D's walk to the table crosses a second-bay control on leg {i}.");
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
    public void EsterBayCheckingTableHasADeepWorktopAndMatchingReach()
    {
        Transform table = Find("Room5_Level2").Find("ChemistDInspectionTable");
        Physics2D.SyncTransforms();
        Bounds art = table.Find("TableArtSlot/Visual")
            .GetComponent<SpriteRenderer>().bounds;
        Bounds reach = table.GetComponent<BoxCollider2D>().bounds;
        Assert.That(table.position.x, Is.GreaterThan(35f));
        Assert.That(art.size.x, Is.GreaterThanOrEqualTo(3f));
        Assert.That(art.size.y, Is.InRange(1.65f, 1.80f));
        Assert.That(reach.size.x, Is.GreaterThanOrEqualTo(art.size.x));
        Assert.That(reach.size.y, Is.GreaterThanOrEqualTo(art.size.y));
        Assert.That(Vector2.Distance(reach.center, art.center), Is.LessThan(0.05f));
    }

    [TestCase("Room5_Level1")]
    [TestCase("Room5_Level2")]
    public void CheckingTablesSaveArtistFurnitureAndSolidFootprints(string bayName)
    {
        Transform table = Find(bayName).Find("ChemistDInspectionTable");
        Transform slot = table.Find("TableArtSlot");
        var renderer = slot.Find("Visual").GetComponent<SpriteRenderer>();
        Assert.That(renderer.sprite.name, Is.EqualTo("ChemistDDeskDeep"), bayName);
        Assert.That(renderer.enabled, Is.True);
        Assert.That(renderer.transform.localScale.x, Is.EqualTo(renderer.transform.localScale.y));
        Assert.That(table.Find("TableLabel").gameObject.activeSelf, Is.False);
        Assert.That(table.GetComponent<BoxCollider2D>().isTrigger, Is.True);
        Assert.That(slot.GetComponent<FurnitureOccluder2D>(), Is.Not.Null);
        BoxCollider2D footprint = slot.GetComponent<BoxCollider2D>();
        Assert.That(footprint.isActiveAndEnabled && !footprint.isTrigger, Is.True);
        Assert.That(footprint.size.y, Is.LessThan(renderer.bounds.size.y));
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
        Assert.That(spawn.position.x, Is.LessThan(first.Find("SourceStation").position.x));
        Assert.That(Find("Room5_NavigationArea").GetComponent<BoxCollider2D>()
            .OverlapPoint(new Vector2(-12f, -10f)), Is.True);
        FellowLabmateRoute2D route = Find("Room5_FellowLabmate_Routes")
            .Find("Route_room5_level1").GetComponent<FellowLabmateRoute2D>();
        Assert.That(route.Contains(table.position), Is.True);
        Assert.That(route.CompanionEntry.position,
            Is.EqualTo(new Vector3(-7f, -13f, 0f)));
    }

    [TestCase("Room5_Level1", "ProductCollectionSlot", 11f)]
    [TestCase("Room5_Level2", "WorkupResultShelf", 13f)]
    public void CheckingTablesAreNearTheirOwnCollectionPoints(string bayName,
        string collectionName, float maxDistance)
    {
        Transform bay = Find(bayName);
        Transform table = bay.Find("ChemistDInspectionTable");
        Transform collection = bay.Find(collectionName);
        Assert.That(Vector2.Distance(table.position, collection.position),
            Is.LessThan(maxDistance), bayName);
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
