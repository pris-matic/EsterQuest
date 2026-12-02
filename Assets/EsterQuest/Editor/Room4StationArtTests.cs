using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room4StationArtTests
{
    [TestCase("Room4_Level1")]
    [TestCase("Room4_Level2")]
    public void SavedVesselLiftControlUsesCrispLeverArtwork(string bayName)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity", OpenSceneMode.Additive);
        try
        {
            Transform bay = System.Array.Find(scene.GetRootGameObjects(),
                root => root.name == "ReactionSetupWing").transform.Find(bayName);
            Transform lift = bay.Find("ReactionRig/SupportedVessel/LiftReach");
            var lever = lift.Find("LiftHandleArtSlot").GetComponent<SpriteRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(lever.sprite),
                Is.EqualTo("Assets/EsterQuest/OwnAssets/Static/extra_furniture (1).png"));
            Assert.That(lever.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(lever.color, Is.EqualTo(Color.white));
            Assert.That(lever.bounds.size.y, Is.GreaterThan(0.65f));
            Assert.That(lift.GetComponent<BoxCollider2D>().bounds.Contains(lever.bounds.center), Is.True);
            foreach (string name in new[] { "ProductJar", "CoproductJar" })
            {
                Transform jar = bay.Find("OutputShelf/" + name);
                var sample = new SerializedObject(jar.GetComponent<Room4OutcomeSample2D>());
                Assert.That(sample.FindProperty("jarArt").objectReferenceValue,
                    Is.SameAs(jar.Find("JarArtSlot").GetComponent<SpriteRenderer>()));
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [TestCase("Room4_Level1", "room4EthylBenzoate")]
    [TestCase("Room4_Level2", "room4Aspirin")]
    public void SavedWorkstationsKeepControlsAndReadoutsWithTheirEquipment(string bayName, string targetSprite)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity", OpenSceneMode.Additive);
        try
        {
            Transform bay = System.Array.Find(scene.GetRootGameObjects(),
                root => root.name == "ReactionSetupWing").transform.Find(bayName);
            Transform rig = bay.Find("ReactionRig");
            Assert.That(rig.Find("TargetBlueprint"), Is.Null);
            AssertSprite(bay, "ReactionRig/SetupDisplay/AnalyzerArtSlots/Housing", "analyzersTwo_0");
            const string structurePath = "ReactionRig/SetupDisplay/AnalyzerArtSlots/ResultStructure";
            AssertSprite(bay, structurePath, targetSprite);
            var drawing = bay.Find(structurePath).GetComponent<SpriteRenderer>();
            var screen = rig.Find("SetupDisplay/AnalyzerArtSlots/IdleDisplay").GetComponent<SpriteRenderer>();
            Assert.That(drawing.enabled, Is.True);
            Assert.That(drawing.sortingOrder, Is.GreaterThan(screen.sortingOrder));
            Assert.That(screen.bounds.Contains(drawing.bounds.min), Is.True);
            Assert.That(screen.bounds.Contains(drawing.bounds.max), Is.True);
            Assert.That(rig.Find("SetupDisplay/StructureReadout").GetComponent<TMPro.TMP_Text>().text,
                Is.EqualTo("TARGET STRUCTURE"));
            var heater = rig.Find("HeaterCarriage").GetComponent<ReactionSetupHeaterCarriage2D>();
            Assert.That(Vector2.Distance(rig.Find("Run").position, heater.DockPosition + Vector2.right * 3.8f),
                Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(rig.Find("Reset").position, heater.DockPosition + Vector2.right * 5.6f),
                Is.LessThan(0.001f));

            Physics2D.SyncTransforms();
            Bounds clearance = heater.GetComponent<BoxCollider2D>().bounds;
            clearance.Encapsulate(new Bounds(clearance.center + (Vector3)(heater.DockPosition - heater.ParkedPosition),
                clearance.size));
            // The one-unit player collider needs room to contact either end of the carriage.
            clearance.Expand(new Vector3(2.04f, 0f, 0f));
            foreach (var fixture in bay.GetComponentsInChildren<Collider2D>())
            {
                if (!fixture.enabled || fixture.isTrigger || fixture.gameObject == heater.gameObject) continue;
                Assert.That(fixture.bounds.Intersects(clearance), Is.False, fixture.name);
            }
            Bounds worktop = bay.Find("ReagentShelf/DropperWorktop").GetComponent<SpriteRenderer>().bounds;
            Bounds dropper = bay.Find("ReagentShelf/CatalystDropperTray/DropperTrayArt")
                .GetComponent<SpriteRenderer>().bounds;
            Assert.That(worktop.min.x + 0.15f, Is.LessThan(dropper.min.x));
            Assert.That(worktop.max.y - 0.04f, Is.GreaterThan(dropper.max.y));
            AssertSprite(bay, "ReagentShelf/CatalystPort/PortBox", "tinyAssets_14");
            AssertJarOnBench(worktop, bay.Find("ReagentShelf/CatalystPort/PortBox"));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void SavedBaysUseTheChosenStationArt()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity", OpenSceneMode.Additive);
        try
        {
            Transform wing = System.Array.Find(scene.GetRootGameObjects(),
                root => root.name == "ReactionSetupWing").transform;
            for (int level = 1; level <= 2; level++)
            {
                Transform bay = wing.Find("Room4_Level" + level);
                AssertSprite(bay, "ReactionRig/HeaterCarriage/Visual", "extra_furniture (1)_7");
                AssertSprite(bay, "ReactionRig/ApparatusSupport/InstalledBath/OuterRim", "extra_furniture (1)_3");
                AssertSprite(bay, "ReagentShelf/CatalystDropperTray/DropperTrayArt", "eyedropper_0");
                AssertSprite(bay, "ReactionRig/Run/ControlBox", "buttons_1");
                AssertSprite(bay, "ReactionRig/Reset/ControlBox", "buttons_0");
                AssertSprite(bay, "OutputShelf/Shelf/Visual", "ReagentBench");
                AssertSprite(bay, "ReagentShelf/CatalystWorktop", "ReagentBench");
                Assert.That(bay.Find("ReactionRig/ApparatusSupport/Visual")
                    .GetComponent<SpriteRenderer>().enabled, Is.False);
            }
            AssertSprite(wing.Find("Room4_Level1"), "ReagentShelf/Ethanol/BottleBox", "JARS_35");
            AssertSprite(wing.Find("Room4_Level2"), "ReagentShelf/SalicylicAcid/BottleBox", "JARS_34");
            AssertSprite(wing.Find("Room4_Level2"), "LooseApparatus/LooseIceBath/BathArt/OuterRim", "extra_furniture (1)_9");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [TestCase("Room4_Level1", "AlcoholWorktop", "Ethanol", "Methanol")]
    [TestCase("Room4_Level2", "StarterWorktop", "SalicylicAcid", "BenzoicAcid")]
    [TestCase("Room4_Level2", "DonorWorktop", "EthanoicAnhydride", "EthanoicAcid")]
    public void PairedReagentsSitSideBySideOnShortBenches(string bayName, string bench, string left, string right)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity", OpenSceneMode.Additive);
        try
        {
            Transform shelf = System.Array.Find(scene.GetRootGameObjects(),
                root => root.name == "ReactionSetupWing").transform.Find(bayName + "/ReagentShelf");
            AssertSprite(shelf, bench, "ReagentBench");
            Physics2D.SyncTransforms();
            var table = shelf.Find(bench);
            Assert.That(table.GetComponent<SpriteRenderer>().bounds.size.x, Is.EqualTo(3.3f).Within(0.001f));
            var footprint = table.GetComponent<BoxCollider2D>();
            Assert.That(footprint.isTrigger, Is.False);
            Assert.That(footprint.bounds.size.x, Is.EqualTo(2.85f).Within(0.001f));
            Assert.That(footprint.bounds.size.y, Is.EqualTo(0.48f).Within(0.001f));
            Assert.That(shelf.Find(left).position.y, Is.EqualTo(shelf.Find(right).position.y).Within(0.001f));
            Assert.That(shelf.Find(left).position.x, Is.LessThan(table.position.x));
            Assert.That(shelf.Find(right).position.x, Is.GreaterThan(table.position.x));
            Bounds tabletop = table.GetComponent<SpriteRenderer>().bounds;
            Bounds leftJar = AssertJarOnBench(tabletop, shelf.Find(left + "/BottleBox"));
            Bounds rightJar = AssertJarOnBench(tabletop, shelf.Find(right + "/BottleBox"));
            Assert.That(leftJar.min.y, Is.EqualTo(rightJar.min.y).Within(0.001f));
            Assert.That(rightJar.min.x - leftJar.max.x, Is.GreaterThan(0.4f));
            Assert.That(shelf.Find(left).GetComponent<BoxCollider2D>().OverlapPoint(leftJar.center), Is.True);
            Assert.That(shelf.Find(right).GetComponent<BoxCollider2D>().OverlapPoint(rightJar.center), Is.True);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [TestCase("Room4_Level1", "SulfuricAcid")]
    [TestCase("Room4_Level2", "PhosphoricAcid")]
    public void CatalystUsedAndOutputJarsRestInsideTheirTabletops(string bayName, string catalyst)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity", OpenSceneMode.Additive);
        try
        {
            Transform bay = System.Array.Find(scene.GetRootGameObjects(),
                root => root.name == "ReactionSetupWing").transform.Find(bayName);
            Transform shelf = bay.Find("ReagentShelf");
            Bounds catalystTabletop = shelf.Find("CatalystWorktop").GetComponent<SpriteRenderer>().bounds;
            AssertJarOnBench(catalystTabletop, shelf.Find(catalyst + "/BottleBox"));
            AssertJarOnBench(catalystTabletop, shelf.Find("WaterCatalystDecoy/BottleBox"));

            Transform used = bay.Find("ReactionRig/UsedJarStand");
            Bounds usedTabletop = used.Find("Visual").GetComponent<SpriteRenderer>().bounds;
            AssertJarOnBench(usedTabletop, used.Find("StartingJar/Body"));
            AssertJarOnBench(usedTabletop, used.Find("SecondJar/Body"));

            Transform output = bay.Find("OutputShelf");
            Bounds outputTabletop = output.Find("Shelf/Visual").GetComponent<SpriteRenderer>().bounds;
            AssertJarOnBench(outputTabletop, output.Find("ProductJar/JarArtSlot"));
            AssertJarOnBench(outputTabletop, output.Find("CoproductJar/JarArtSlot"));
            if (bayName == "Room4_Level2")
                AssertJarOnBench(outputTabletop, output.Find("CrudeAspirinVial/VialVisual"));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [TestCase("sulfuric_acid", "room4MethylBenzoate", "RESULT STRUCTURE")]
    [TestCase("water", null, "NO STRUCTURE READOUT")]
    public void GuidedMeterShowsTheTrialStructureAndRestoresTheTargetAfterReset(
        string catalyst, string resultSprite, string resultCaption)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity", OpenSceneMode.Additive);
        try
        {
            Transform bay = System.Array.Find(scene.GetRootGameObjects(),
                root => root.name == "ReactionSetupWing").transform.Find("Room4_Level1");
            Transform display = bay.Find("ReactionRig/SetupDisplay");
            var presenter = display.GetComponent<ReactionSetupResultPresenter>();
            var drawing = display.Find("AnalyzerArtSlots/ResultStructure").GetComponent<SpriteRenderer>();
            var caption = display.Find("StructureReadout").GetComponent<TMPro.TMP_Text>();
            var owner = bay.GetComponentInChildren<ReactionSetupController>();

            owner.Configure(owner.Definition);
            owner.SetHeaterDocked(true);
            Assert.That(owner.TryAddMainReagent("methanol", ReactionSetupReagentKind.SecondReactant, out _), Is.True);
            Assert.That(owner.SelectCatalystSource(catalyst), Is.True);
            Assert.That(owner.TryChargeCatalystDropper(out _), Is.True);
            Assert.That(owner.TryDoseCatalystDrop(out _), Is.True);
            Assert.That(owner.TryRun().canRun, Is.True);
            owner.TickHeat(owner.Definition.runDurationSeconds);
            Assert.That(owner.TryStopWarm(ModeledWarmStopMethod.VesselLift, out var outcome, out _), Is.True);
            presenter.Refresh();

            Assert.That(drawing.enabled, Is.EqualTo(resultSprite != null));
            Assert.That(drawing.sprite?.name, Is.EqualTo(resultSprite));
            Assert.That(caption.text, Is.EqualTo(resultCaption));

            owner.CompleteAfterInspection(outcome);
            owner.ResetAttempt();
            presenter.Refresh();
            Assert.That(drawing.enabled, Is.True);
            Assert.That(drawing.sprite?.name, Is.EqualTo("room4EthylBenzoate"));
            Assert.That(caption.text, Is.EqualTo("TARGET STRUCTURE"));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static void AssertSprite(Transform bay, string path, string expected)
    {
        SpriteRenderer renderer = bay.Find(path)?.GetComponent<SpriteRenderer>();
        Assert.That(renderer, Is.Not.Null, path);
        Assert.That(renderer.sprite?.name, Is.EqualTo(expected), path);
    }

    private static Bounds AssertJarOnBench(Bounds tabletop, Transform jar)
    {
        Bounds sprite = jar.GetComponent<SpriteRenderer>().sprite.bounds;
        Bounds artwork = new Bounds();
        artwork.SetMinMax(jar.TransformPoint(sprite.min), jar.TransformPoint(sprite.max));
        string context = jar.parent.name;
        // The 72 x 38 bench's inner surface ends at the front rail on row 18.
        Assert.That(artwork.min.y, Is.InRange(tabletop.max.y - tabletop.size.y * 15f / 38f,
            tabletop.max.y - tabletop.size.y * 5f / 38f), context + " base on tabletop");
        Assert.That(artwork.min.x, Is.GreaterThan(tabletop.min.x + tabletop.size.x * 0.15f), context);
        Assert.That(artwork.max.x, Is.LessThan(tabletop.max.x - tabletop.size.x * 0.15f), context);
        Assert.That(jar.localScale.x, Is.EqualTo(jar.localScale.y).Within(0.001f), context);
        return artwork;
    }
}
