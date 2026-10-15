using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ReactionSetupWingSceneTests
{
    private const string WingPath =
        "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity";
    private const string LandingPath =
        "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity";
    private Scene wing;
    private Scene landing;

    [SetUp]
    public void OpenScenes()
    {
        wing = EditorSceneManager.OpenScene(WingPath, OpenSceneMode.Additive);
        landing = EditorSceneManager.OpenScene(LandingPath,
            OpenSceneMode.Additive);
    }

    [TearDown]
    public void CloseScenes()
    {
        if (landing.IsValid() && landing.isLoaded)
            EditorSceneManager.CloseScene(landing, true);
        if (wing.IsValid() && wing.isLoaded)
            EditorSceneManager.CloseScene(wing, true);
    }

    [Test]
    public void LowerFloorAndWallsCoverTheExtendedStationLane()
    {
        Physics2D.SyncTransforms();
        Transform environment = Find(wing, "Environment");
        Bounds floor = environment.Find("Floor/Visual").GetComponent<SpriteRenderer>().bounds;
        Assert.That(floor.center.y, Is.EqualTo(-1.5f).Within(0.001f));
        Assert.That(floor.size.y, Is.EqualTo(27f).Within(0.001f));
        Assert.That(floor.min.y, Is.EqualTo(-15f).Within(0.001f));
        Assert.That(floor.max.y, Is.EqualTo(12f).Within(0.001f));
        Assert.That(floor.min.x, Is.EqualTo(-10f).Within(0.001f));
        Assert.That(floor.max.x, Is.EqualTo(46f).Within(0.001f));
        Bounds south = environment.Find("Wall_South").GetComponent<Collider2D>().bounds;
        Assert.That(south.center.y, Is.EqualTo(-15f).Within(0.001f));
        foreach (string name in new[] { "Wall_West_South", "Divider_South", "Wall_East_South" })
        {
            Bounds wall = environment.Find(name).GetComponent<Collider2D>().bounds;
            Assert.That(wall.min.y, Is.LessThanOrEqualTo(south.max.y));
            Assert.That(wall.max.y, Is.EqualTo(-1f).Within(0.001f));
            Assert.That(wall.Intersects(south), Is.True, name + " must meet south wall");
        }
        Bounds navigation = Find(wing, "Room4_FellowLabmate_NavigationArea")
            .GetComponent<Collider2D>().bounds;
        Assert.That(navigation.min.y, Is.LessThanOrEqualTo(-14f));
        Assert.That(navigation.max.y, Is.GreaterThanOrEqualTo(11f));
    }

    [Test]
    public void EachBayHasOneVesselOneHeaterThreeRolesAndNoFlowMachine()
    {
        foreach (int level in new[] { 1, 2 }) {
            Transform bay = Find(wing, "Room4_Level" + level);
            Assert.That(bay.GetComponentsInChildren<ReactionSetupHeaterCarriage2D>(true), Has.Length.EqualTo(1));
            Assert.That(bay.GetComponentsInChildren<ReactionSetupBath2D>(true), Has.Length.EqualTo(1));
            Assert.That(bay.GetComponentsInChildren<ReactionSetupVessel2D>(true), Has.Length.EqualTo(1));
            Assert.That(bay.GetComponentsInChildren<ReactionSetupReagentPort>(true), Has.Length.EqualTo(3));
            Assert.That(bay.GetComponentsInChildren<ReactionSetupControl>(true), Has.Length.EqualTo(2));
            foreach (Transform item in bay.GetComponentsInChildren<Transform>(true))
                Assert.That(item.name, Does.Not.Contain("Bridge").And.Not.Contain("Trap").And.Not.Contain("Condenser"));
            var carriage = bay.GetComponentInChildren<ReactionSetupHeaterCarriage2D>(true);
            Assert.That(carriage.gameObject.layer, Is.EqualTo(3));
            Assert.That(carriage.GetComponent<Collider2D>().isTrigger, Is.False);
            Assert.That(carriage.GetComponent<Rigidbody2D>().bodyType, Is.EqualTo(RigidbodyType2D.Kinematic));
            Assert.That(carriage.GetComponent<InteractableObject>(), Is.Null);
            var ports = bay.GetComponentsInChildren<ReactionSetupReagentPort>(true);
            foreach (var port in ports) {
                bool locked = level == 1 && port.Kind == ReactionSetupReagentKind.StartingMaterial;
                Assert.That(port.IsLocked, Is.EqualTo(locked));
            }
        }
    }

    [Test]
    public void GuidedBayHasNestedApparatusAndAspirinBayHasThreeSeparatePushables()
    {
        foreach (int level in new[] { 1, 2 })
        {
            Transform bay = Find(wing, "Room4_Level" + level);
            Transform rig = bay.Find("ReactionRig");
            Transform support = rig.Find("ApparatusSupport");
            Assert.That(support, Is.Not.Null);
            var owner = bay.GetComponentInChildren<ReactionSetupController>(true);
            Assert.That(rig.Find("BathSocket").GetComponent<ReactionSetupBath2D>(), Is.Not.Null);
            Assert.That(rig.Find("SupportedVessel").GetComponent<ReactionSetupVessel2D>(), Is.Not.Null);
            Assert.That(owner.Definition.initialBathPlaced, Is.EqualTo(level == 1));
            Assert.That(owner.Definition.initialVesselPrepared, Is.EqualTo(level == 1));
            Assert.That(support.Find("InstalledBath").gameObject.activeSelf, Is.EqualTo(level == 1));
            Assert.That(support.Find("InstalledVessel").gameObject.activeSelf, Is.EqualTo(level == 1));
            Assert.That(rig.Find("DockLabel").GetComponent<TextMeshPro>().text, Is.EqualTo("UNDER BATH"));
            Assert.That(rig.Find("BathBubblesLeft").position.x, Is.LessThan(support.position.x));
            Assert.That(rig.Find("BathBubblesRight").position.x, Is.GreaterThan(support.position.x));
            Assert.That(rig.Find("UnderVesselStop").position.x, Is.EqualTo(support.position.x).Within(0.01f));
            var loose = bay.GetComponentsInChildren<ReactionSetupPushApparatus2D>(true);
            Assert.That(loose, Has.Length.EqualTo(level == 1 ? 0 : 3));
            if (level == 2)
            {
                Assert.That(bay.Find("EquipmentBench"), Is.Null);
                Assert.That(new[] { loose[0].Kind, loose[1].Kind, loose[2].Kind },
                    Is.EquivalentTo(new[] { ReactionSetupApparatusKind.Bath,
                        ReactionSetupApparatusKind.Vessel, ReactionSetupApparatusKind.IceBath }));
                foreach (var piece in loose)
                {
                    Assert.That(piece.Owner, Is.SameAs(owner));
                    Assert.That(piece.GetComponent<PushableObject>(), Is.Not.Null);
                    Assert.That(piece.GetComponent<BoxCollider2D>().isTrigger, Is.False);
                    Assert.That(piece.gameObject.layer, Is.EqualTo(3));
                }
                Assert.That(support.GetComponent<BoxCollider2D>().isTrigger, Is.True,
                    "The support cannot block a bath pushed toward its snap point.");
                Assert.That(Vector2.Distance(loose[0].transform.position,
                    loose[1].transform.position), Is.GreaterThan(4f));
            }
            Assert.That(System.Array.Exists(bay.GetComponentsInChildren<ReactionSetupReagent>(true),
                item => item.ReagentId == "water"), Is.False,
                "Bath water is an apparatus medium, never a selectable reactant.");
        }
    }
    [Test] public void ReagentBottlesStayGroupedWithoutLosingTheirRoleColors()
    {
        foreach (int level in new[] { 1, 2 })
        {
            Transform bay = Find(wing, "Room4_Level" + level);
            var bottles = bay.GetComponentsInChildren<ReactionSetupReagent>(true);
            float left = float.PositiveInfinity, right = float.NegativeInfinity;
            foreach (var bottle in bottles)
            {
                left = Mathf.Min(left, bottle.transform.position.x);
                right = Mathf.Max(right, bottle.transform.position.x);
            }
            Assert.That(right - left, Is.LessThanOrEqualTo(level == 1 ? 6f : 11f));
            if (level == 2)
            {
                var acid = System.Array.Find(bottles, b => b.ReagentId == "salicylic_acid");
                var catalyst = System.Array.Find(bottles, b => b.ReagentId == "phosphoric_acid");
                Assert.That(acid.transform.Find("BottleBox").GetComponent<SpriteRenderer>().color,
                    Is.Not.EqualTo(catalyst.transform.Find("BottleBox").GetComponent<SpriteRenderer>().color));
            }
        }
    }

    [Test]
    public void HeaterResetAndDockCoordinatesFollowTheCompactedBays()
    {
        foreach (int level in new[] { 1, 2 })
        {
            Transform rig = Find(wing, "Room4_Level" + level).Find("ReactionRig");
            ReactionSetupHeaterCarriage2D heater = rig.Find("HeaterCarriage")
                .GetComponent<ReactionSetupHeaterCarriage2D>();
            Assert.That(heater.ParkedPosition.x,
                Is.EqualTo(heater.transform.position.x).Within(0.001f));
            Assert.That(heater.DockPosition.x,
                Is.EqualTo(rig.Find("UnderVesselStop").position.x).Within(0.001f));
        }
    }

    [Test]
    public void TwoSidesHaveEqualWidthWithGateAndExitAtTheirEdges()
    {
        Transform environment = Find(wing, "Environment");
        float west = environment.Find("Wall_West_North").position.x;
        float divider = environment.Find("Divider_North").position.x;
        float east = environment.Find("Wall_East_North").position.x;

        Assert.That(west, Is.EqualTo(-10f).Within(0.001f));
        Assert.That(divider - west, Is.EqualTo(28f).Within(0.001f));
        Assert.That(east - divider, Is.EqualTo(28f).Within(0.001f));
        Assert.That(Find(wing, "GateToLevel2").position.x,
            Is.EqualTo(divider).Within(0.001f));
        Assert.That(Find(wing, "ExitDoorToPurificationLab").position.x,
            Is.EqualTo(east).Within(0.001f));
        Assert.That(Find(wing, "PlayerSpawn").position.x,
            Is.EqualTo(-7f).Within(0.001f));
    }

    [Test]
    public void GuidedBayStartsWithFixedBenzoicAcidAndEditableMethanol()
    {
        Transform bay = Find(wing, "Room4_Level1");
        ReactionSetupReagent[] bottles = bay.GetComponentsInChildren<ReactionSetupReagent>(true);
        Assert.That(Array.ConvertAll(bottles, item => item.ReagentId),
            Is.EquivalentTo(new[] { "ethanol", "methanol", "sulfuric_acid" }));

        ReactionSetupController controller = bay.GetComponentInChildren<ReactionSetupController>(true);
        Assert.That(controller.Definition.levelId, Is.EqualTo("room4_level1"));
        Assert.That(controller.Definition.targetStartingMaterialId, Is.EqualTo("benzoic_acid"));
        Assert.That(new SerializedObject(controller.Definition)
            .FindProperty("targetSecondReactantId")?.stringValue,
            Is.EqualTo("ethanol"));
        var acid = bay.Find("ReagentShelf/StartingMaterialPort")
            .GetComponent<ReactionSetupReagentPort>();
        var alcohol = bay.Find("ReagentShelf/SecondReactantPort")
            .GetComponent<ReactionSetupReagentPort>();
        Assert.That(acid.IsLocked, Is.True);
        Assert.That(acid.OccupantId, Is.EqualTo("benzoic_acid"));
        Assert.That(alcohol.IsLocked, Is.False);
        Assert.That(alcohol.OccupantId, Is.EqualTo("methanol"));
    }

    [Test]
    public void GuidedTargetShowsEthylBenzoateWithoutPreapprovingEthanol()
    {
        Transform bay = Find(wing, "Room4_Level1");
        var shelf = bay.Find("ReagentShelf");
        string starting = shelf.Find("StartingMaterialPort/StructureLabel")
            ?.GetComponent<TextMeshPro>().text;
        string alcohol = shelf.Find("SecondReactantPort/StructureLabel")
            ?.GetComponent<TextMeshPro>().text;
        Assert.That(starting, Does.Contain("COOH"));
        Assert.That(alcohol, Does.Contain("OH"));
        Assert.That(shelf.Find("StartingMaterialPort/PortLabel")
            .GetComponent<TextMeshPro>().text, Does.Contain("benzoic acid"));
        Assert.That(shelf.Find("SecondReactantPort/PortLabel")
            .GetComponent<TextMeshPro>().text, Does.Contain("methanol"));
        var result = bay.Find("ReactionRig/SetupDisplay/Result")
            .GetComponent<TextMeshPro>();
        Assert.That(result.text, Does.Not.Contain("ETHANOL IS CORRECT"));
    }

    [Test]
    public void IndependentAssemblyHasFiveBottlesAndUnverifiedBenzoicAcid()
    {
        Transform bay = Find(wing, "Room4_Level2");
        ReactionSetupReagent[] bottles = bay.GetComponentsInChildren<ReactionSetupReagent>(true);
        Assert.That(bottles, Has.Length.EqualTo(5));
        var ids = new HashSet<string>();
        foreach (ReactionSetupReagent bottle in bottles) ids.Add(bottle.ReagentId);
        Assert.That(ids, Is.EquivalentTo(new[] {
            "salicylic_acid", "benzoic_acid", "ethanoic_anhydride",
            "ethanoic_acid", "phosphoric_acid" }));

        ReactionSetupController controller = bay.GetComponentInChildren<ReactionSetupController>(true);
        Assert.That(controller.Definition.levelId, Is.EqualTo("room4_level2"));
        Assert.That(controller.Definition.initialStartingMaterialId, Is.EqualTo("benzoic_acid"));
        Assert.That(new SerializedObject(controller.Definition)
            .FindProperty("initialSecondReactantId")?.stringValue, Is.Empty);
        Assert.That(controller.Definition.initialVesselPrepared, Is.False);
        Assert.That(bay.Find("ReagentShelf/StartingMaterialPort")
            .GetComponent<ReactionSetupReagentPort>().OccupantId,
            Is.EqualTo("benzoic_acid"));
    }

    [Test]
    public void IndependentShelfInspectionsShowNeutralStructures()
    {
        Transform shelf = Find(wing, "Room4_Level2").Find("ReagentShelf");
        var expected = new[] {
            new[] { "SalicylicAcid", "C7H6O3", "OH", "COOH" },
            new[] { "BenzoicAcid", "C7H6O2", "COOH", "ring" },
            new[] { "EthanoicAnhydride", "C4H6O3", "CH3-C(=O)-O-", "" },
            new[] { "EthanoicAcid", "C2H4O2", "CH3-C(=O)", "" }
        };
        foreach (string[] item in expected) {
            var bottle = shelf.Find(item[0]);
            var label = bottle.Find("ReagentLabel").GetComponent<TextMeshPro>();
            var reagent = bottle.GetComponent<ReactionSetupReagent>();
            Assert.That(reagent.Formula, Is.EqualTo(item[1]));
            Assert.That(reagent.StructureDescription, Does.Contain(item[2]));
            Assert.That(label.text, Does.Not.Contain("CORRECT")
                .And.Not.Contain("WRONG"));
        }
    }

    [Test]
    public void IndependentBayShowsStructuresWithoutMandatorySiteMarks()
    {
        Physics2D.SyncTransforms();
        Transform rig = Find(wing, "Room4_Level2").Find("ReactionRig");
        Transform blueprint = rig.Find("TargetBlueprint");
        Assert.That(blueprint, Is.Not.Null);
        string comparison = blueprint.Find("TargetStructure")
            .GetComponent<TextMeshPro>().text;
        Assert.That(comparison, Does.Contain("START: C6H4(OH)-COOH")
            .And.Contain("TARGET: C6H4(OC(=O)CH3)-COOH"));
        Assert.That(blueprint.GetComponentsInChildren<ReactionSetupSiteMarker2D>(true),
            Is.Empty);
    }

    [Test]
    public void BothWallHintsExplainTheTaskWithoutNamingAnswerBottles()
    {
        foreach (int level in new[] { 1, 2 }) {
            Transform board = Find(wing, "Room4_Level" + level).Find("WallHintBoard");
            var note = board.GetComponent<InteractableObject>();
            string message = new SerializedObject(note)
                .FindProperty("interactionMessage").stringValue;
            Assert.That(message, Does.Not.Contain("Salicylic")
                .And.Not.Contain("Ethanoic")
                .And.Not.Contain("Phosphoric"));
            Assert.That(message, Does.Contain(level == 1
                ? "compare the product with the target"
                : "Cooling has a different role after the reaction"));
        }
    }

    [Test]
    public void CatalystPortLabelsDoNotCoverCatalystBottleLabels()
    {
        foreach (int level in new[] { 1, 2 }) {
            Transform shelf = Find(wing, "Room4_Level" + level).Find("ReagentShelf");
            TextMeshPro portLabel = shelf.Find("CatalystPort/PortLabel")
                .GetComponent<TextMeshPro>();
            TextMeshPro bottleLabel = shelf.Find((level == 1 ? "SulfuricAcid" : "PhosphoricAcid") + "/ReagentLabel")
                .GetComponent<TextMeshPro>();
            Assert.That(Overlaps(LabelRect(portLabel.transform),
                LabelRect(bottleLabel.transform)), Is.False,
                "Level " + level + " catalyst labels overlap");
        }
    }

    [Test]
    public void CatalystBottleInspectionShowsNameAndFormulaBeforeRun()
    {
        foreach (int level in new[] { 1, 2 }) {
            Transform bottle = Find(wing, "Room4_Level" + level)
                .Find("ReagentShelf/" + (level == 1 ? "SulfuricAcid" : "PhosphoricAcid"));
            ReactionSetupReagent reagent = bottle.GetComponent<ReactionSetupReagent>();
            TextMeshPro label = bottle.Find("ReagentLabel")
                .GetComponent<TextMeshPro>();
            Assert.That(reagent.Formula, Is.EqualTo(level == 1 ? "H2SO4" : "H3PO4"));
            Assert.That(reagent.SelectionMessage, Does.Contain(reagent.Formula));
            Assert.That(label.text, Does.Not.Contain("CORRECT").And.Not.Contain("WRONG"));
        }
    }

    [Test]
    public void InWorldSetupCluesHaveReadableFontSizes()
    {
        foreach (int level in new[] { 1, 2 })
        {
            Transform bay = Find(wing, "Room4_Level" + level);
            foreach (TextMeshPro label in bay.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (string.IsNullOrWhiteSpace(label.text)) continue;
                Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(3f),
                    $"Level {level} {label.transform.parent?.name}/{label.name} is too small to read in the room view.");
            }
        }
    }

    [Test]
    public void EachBayHasAReadableResultPanelThatStartsWithoutAnAnswer()
    {
        foreach (int level in new[] { 1, 2 }) {
            Transform bay = Find(wing, "Room4_Level" + level);
            Transform rig = bay.Find("ReactionRig");
            Assert.That(rig.Find("ResultPanel"), Is.Not.Null);
            TextMeshPro result = rig.Find("SetupDisplay/Result")
                .GetComponent<TextMeshPro>();
            Assert.That(result, Is.Not.Null);
            Assert.That(result.rectTransform.sizeDelta.x, Is.GreaterThanOrEqualTo(6.5f));
            Transform display = rig.Find("SetupDisplay");
            Assert.That(display.GetComponent<ReactionSetupResultInspect2D>(), Is.Not.Null);
            foreach (string slot in new[] { "Housing", "IdleDisplay",
                "HeatingDisplay", "CorrectDisplay", "WrongDisplay",
                "ResultStructure" })
                Assert.That(display.Find("AnalyzerArtSlots/" + slot), Is.Not.Null);
            Assert.That(bay.Find("OutputShelf")
                .GetComponent<Room4OutcomeShelf2D>(), Is.Not.Null);
            Assert.That(bay.Find("InspectionTable")
                .GetComponent<Room4InspectionTable2D>(), Is.Not.Null);
            Assert.That(result.text, Does.Not.Contain("salicylic_acid")
                .And.Not.Contain("ethanoic_anhydride")
                .And.Not.Contain("CATALYST ABSENT; HEATER PARKED"));
        }
    }

    [Test]
    public void AnalyzerAndOutputBenchAreAdjacentWithoutBlockingTheLowerLane()
    {
        Physics2D.SyncTransforms();
        foreach (int level in new[] { 1, 2 })
        {
            Transform bay = Find(wing, "Room4_Level" + level);
            Bounds analyzer = bay.Find("ReactionRig/SetupDisplay/AnalyzerArtSlots/Housing")
                .GetComponent<SpriteRenderer>().bounds;
            Bounds output = bay.Find("OutputShelf/Shelf/Visual")
                .GetComponent<SpriteRenderer>().bounds;
            float horizontalGap = output.min.x - analyzer.max.x;
            Assert.That(horizontalGap, Is.InRange(0.3f, 2f),
                "Level " + level + " analyzer and outputs need a readable side-by-side gap");
            Assert.That(Mathf.Abs(output.center.y - analyzer.center.y),
                Is.LessThan(0.5f));
            Assert.That(Vector2.Distance(bay.Find("InspectionTable").position,
                bay.Find("OutputShelf").position), Is.GreaterThan(12f),
                "C's discussion table is separate from the adjacent analyzer and output bench");
            Assert.That(bay.Find("InspectionTable").position.y,
                Is.InRange(-10f, -6f), "The checking table must leave the lower lane clear");
        }
        Transform second = Find(wing, "Room4_Level2");
        Assert.That(second.Find("LooseApparatus/LooseWarmBath")
            .GetComponent<Collider2D>().bounds.min.y, Is.GreaterThan(-11.2f));
        Assert.That(Vector2.Distance(second.Find("LooseApparatus/LooseIceBath").position,
            second.Find("OutputShelf").position), Is.GreaterThan(6f));
        Assert.That(Find(wing, "ExitLabel").position.y, Is.GreaterThan(-3.5f));
    }

    [Test]
    public void WarmBathBeginsInsideTheSecondBayAwayFromItsEntrance()
    {
        Transform bay = Find(wing, "Room4_Level2");
        Transform bath = bay.Find("LooseApparatus/LooseWarmBath");
        Assert.That(bath, Is.Not.Null);
        Assert.That(bath.position.x, Is.GreaterThan(27f));
        Assert.That(bath.position.y, Is.LessThan(-7.5f));
        Assert.That(Find(wing, "SeniorChemistC")
            .GetComponent<Room4ChemistCPlacement2D>(), Is.Not.Null);
    }

    [Test]
    public void WallHintsAreReachableFromClearFloorWithNormalInteractionRadius()
    {
        Physics2D.SyncTransforms();
        foreach (int level in new[] { 1, 2 }) {
            Transform board = Find(wing, "Room4_Level" + level).Find("WallHintBoard");
            var collider = board.GetComponent<Collider2D>();
            Vector2 player = (Vector2)board.position + Vector2.down * 1.1f;
            Assert.That(Vector2.Distance(player, collider.ClosestPoint(player)), Is.LessThan(0.85f));
            foreach (GameObject root in wing.GetRootGameObjects())
                foreach (Collider2D solid in root.GetComponentsInChildren<Collider2D>()) {
                    if (solid.isTrigger) continue;
                    Bounds b = solid.bounds; b.Expand(0.98f);
                    Assert.That(b.Contains(player), Is.False, solid.name + " blocks hint approach");
                }
        }
    }

    [Test]
    public void ActiveWorldLabelsAndPuzzlePropsHaveNoUnintendedOverlaps()
    {
        var labels = new List<TextMeshPro>();
        var solids = new List<Collider2D>();
        var overlaps = new List<string>();
        foreach (GameObject root in wing.GetRootGameObjects())
        {
            foreach (TextMeshPro label in
                root.GetComponentsInChildren<TextMeshPro>(false))
                if (!string.IsNullOrWhiteSpace(label.text))
                    labels.Add(label);
            foreach (Collider2D solid in
                root.GetComponentsInChildren<Collider2D>(false))
                if (!solid.isTrigger && solid.name != "Floor")
                    solids.Add(solid);
        }

        for (int first = 0; first < labels.Count; first++)
        {
            Rect firstBounds = LabelRect(labels[first].transform);
            for (int second = first + 1; second < labels.Count; second++)
                if (Overlaps(firstBounds,
                    LabelRect(labels[second].transform)))
                    overlaps.Add(labels[first].name + " crosses " + labels[second].name);
            foreach (Collider2D solid in solids)
            {
                if (IsMountedHintOverlap(labels[first], solid)) continue;
                if (Overlaps(firstBounds, ColliderRect(solid.transform)))
                    overlaps.Add(labels[first].name + " crosses " + solid.name);
            }
        }

        for (int first = 0; first < solids.Count; first++)
            for (int second = first + 1; second < solids.Count; second++)
            {
                if (IsWall(solids[first].name) && IsWall(solids[second].name))
                    continue;
                if (IsMountedHintOverlap(solids[first], solids[second]))
                    continue;
                if (Overlaps(ColliderRect(solids[first].transform),
                    ColliderRect(solids[second].transform)))
                    overlaps.Add(solids[first].name + " crosses " + solids[second].name);
            }
        Assert.That(overlaps, Is.Empty, string.Join("; ", overlaps));
    }

    private static bool IsWall(string name) =>
        name.StartsWith("Wall_", StringComparison.Ordinal) ||
        name.StartsWith("Divider_", StringComparison.Ordinal);

    private static bool IsMountedHintOverlap(TextMeshPro label,
        Collider2D solid) =>
        label.transform.parent != null &&
        (label.transform.parent.name == "WallHintBoard" ||
         label.transform.parent.name == "TargetBlueprint") &&
        (solid.transform == label.transform.parent ||
         solid.name == "Wall_North");

    private static bool IsMountedHintOverlap(Collider2D first,
        Collider2D second) =>
        (first.name == "WallHintBoard" && second.name == "Wall_North") ||
        (second.name == "WallHintBoard" && first.name == "Wall_North");

    private static bool Overlaps(Rect first, Rect second) =>
        Mathf.Min(first.xMax, second.xMax) -
            Mathf.Max(first.xMin, second.xMin) > 0.01f &&
        Mathf.Min(first.yMax, second.yMax) -
            Mathf.Max(first.yMin, second.yMin) > 0.01f;

    private static Rect LabelRect(Transform item)
    {
        RectTransform rect = item.GetComponent<TextMeshPro>().rectTransform;
        Vector2 size = Vector2.Scale(rect.sizeDelta, rect.lossyScale);
        return new Rect(item.position.x - size.x / 2f,
            item.position.y - size.y / 2f, size.x, size.y);
    }

    private static Rect ColliderRect(Transform item)
    {
        Bounds bounds = item.GetComponent<Collider2D>().bounds;
        return new Rect(bounds.min.x, bounds.min.y,
            bounds.size.x, bounds.size.y);
    }

    private static void AssertMatchingFootprint(Transform item,
        string visualName, float minimumWidth)
    {
        BoxCollider2D solid = item.GetComponent<BoxCollider2D>();
        SpriteRenderer visual = item.Find(visualName)
            .GetComponent<SpriteRenderer>();
        Assert.That(solid.size.x, Is.GreaterThanOrEqualTo(minimumWidth),
            item.name + " interaction footprint");
        Assert.That(visual.bounds.size.x,
            Is.EqualTo(solid.bounds.size.x).Within(0.02f),
            item.name + " visual and collision width");
        Assert.That(visual.bounds.size.y,
            Is.EqualTo(solid.bounds.size.y).Within(0.02f),
            item.name + " visual and collision height");
    }

    [Test]
    public void PurificationLandingHasTwoPlayableStationsAndAValidArrival()
    {
        Transform spawn = Find(landing, "PlayerSpawn");
        Assert.That(spawn, Is.Not.Null);
        Assert.That(spawn.CompareTag("PlayerSpawn"), Is.True);
        Assert.That(Find(landing, "ArrivalTrigger")
            .GetComponent<LevelEntryTrigger>(), Is.Not.Null);
        Assert.That(Find(landing, "Room5-Purification_Lab")
            .GetComponent<LevelManager>(), Is.Not.Null);
        foreach (string id in new[] { "room5_level1", "room5_level2" })
        {
            Assert.That(Find(landing, "Route_" + id)
                .GetComponent<FellowLabmateRoute2D>().Validate(
                    out string error), Is.True, error);
        }
        Assert.That(Find(landing, "Room5_Level1")
            .GetComponent<PurificationBenchController2D>(), Is.Not.Null);
        Assert.That(Find(landing, "Room5_Level2")
            .GetComponent<PurificationBenchController2D>(), Is.Not.Null);
        Assert.That(Find(landing, "ExitToAspirinApplicationChamber")
            .GetComponent<SceneTransitionTrigger>(), Is.Not.Null);
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform item in
                root.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item;
        return null;
    }
}
