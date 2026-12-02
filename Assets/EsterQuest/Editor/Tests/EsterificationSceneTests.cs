using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EsterificationSceneTests
{
    private const string Path =
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";
    private Scene scene;
    private bool opened;

    [SetUp]
    public void OpenScene()
    {
        scene = SceneManager.GetSceneByPath(Path);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive);
            opened = true;
        }
    }

    [TearDown]
    public void CloseScene()
    {
        if (opened && scene.IsValid() && scene.isLoaded)
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void HasOneEntranceAndThreeOrderedChambers()
    {
        Transform room = Find("Room3-Esterification_Chambers").transform;
        Assert.That(Find("Room3-Functional_Group_Hall"), Is.Null);
        foreach (string name in new[] {
            "Entrance", "Level3-1_ReactantProductSort",
            "Level3-2_EsterModel", "Level3-3_SalicylateBridge" })
        {
            Assert.That(room.Find(name), Is.Not.Null, name + " must be a direct room child.");
        }
        Assert.That(Find("Chamber1"), Is.Null);
        Assert.That(Find("Chamber2"), Is.Null);
        Assert.That(Find("FinalChamber"), Is.Null);
        Assert.That(Find("PlayerSpawn"), Is.Not.Null);
        Assert.That(Components<LevelManager>(), Has.Length.EqualTo(4));
        int starters = 0;
        foreach (LevelManager manager in Components<LevelManager>())
        {
            SerializedObject serialized = new SerializedObject(manager);
            if (serialized.FindProperty("initializeOnStart").boolValue)
            {
                starters++;
                Assert.That(manager.GetLevelId(),
                    Is.EqualTo("room3_level0"));
            }
        }

        Assert.That(starters, Is.EqualTo(1));
        Assert.That(Components<LevelEntryTrigger>(), Has.Length.EqualTo(5));
    }

    [Test]
    public void ReturnCrossingsRetainTheirChamberTriggers()
    {
        foreach (var expected in new[]
        {
            (level: "room3_level1", chamber: "Level3-1_ReactantProductSort",
                gateX: Room3LayoutGeometry.FirstGateX),
            (level: "room3_level2", chamber: "Level3-2_EsterModel",
                gateX: Room3LayoutGeometry.SecondGateX)
        })
        {
            Transform chamber = Find(expected.chamber).transform;
            Transform returnEntry = chamber.Find(
                $"ReturnTrigger_{expected.level}");
            Assert.That(returnEntry, Is.Not.Null, expected.level);
            Assert.That(returnEntry.position.x,
                Is.EqualTo(expected.gateX - 1.5f).Within(0.01f));
            BoxCollider2D area = returnEntry.GetComponent<BoxCollider2D>();
            Assert.That(area.isTrigger, Is.True);
            Assert.That(area.size,
                Is.EqualTo(new Vector2(1f, 26.5f)));
            SerializedObject trigger = new SerializedObject(
                returnEntry.GetComponent<LevelEntryTrigger>());
            Assert.That(trigger.FindProperty("roomId").stringValue,
                Is.EqualTo("room3"));
            Assert.That(trigger.FindProperty("levelId").stringValue,
                Is.EqualTo(expected.level));
            Assert.That(trigger.FindProperty("triggerOnlyOnce").boolValue,
                Is.False);
            Assert.That(trigger.FindProperty("objectiveStateSource")
                .objectReferenceValue,
                Is.SameAs(chamber.Find("ReactionModel")
                    .GetComponent<ReactionPuzzleController>()));
        }
    }

    [Test]
    public void GatesAndExitRequireTheCorrectLevels()
    {
        AssertGate("GateToLevel2", "room3_level1");
        AssertGate("GateToLevel3", "room3_level2");
        AssertGate("ExitDoorToReactionSetupWing", "room3_level3");
        SceneTransitionTrigger exit = Find("ExitToReactionSetupWing")
            .GetComponent<SceneTransitionTrigger>();
        Assert.That(exit, Is.Not.Null);
        SerializedObject serialized = new SerializedObject(exit);
        Assert.That(serialized.FindProperty("targetSceneName").stringValue,
            Is.EqualTo("ReactionSetupWing"));
        Assert.That(serialized.FindProperty("requiredLevelId").stringValue,
            Is.EqualTo("room3_level3"));
        BoxCollider2D door = Find("ExitDoorToReactionSetupWing")
            .GetComponent<BoxCollider2D>();
        Assert.That(door.isTrigger, Is.False);
        Assert.That(door.size, Is.EqualTo(new Vector2(1f, 2f)));
        Assert.That(new SerializedObject(Find("ExitDoorToReactionSetupWing")
            .GetComponent<LevelGate>())
            .FindProperty("hideWhenUnlocked").boolValue, Is.True);
        Assert.That(exit.transform.position.x,
            Is.GreaterThan(door.transform.position.x));
    }

    [Test]
    public void ReactionSetupWingHasAnArrivalSpawnAndNoWeekEightPuzzle()
    {
        const string wingPath = "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity";
        Scene wing = SceneManager.GetSceneByPath(wingPath);
        bool openedWing = !wing.IsValid() || !wing.isLoaded;
        if (openedWing)
            wing = EditorSceneManager.OpenScene(wingPath, OpenSceneMode.Additive);
        try
        {
            Transform spawn = ArrayFromScene<Transform>(wing)
                .FirstOrDefault(item => item.CompareTag("PlayerSpawn"));
            Assert.That(spawn, Is.Not.Null,
                "SceneFlowManager requires a tagged destination spawn.");
            LevelManager[] managers = ArrayFromScene<LevelManager>(wing);
            Assert.That(managers.Select(manager => manager.GetLevelId()),
                Is.EquivalentTo(new[] { "room4_level0", "room4_level1", "room4_level2" }));
            Assert.That(managers.Single(manager => manager.GetLevelId() == "room4_level0")
                .GetInitialObjective(),
                Is.EqualTo("Explore the Reaction Setup Wing."));
            Assert.That(ArrayFromScene<ReactionPuzzleController>(wing),
                Is.Empty);
        }
        finally
        {
            if (openedWing)
                EditorSceneManager.CloseScene(wing, true);
        }
    }

    [Test]
    public void SmallSolidGatesBelongToTheirPrecedingLevel()
    {
        AssertSmallGate("GateToLevel2", "Level3-1_ReactantProductSort", Room3LayoutGeometry.FirstGateX);
        AssertSmallGate("GateToLevel3", "Level3-2_EsterModel", Room3LayoutGeometry.SecondGateX);
    }

    private void AssertSmallGate(string gateName, string parent, float x)
    {
        GameObject gate = Find(gateName);
        Assert.That(gate.transform.parent.name, Is.EqualTo(parent));
        Assert.That(gate.transform.position.x, Is.EqualTo(x).Within(0.01f));
        BoxCollider2D solid = gate.GetComponent<BoxCollider2D>();
        Assert.That(solid.isTrigger, Is.False);
        Assert.That(solid.size, Is.EqualTo(new Vector2(1f, 2f)));
        SpriteRenderer visual = gate.transform.Find("DoorVisual")
            .GetComponent<SpriteRenderer>();
        Assert.That(visual.bounds.size.x, Is.InRange(0.6f, 1.5f));
        Assert.That(visual.bounds.size.y, Is.EqualTo(2f).Within(0.01f));
    }

    [Test]
    public void EveryChamberOwnsItsMaterialsAndOneScentHintBoard()
    {
        string[] names = { "Level3-1_ReactantProductSort",
            "Level3-2_EsterModel", "Level3-3_SalicylateBridge" };
        for (int index = 0; index < names.Length; index++)
        {
            Transform level = Find(names[index]).transform;
            Assert.That(level.Find("ReactionModel"), Is.Not.Null, names[index]);
            Assert.That(level.Find("OutputShelf"), Is.Not.Null, names[index]);
            Assert.That(level.Find("SeniorChemistB_CheckTable"), Is.Not.Null,
                names[index]);
            Assert.That(level.GetComponentsInChildren<EsterCheckTable>(true),
                Has.Length.EqualTo(1), names[index]);
            Assert.That(level.GetComponentsInChildren<InteractableObject>(true)
                .Count(item => item.name == "ScentHintBoard"),
                Is.EqualTo(1), names[index]);
        }
        Assert.That(Find("GateToLevel2").transform.parent.name,
            Is.EqualTo(names[0]));
        Assert.That(Find("GateToLevel3").transform.parent.name,
            Is.EqualTo(names[1]));
    }

    [Test]
    public void LaterChambersPresentThePlannedAcidsAndAlcohols()
    {
        foreach (var expected in new[]
        {
            (chamber: "Level3-2_EsterModel",
                acids: new[] { "ethanoic_acid", "propanoic_acid" },
                alcohols: new[] { "ethanol", "propan_1_ol" }),
            (chamber: "Level3-3_SalicylateBridge",
                acids: new[] { "salicylic_acid", "benzoic_acid" },
                alcohols: new[] { "methanol", "ethanol", "benzyl_alcohol" })
        })
        {
            Transform chamber = Find(expected.chamber).transform;
            ReactionPuzzleController puzzle = chamber.Find("ReactionModel")
                .GetComponent<ReactionPuzzleController>();
            Assert.That(puzzle.Definition.slots[0].acceptedComponentIds,
                Is.EquivalentTo(expected.acids), expected.chamber + " acids");
            Assert.That(puzzle.Definition.slots[1].acceptedComponentIds,
                Is.EquivalentTo(expected.alcohols),
                expected.chamber + " alcohols");
            ReactionPushToken[] inputs = chamber
                .GetComponentsInChildren<ReactionPushToken>(true);
            Assert.That(inputs.Select(input => input.ComponentId),
                Is.EquivalentTo(expected.acids.Concat(expected.alcohols)),
                expected.chamber);
            foreach (ReactionPushToken input in inputs)
            {
                ReactionComponentDefinition component = puzzle.Definition
                    .FindComponent(input.ComponentId);
                TMP_Text label = input.transform.Find("NameLabel")
                    .GetComponent<TMP_Text>();
                Assert.That(label.text,
                    Is.EqualTo(component.displayName + "\n" + component.formula),
                    input.ComponentId + " should show its name and formula.");
                Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(2f),
                    input.ComponentId + " must remain legible.");
            }
        }
    }

    [Test]
    public void SecondChamberHintAsksPlayersToCompareBothEsterSides()
    {
        RoomHintBoard2D board = Find("Level3-2_EsterModel")
            .transform.Find("ScentHintBoard")
            .GetComponent<RoomHintBoard2D>();
        Assert.That(board, Is.Not.Null);
        JournalEntryData data = AssetDatabase.LoadAssetAtPath<JournalEntryData>(
            "Assets/EsterQuest/Data/JournalEntryData.asset");
        string note = data.GetEntry(board.HintKey).body;
        Assert.That(note, Does.Contain("each side"));
        Assert.That(note, Does.Not.Contain("pear-like"));
    }

    [Test]
    public void ReadingEachStructureBoardUnlocksOnlyItsHintInTheJournal()
    {
        JournalEntryData data = AssetDatabase.LoadAssetAtPath<JournalEntryData>(
            "Assets/EsterQuest/Data/JournalEntryData.asset");
        Assert.That(data, Is.Not.Null);
        GameObject services = new GameObject("Room 3 hint journal test");
        RoomHintImageUI viewer = null;
        services.SetActive(false);
        try
        {
            JournalManager journal = services.AddComponent<JournalManager>();
            typeof(JournalManager).GetField("journalEntryData",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(journal, data);
            services.SetActive(true);
            typeof(JournalManager).GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(journal, null);
            InteractionUI interaction = services.AddComponent<InteractionUI>();
            string[] chambers = { "Level3-1_ReactantProductSort",
                "Level3-2_EsterModel", "Level3-3_SalicylateBridge" };
            string[] scents = { "fruity", "pear-like", "wintergreen" };
            string[] products = { "disc_ethyl_ethanoate",
                "disc_propyl_ethanoate", "disc_methyl_salicylate" };
            for (int index = 0; index < chambers.Length; index++)
            {
                RoomHintBoard2D board = Find(chambers[index]).transform
                    .Find("ScentHintBoard").GetComponent<RoomHintBoard2D>();
                string expectedId = $"disc_room3_scent_hint_level{index + 1}";
                Assert.That(board, Is.Not.Null, chambers[index]);
                Assert.That(board.HintKey, Is.EqualTo(expectedId), chambers[index]);
                JournalEntryDefinition entry = data.GetEntry(expectedId);
                Assert.That(entry, Is.Not.Null, expectedId);
                Assert.That(entry.section,
                    Is.EqualTo(JournalSection.FeedbackAndHints));
                Assert.That(entry.unlockType,
                    Is.EqualTo(JournalUnlockType.ManualDiscovery));
                Assert.That(entry.unlockId, Is.EqualTo(expectedId));
                Assert.That(entry.body, Does.Not.Contain(scents[index]).IgnoreCase);
                Assert.That(journal.IsEntryUnlocked(expectedId), Is.False);
                board.Interact(interaction);
                viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
                Assert.That(viewer, Is.Not.Null, chambers[index]);
                Assert.That(viewer.CurrentImage, Is.SameAs(RoomHintCatalog.Load().Find(expectedId)), chambers[index]);
                if (index == 2)
                {
                    Assert.That(viewer.GetComponentsInChildren<TMP_Text>()
                        .Select(label => label.text), Does.Contain("KEEP THE RING OH"));
                }
                viewer.Close();
                Assert.That(journal.IsEntryUnlocked(expectedId), Is.True);
                Assert.That(journal.IsEntryUnlocked(products[index]), Is.False,
                    "The product observation is earned by making the ester.");
            }

            Assert.That(journal.GetEntriesBySection(
                JournalSection.FeedbackAndHints).Count,
                Is.EqualTo(3));
        }
        finally
        {
            if (viewer != null) Object.DestroyImmediate(viewer.gameObject);
            Object.DestroyImmediate(services);
        }
    }

    [Test]
    public void ReversibleReactantCuesAppearOnlyWithProducedOutputs()
    {
        foreach (string name in new[] {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge" })
        {
            Transform level = Find(name).transform;
            Transform cue = level.Find(
                "OutputShelf/Transformation/LeftoverReactantCues");
            Assert.That(cue, Is.Not.Null, name);
            Assert.That(cue.gameObject.activeSelf, Is.False, name);
            ReactionPuzzleController puzzle = level.Find("ReactionModel")
                .GetComponent<ReactionPuzzleController>();
            ReactionTransformationPresenter presenter = level.Find(
                "OutputShelf/Transformation")
                .GetComponent<ReactionTransformationPresenter>();
            presenter.Show(puzzle.Definition.TargetRecipe, null,
                puzzle, puzzle.Definition);
            Assert.That(cue.gameObject.activeSelf, Is.True, name);
            Assert.That(cue.GetComponentsInChildren<SpriteRenderer>(true), Is.Empty,
                "Extra reactant icons would look like selectable samples beneath the bench.");
            Assert.That(cue.GetComponentInChildren<TMP_Text>().text,
                Does.Contain("ACID AND ALCOHOL MAY REMAIN"), name);
            presenter.ResetPresentation();
            Assert.That(cue.gameObject.activeSelf, Is.False, name);
        }
    }

    [Test]
    public void LargerRoomDividersCloseAroundTheTwoUnitDoorways()
    {
        SpriteRenderer floor = Find("Floor").GetComponentInChildren<SpriteRenderer>();
        Assert.That(floor.bounds.size.x, Is.EqualTo(Room3LayoutGeometry.ExitX).Within(0.01f));
        Assert.That(floor.bounds.min.x, Is.EqualTo(0f).Within(0.01f));
        Assert.That(floor.bounds.max.x, Is.EqualTo(Room3LayoutGeometry.ExitX).Within(0.01f));
        Assert.That(floor.bounds.min.y, Is.EqualTo(-21.5f).Within(0.01f));
        Assert.That(floor.bounds.max.y, Is.EqualTo(5f).Within(0.01f));
        Assert.That(Find("Wall_South").transform.position.y,
            Is.EqualTo(-21.5f).Within(0.01f));
        foreach (string side in new[] { "Wall_West", "Wall_East_South" })
            Assert.That(Find(side).GetComponent<BoxCollider2D>().bounds.min.y,
                Is.LessThanOrEqualTo(Find("Wall_South")
                    .GetComponent<BoxCollider2D>().bounds.max.y), side);
        foreach (string side in new[] { "Wall_West", "Wall_East_North" })
            Assert.That(Find(side).GetComponent<BoxCollider2D>().bounds.max.y,
                Is.GreaterThanOrEqualTo(Find("Wall_North")
                    .GetComponent<BoxCollider2D>().bounds.min.y), side);
        Assert.That(Find("Wall_East_North").GetComponent<BoxCollider2D>()
            .bounds.min.y, Is.EqualTo(1f).Within(0.01f));
        Assert.That(Find("Wall_East_South").GetComponent<BoxCollider2D>()
            .bounds.max.y, Is.EqualTo(-1f).Within(0.01f));
        foreach (int x in new[] { (int)Room3LayoutGeometry.FirstGateX, (int)Room3LayoutGeometry.SecondGateX })
        {
            BoxCollider2D upper = Find($"Divider_{x}_North")
                .GetComponent<BoxCollider2D>();
            BoxCollider2D lower = Find($"Divider_{x}_South")
                .GetComponent<BoxCollider2D>();
            BoxCollider2D door = Find(x == Room3LayoutGeometry.FirstGateX ? "GateToLevel2" :
                "GateToLevel3").GetComponent<BoxCollider2D>();
            Assert.That(lower.bounds.max.y, Is.EqualTo(-1f).Within(0.01f));
            Assert.That(upper.bounds.min.y, Is.EqualTo(1f).Within(0.01f));
            Assert.That(door.bounds.min.y, Is.EqualTo(-1f).Within(0.01f));
            Assert.That(door.bounds.max.y, Is.EqualTo(1f).Within(0.01f));
            Assert.That(upper.bounds.max.y,
                Is.GreaterThanOrEqualTo(Find("Wall_North")
                    .GetComponent<BoxCollider2D>().bounds.min.y));
            Assert.That(lower.bounds.min.y,
                Is.LessThanOrEqualTo(Find("Wall_South")
                    .GetComponent<BoxCollider2D>().bounds.max.y));
        }
    }

    [Test]
    public void FirstChamberCannotBeEnteredOutsideItsObjectiveTrigger()
    {
        BoxCollider2D entry = Find("EntryTrigger_room3_level1")
            .GetComponent<BoxCollider2D>();
        Assert.That(entry.bounds.min.y,
            Is.LessThanOrEqualTo(Find("Wall_South")
                .GetComponent<BoxCollider2D>().bounds.max.y));
        Assert.That(entry.bounds.max.y,
            Is.GreaterThanOrEqualTo(Find("Wall_North")
                .GetComponent<BoxCollider2D>().bounds.min.y));
    }

    [Test]
    public void EveryEntryAndReturnTriggerCoversTheExtendedFloorDepth()
    {
        Physics2D.SyncTransforms();
        foreach (LevelEntryTrigger trigger in Components<LevelEntryTrigger>())
        {
            Bounds bounds = trigger.GetComponent<BoxCollider2D>().bounds;
            Assert.That(bounds.min.y, Is.EqualTo(-21.5f).Within(0.01f), trigger.name);
            Assert.That(bounds.max.y, Is.EqualTo(5f).Within(0.01f), trigger.name);
        }
    }

    [Test]
    public void AllScentHintsAreInteractableAndMountedIntoTheNorthWall()
    {
        BoxCollider2D northWall = Find("Wall_North")
            .GetComponent<BoxCollider2D>();
        var notes = new[] {
            Find("Level3-1_ReactantProductSort").transform
                .Find("ScentHintBoard").gameObject,
            Find("Level3-2_EsterModel").transform
                .Find("ScentHintBoard").gameObject,
            Find("Level3-3_SalicylateBridge").transform
                .Find("ScentHintBoard").gameObject
        };
        for (int index = 0; index < notes.Length; index++)
        {
            BoxCollider2D note = notes[index].GetComponent<BoxCollider2D>();
            Assert.That(note.bounds.min.y,
                Is.GreaterThanOrEqualTo(northWall.bounds.min.y - 0.01f),
                notes[index].name + " must sit inside the wall.");
            Assert.That(note.bounds.max.y,
                Is.LessThanOrEqualTo(northWall.bounds.max.y + 0.01f),
                notes[index].name + " must sit inside the wall.");
            Assert.That(note.isTrigger, Is.False, notes[index].name);
            Assert.That(notes[index].GetComponent<InteractableObject>(),
                Is.Not.Null, notes[index].name);
            SerializedObject hint = new SerializedObject(
                notes[index].GetComponent<InteractableObject>());
            Assert.That(hint.FindProperty("promptText").stringValue,
                Does.Contain("E"), notes[index].name);
            Assert.That(hint.FindProperty("journalEntryId").stringValue,
                Is.Not.Empty, notes[index].name);
            Assert.That(notes[index].transform.Find("Title").position.y,
                Is.EqualTo(notes[index].transform.position.y).Within(0.01f),
                "The hint title belongs on the wall-mounted board.");
            float chamberLeft = Room3LayoutGeometry.EntranceWidth + index * Room3LayoutGeometry.ChamberWidth;
            float chamberWidth = Room3LayoutGeometry.ChamberWidth;
            float leftInset = 7f;
            Assert.That(note.bounds.min.x,
                Is.GreaterThan(chamberLeft + chamberWidth - leftInset),
                notes[index].name);
            Assert.That(note.bounds.max.x,
                Is.LessThan(chamberLeft + chamberWidth - 1.5f), notes[index].name);
        }
    }

    [Test]
    public void CompactChambersKeepPuzzleObjectsClearOfOuterWalls()
    {
        SpriteRenderer floor = Find("Floor").GetComponentInChildren<SpriteRenderer>();
        Assert.That(floor.bounds.size.y, Is.EqualTo(26.5f).Within(0.01f));
        Assert.That(floor.bounds.size.x, Is.EqualTo(Room3LayoutGeometry.ExitX).Within(0.01f));
        BoxCollider2D north = Find("Wall_North").GetComponent<BoxCollider2D>();
        BoxCollider2D south = Find("Wall_South").GetComponent<BoxCollider2D>();
        float chemistTravelY = Find("Room3_ChemistTravelPaths").transform
            .Find("ToTable1/LeaveEntrance").position.y;
        Assert.That(north.bounds.min.y - (chemistTravelY + 0.5f),
            Is.EqualTo(2.5f).Within(0.1f),
            "Keep a compact upper strip for the one-unit chemist body.");
        foreach (int level in new[] { 2, 3 })
        {
            float patrolY = Find($"Route_room3_level{level}").transform
                .Find("Waypoint_1").position.y;
            Assert.That((patrolY - 0.5f) - south.bounds.max.y,
                Is.EqualTo(2.5f).Within(0.1f),
                $"Level {level} needs a compact lower passing strip.");
        }
        Physics2D.SyncTransforms();
        foreach (string chamberName in new[] {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge" })
        {
            Transform chamber = Find(chamberName).transform;
            BoxCollider2D board = chamber.Find("ScentHintBoard")
                .GetComponent<BoxCollider2D>();
            Assert.That(board.size.x, Is.LessThanOrEqualTo(1.2f), chamberName);
            Assert.That(board.size.y, Is.LessThanOrEqualTo(0.7f), chamberName);
            foreach (BoxCollider2D item in
                chamber.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (!item.gameObject.activeInHierarchy || item.isTrigger ||
                    item == board)
                    continue;
                Assert.That(item.bounds.min.y,
                    Is.GreaterThanOrEqualTo(south.bounds.max.y + 0.5f),
                    $"{chamberName}/{item.name} touches the south wall.");
                Assert.That(item.bounds.max.y,
                    Is.LessThanOrEqualTo(north.bounds.min.y - 0.5f),
                    $"{chamberName}/{item.name} touches the north wall.");
            }
        }
    }

    [Test]
    public void EntranceStartsFirstCreationObjectiveWithoutGeneralBoard()
    {
        Assert.That(Find("GeneralEquationBoard"), Is.Null);
        Assert.That(Find("Entrance").GetComponent<LevelManager>()
            .GetInitialObjective(), Is.EqualTo("Create ethyl ethanoate."));
    }

    [Test]
    public void ObjectivesUseTheBootstrapPanelWithoutRoomHeadings()
    {
        Assert.That(Find("Entrance").GetComponent<LevelManager>()
            .GetInitialObjective(), Is.EqualTo(
                "Create ethyl ethanoate."));
        Assert.That(Find("Level3-1_ReactantProductSort").GetComponent<LevelManager>()
            .GetInitialObjective(), Is.EqualTo(
                "Create ethyl ethanoate."));
        Assert.That(Find("Level3-2_EsterModel").GetComponent<LevelManager>()
            .GetInitialObjective(), Is.EqualTo(
                "Create propyl ethanoate."));
        Assert.That(Find("Level3-3_SalicylateBridge").GetComponent<LevelManager>()
            .GetInitialObjective(), Is.EqualTo(
                "Create methyl salicylate."));
        Assert.That(Find("EntranceSign"), Is.Null);
        Assert.That(Find("Heading"), Is.Null);

        Scene bootstrap = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
        try
        {
            ObjectiveUI[] panels = ArrayFromScene<ObjectiveUI>(bootstrap);
            Assert.That(panels, Has.Length.EqualTo(1));
            TMPro.TMP_Text label = panels[0].GetComponentInChildren<TMPro.TMP_Text>();
            Assert.That(label, Is.Not.Null);
            float width = label.rectTransform.rect.width;
            float height = label.rectTransform.rect.height;
            foreach (LevelManager manager in Components<LevelManager>())
            {
                string line = "Objective: " + manager.GetInitialObjective();
                Assert.That(label.GetPreferredValues(line, width, 0f).y,
                    Is.LessThanOrEqualTo(height + 1f), manager.GetLevelId());
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(bootstrap, true);
        }
    }

    [Test]
    public void FinalChamberHasMentorAndOneSharedSeniorChemistB()
    {
        GameObject mentor = Find("Mentor_Esterification_Final");
        Assert.That(mentor, Is.Not.Null);
        Assert.That(mentor.transform.IsChildOf(
            Find("Level3-3_SalicylateBridge").transform), Is.True);
        NpcInkInteractable npc = mentor.GetComponent<NpcInkInteractable>();
        SerializedObject serialized = new SerializedObject(npc);
        Assert.That(serialized.FindProperty("inkKnot").stringValue,
            Is.EqualTo("mentor_esterification_final"));
        Assert.That(serialized.FindProperty("autoStartLevelId").stringValue,
            Is.EqualTo("room3_level3"));
        Assert.That(serialized.FindProperty("autoStart").boolValue, Is.True);
        Room3ChemistBDirector[] directors =
            Components<Room3ChemistBDirector>();
        Assert.That(directors, Has.Length.EqualTo(1));
        Assert.That(directors[0].transform.parent,
            Is.EqualTo(Find("Room3-Esterification_Chambers").transform));
        Assert.That(Components<EsterCheckTable>(), Has.Length.EqualTo(3));
        Assert.That(Components<NpcInkInteractable>(), Has.Length.EqualTo(2));
    }

    [Test]
    public void ChemistBWelcomesAtEntranceThenUsesTheThreeCheckingTables()
    {
        Transform spawn = Find("PlayerSpawn").transform;
        Assert.That(spawn.position, Is.EqualTo(new Vector3(3f, 0f, 0f)));
        GameObject chemist = Find("Room3_ChemistB");
        Assert.That(chemist, Is.Not.Null);
        Assert.That(chemist.transform.position,
            Is.EqualTo(new Vector3(4.5f, 1.5f, 0f)));
        Assert.That(chemist.GetComponent<BoxCollider2D>().isTrigger,
            Is.False);
        Assert.That(chemist.GetComponent<BoxCollider2D>().size,
            Is.EqualTo(Vector2.one));

        var npc = new SerializedObject(
            chemist.GetComponent<NpcInkInteractable>());
        Assert.That(npc.FindProperty("inkKnot").stringValue,
            Is.EqualTo("senior_chemist_b_room3_arrival"));
        var director = new SerializedObject(
            chemist.GetComponent<Room3ChemistBDirector>());
        Assert.That(director.FindProperty("entranceStand").objectReferenceValue,
            Is.EqualTo(Find("EntranceStandPosition").transform));
        Assert.That(director.FindProperty("welcomeKnot").stringValue,
            Is.EqualTo("senior_chemist_b_room3_arrival"));
        Assert.That(director.FindProperty("welcomeKey").stringValue,
            Is.EqualTo("senior_chemist_b_room3_arrival_once"));
        Assert.That(director.FindProperty("interactionZone").objectReferenceValue,
            Is.EqualTo(chemist.transform.Find("Interaction_Zone").gameObject));
        Physics2D.SyncTransforms();
        BoxCollider2D chemistZone = chemist.transform.Find("Interaction_Zone")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D firstTable = Find("Level3-1_ReactantProductSort")
            .transform.Find("SeniorChemistB_CheckTable")
            .GetComponent<BoxCollider2D>();
        Vector3 tableStand = firstTable.transform.Find("ChemistStandPosition")
            .position;
        Assert.That(chemistZone.transform.position.y -
            chemist.transform.position.y, Is.GreaterThan(0f),
            "B's talk zone should remain above the sample table after arrival.");
        float zoneHalfHeight = chemistZone.size.y * 0.5f;
        float tableHalfHeight = firstTable.size.y * 0.5f;
        Assert.That(tableStand.y +
            (chemistZone.transform.position.y - chemist.transform.position.y) -
            zoneHalfHeight,
            Is.GreaterThan(firstTable.transform.position.y + tableHalfHeight),
            "The talk prompt must not intercept the table's sample submission prompt.");

        Transform path = Find("Room3_ChemistTravelPaths").transform;
        Assert.That(path.Find("ToTable1"), Is.Not.Null);
        Assert.That(director.FindProperty("paths").GetArrayElementAtIndex(0)
            .FindPropertyRelative("waypoints").arraySize,
            Is.GreaterThan(1));
        foreach (EsterCheckTable table in Components<EsterCheckTable>())
        {
            var serialized = new SerializedObject(table);
            Assert.That(serialized.FindProperty("director").objectReferenceValue,
                Is.EqualTo(chemist.GetComponent<Room3ChemistBDirector>()));
        }
    }

    [Test]
    public void EveryLevelHasAValidLabmateRouteAndRoomNavigation()
    {
        FellowLabmateRoute2D[] routes =
            Components<FellowLabmateRoute2D>();
        Assert.That(routes, Has.Length.EqualTo(4));
        for (int level = 0; level <= 3; level++)
        {
            string id = $"room3_level{level}";
            int matches = 0;
            foreach (FellowLabmateRoute2D route in routes)
            {
                if (route.Matches("room3", id))
                {
                    matches++;
                    Assert.That(route.Validate(out string error),
                        Is.True, error);
                }
            }

            Assert.That(matches, Is.EqualTo(1), id);
        }

        FellowLabmateNavigationArea2D[] areas =
            Components<FellowLabmateNavigationArea2D>();
        Assert.That(areas, Has.Length.EqualTo(1));
        Assert.That(areas[0].Validate(out string message),
            Is.True, message);
        Assert.That(areas[0].ObstacleMask.value, Is.Not.Zero);
        Assert.That(areas[0].Bounds.Contains(
            Find("PlayerSpawn").transform.position), Is.True);
        Assert.That(areas[0].Bounds.min.y, Is.EqualTo(-20.5f).Within(0.01f));
        Assert.That(areas[0].Bounds.max.y, Is.EqualTo(4f).Within(0.01f));
    }

    [Test]
    public void LabmatePatrolSegmentsHaveFullBodyClearance()
    {
        Physics2D.SyncTransforms();
        for (int level = 0; level <= 3; level++)
        {
            Transform route = Find($"Route_room3_level{level}").transform;
            Vector2 first = route.Find("Waypoint_1").position;
            Vector2 second = route.Find("Waypoint_2").position;
            foreach (float offset in new[] { 0f, -1.3f, 1.3f, -1.5f, 1.5f })
                AssertClearBodySegment(first + Vector2.up * offset,
                    second + Vector2.up * offset,
                    $"Level {level} patrol at y offset {offset}");
            AssertClearBodySegment(first, second,
                $"Level {level} complete four-unit roaming band", null,
                new Vector2(1f, 4f));
        }
    }

    [Test]
    public void LabmateRoamingBoundsAllowPassingAStationaryPlayer()
    {
        for (int level = 0; level <= 3; level++)
        {
            Transform route = Find($"Route_room3_level{level}").transform;
            Bounds roaming = route.Find("RoamingBounds")
                .GetComponent<BoxCollider2D>().bounds;
            float patrolY = route.Find("Waypoint_1").position.y;
            Assert.That(patrolY,
                Is.EqualTo(level == 0 ? -5.5f : -18f).Within(0.01f));
            Assert.That(route.Find("CompanionEntry").position.y,
                Is.EqualTo(patrolY).Within(0.01f));
            Assert.That(route.Find("Waypoint_2").position.y,
                Is.EqualTo(patrolY).Within(0.01f));
            Assert.That(roaming.size.y, Is.GreaterThanOrEqualTo(4f));
            // A one-unit body can move 1.5 units to either side of the
            // patrol line while remaining fully inside the roaming area.
            Assert.That(patrolY - (roaming.min.y + 0.5f),
                Is.GreaterThanOrEqualTo(1.5f), route.name);
            Assert.That((roaming.max.y - 0.5f) - patrolY,
                Is.GreaterThanOrEqualTo(1.5f), route.name);
        }
    }

    [Test]
    public void ActiveChamberTurnaroundsHaveTwoPointThreeUnitsOfSolidClearance()
    {
        Physics2D.SyncTransforms();
        Collider2D[] solids = Components<Collider2D>()
            .Where(item => item.enabled && item.gameObject.activeInHierarchy &&
                !item.isTrigger).ToArray();
        for (int level = 1; level <= 3; level++)
        {
            Transform route = Find($"Route_room3_level{level}").transform;
            foreach (string waypoint in new[] { "Waypoint_1", "Waypoint_2" })
            {
                Vector2 center = route.Find(waypoint).position;
                foreach (Collider2D solid in solids)
                    Assert.That(Vector2.Distance(center, solid.ClosestPoint(center)),
                        Is.GreaterThanOrEqualTo(2.3f - 0.01f),
                        $"{route.name}/{waypoint} is too close to {solid.name}");
            }
        }
    }

    [Test]
    public void EachDoorConnectsToItsLowerCompanionEntryWithFullBodyClearance()
    {
        Physics2D.SyncTransforms();
        Vector2 entranceSpawn = Find("PlayerSpawn").transform.position;
        Vector2 entranceEntry = Find("Route_room3_level0").transform
            .Find("CompanionEntry").position;
        Vector2 entranceCorner = new Vector2(entranceSpawn.x, entranceEntry.y);
        AssertClearBodySegment(entranceSpawn, entranceCorner, "Entrance descending connector");
        AssertClearBodySegment(entranceCorner, entranceEntry, "Entrance lower connector");
        for (int level = 1; level <= 3; level++)
        {
            Transform route = Find($"Route_room3_level{level}").transform;
            Vector2 entry = route.Find("CompanionEntry").position;
            float doorX = level == 1 ? Room3LayoutGeometry.EntranceWidth :
                level == 2 ? Room3LayoutGeometry.FirstGateX : Room3LayoutGeometry.SecondGateX;
            // The incoming gate is open when this chamber becomes active.
            Collider2D incomingGate = level == 1 ? null :
                Find(level == 2 ? "GateToLevel2" : "GateToLevel3")
                    .GetComponent<Collider2D>();
            // Level 1's first acid now occupies the immediate right side
            // of its entrance; its clear descent is on the entrance side.
            Vector2 insideDoor = new Vector2(
                level == 1 ? doorX - 1f : doorX + 1.1f, 0f);
            Vector2 lowerCorner = new Vector2(insideDoor.x, entry.y);
            AssertClearBodySegment(new Vector2(doorX, 0f), insideDoor,
                $"Level {level} incoming doorway", incomingGate);
            AssertClearBodySegment(insideDoor, lowerCorner,
                $"Level {level} descending connector");
            AssertClearBodySegment(lowerCorner, entry,
                $"Level {level} lower connector");
        }
    }

    private void AssertClearBodySegment(Vector2 start, Vector2 end,
        string context, Collider2D openIncomingGate = null, Vector2? bodySize = null)
    {
        Vector2 span = end - start;
        Vector2 size = bodySize ?? Vector2.one;
        foreach (Collider2D collider in Physics2D.OverlapBoxAll(start, size, 0f))
            AssertBodyDoesNotHit(collider, context, openIncomingGate);
        foreach (RaycastHit2D hit in Physics2D.BoxCastAll(start, size,
            0f, span.normalized, span.magnitude))
            AssertBodyDoesNotHit(hit.collider, context, openIncomingGate);
    }

    private void AssertBodyDoesNotHit(Collider2D collider, string context,
        Collider2D openIncomingGate)
    {
        if (collider != null && collider.gameObject.scene == scene &&
            !collider.isTrigger && collider != openIncomingGate)
            Assert.Fail($"{context} intersects {collider.name}.");
    }

    [Test]
    public void PushBoundsCannotMoveTokensIntoLabmatePatrolLane()
    {
        for (int level = 1; level <= 3; level++)
        {
            Transform chamber = Find(level == 1 ?
                "Level3-1_ReactantProductSort" : level == 2 ?
                "Level3-2_EsterModel" : "Level3-3_SalicylateBridge").transform;
            Bounds movement = chamber.Find("PushMovementBounds")
                .GetComponent<BoxCollider2D>().bounds;
            Transform route = Find($"Route_room3_level{level}").transform;
            Bounds roaming = route.Find("RoamingBounds")
                .GetComponent<BoxCollider2D>().bounds;
            Assert.That(movement.min.y, Is.GreaterThan(roaming.max.y + 0.5f),
                $"Level {level} push bounds must clear the roaming " +
                "labmate's full body.");
        }
    }

    [Test]
    public void AllThreeModelsHaveReusableControlsAndCorrectTokenTypes()
    {
        ReactionPuzzleController[] puzzles =
            Components<ReactionPuzzleController>();
        Assert.That(puzzles, Has.Length.EqualTo(3));
        foreach (ReactionPuzzleController puzzle in puzzles)
        {
            Assert.That(puzzle.Definition, Is.Not.Null);
            Assert.That(puzzle.Definition.TryValidate(out string error),
                Is.True, error);
            ReactionPuzzleActionStation[] stations =
                puzzle.transform.parent.GetComponentsInChildren<
                    ReactionPuzzleActionStation>(true);
            Assert.That(stations, Has.Length.EqualTo(2));
            Assert.That(puzzle.Definition.mode,
                Is.EqualTo(ReactionPuzzleMode.PushToCombine));
            int expectedPushed = puzzle.Definition.levelId ==
                "room3_level1" ? 3 : puzzle.Definition.levelId ==
                "room3_level2" ? 4 : 5;
            Assert.That(puzzle.transform.parent.GetComponentsInChildren<
                ReactionPushToken>(true), Has.Length.EqualTo(expectedPushed));
            Assert.That(puzzle.transform.parent.GetComponentsInChildren<
                ReactionComponentToken>(true), Is.Empty);
            Assert.That(puzzle.transform.parent.GetComponentsInChildren<
                ReactionSlot>(true), Is.Empty);
            ReactionCombinationZone zone = puzzle.transform.parent
                .GetComponentInChildren<ReactionCombinationZone>(true);
            Assert.That(zone, Is.Not.Null);
            Assert.That(new SerializedObject(zone)
                .FindProperty("puzzleDefinition")
                .objectReferenceValue, Is.SameAs(puzzle.Definition));
            Assert.That(puzzle.transform.parent.GetComponentInChildren<
                ReactionTransformationPresenter>(true), Is.Not.Null);
            Assert.That(puzzle.transform.parent.GetComponentInChildren<
                EsterCheckTable>(true), Is.Not.Null);
        }

        GameObject preview = Find("ReactionSetupSafetyPreview");
        Assert.That(preview, Is.Null);
        Assert.That(Find("Push_ethanoic_anhydride"), Is.Null);
        Assert.That(Find("Card_aspirin"), Is.Null);
    }

    [Test]
    public void SpawnIsClearAndPushablesStayWithinSolidChambers()
    {
        Physics2D.SyncTransforms();
        Vector2 spawn = Find("PlayerSpawn").transform.position;
        foreach (Collider2D overlap in
            Physics2D.OverlapBoxAll(spawn, Vector2.one, 0f))
        {
            if (overlap.gameObject.scene == scene && !overlap.isTrigger)
            {
                Assert.Fail($"Room 3 spawn overlaps {overlap.name}.");
            }
        }

        Assert.That(Find("Wall_North").GetComponent<BoxCollider2D>(),
            Is.Not.Null);
        Assert.That(Find("Wall_South").GetComponent<BoxCollider2D>(),
            Is.Not.Null);
        FellowLabmateNavigationArea2D area =
            Components<FellowLabmateNavigationArea2D>()[0];
        Assert.That(area.ObstacleMask.value & (1 << 3), Is.Not.Zero,
            "Pushed models must obstruct the A* grid until removed.");
        foreach (ReactionPushToken token in Components<ReactionPushToken>())
        {
            Assert.That(token.gameObject.layer, Is.EqualTo(3));
            Assert.That(token.GetComponent<PushableObject>(), Is.Not.Null);
            Assert.That(token.GetComponent<BoxCollider2D>().isTrigger,
                Is.False);
            Assert.That(token.GetComponent<Rigidbody2D>().bodyType,
                Is.EqualTo(RigidbodyType2D.Dynamic));
            SerializedObject push = new SerializedObject(
                token.GetComponent<PushableObject>());
            Assert.That(push.FindProperty("movementBounds")
                .objectReferenceValue, Is.Not.Null);
        }

        BoxCollider2D firstGate = Find("GateToLevel2")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D secondGate = Find("GateToLevel3")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D eastWall = Find("Wall_East_North")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D westWall = Find("Wall_West")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D northWall = Find("Wall_North")
            .GetComponent<BoxCollider2D>();
        BoxCollider2D southWall = Find("Wall_South")
            .GetComponent<BoxCollider2D>();
        AssertPushBounds("Level3-1_ReactantProductSort",
            westWall.bounds.max.x,
            firstGate.bounds.min.x, southWall.bounds.max.y,
            northWall.bounds.min.y);
        AssertPushBounds("Level3-2_EsterModel", firstGate.bounds.max.x,
            secondGate.bounds.min.x, southWall.bounds.max.y,
            northWall.bounds.min.y);
        AssertPushBounds("Level3-3_SalicylateBridge", secondGate.bounds.max.x,
            eastWall.bounds.min.x, southWall.bounds.max.y,
            northWall.bounds.min.y);
    }

    private void AssertPushBounds(string chamberName, float left,
        float right, float bottom, float top)
    {
        Transform chamber = Find(chamberName).transform;
        Bounds bounds = chamber.Find("PushMovementBounds")
            .GetComponent<BoxCollider2D>().bounds;
        Assert.That(bounds.min.x, Is.GreaterThan(left), chamberName);
        Assert.That(bounds.max.x, Is.LessThan(right), chamberName);
        Assert.That(bounds.min.y, Is.GreaterThan(bottom), chamberName);
        Assert.That(bounds.max.y, Is.LessThan(top), chamberName);
        foreach (ReactionPushToken token in
            chamber.GetComponentsInChildren<ReactionPushToken>(true))
        {
            Bounds tokenBody = token.GetComponent<BoxCollider2D>().bounds;
            Assert.That(bounds.Contains(tokenBody.min) &&
                bounds.Contains(tokenBody.max), Is.True,
                token.name + " begins partly outside its push bounds.");
            Assert.That(tokenBody.Intersects(chamber.Find("OutputShelf/Shelf")
                .GetComponent<BoxCollider2D>().bounds), Is.False,
                token.name + " begins inside the output shelf.");
        }
    }

    [Test]
    public void DecorativeBenchesAreRemovedButCheckingTablesRemain()
    {
        foreach (string name in new[]
        {
            "Bench_Entrance", "Bench_Level1",
            "Bench_Level2", "Bench_Final"
        })
            Assert.That(Find(name), Is.Null, name);
        foreach (string name in new[] {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge" })
            Assert.That(Find(name).transform.Find("SeniorChemistB_CheckTable"),
                Is.Not.Null, name);
    }

    [Test]
    public void ProducedTemplatesAndPushInputsHaveSolidBodies()
    {
        foreach (ReactionPushToken token in Components<ReactionPushToken>())
            Assert.That(token.GetComponent<BoxCollider2D>().isTrigger,
                Is.False, token.name);

        foreach (string name in new[] {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge" })
        {
            Transform chamber = Find(name).transform;
            BoxCollider2D shelf = chamber.Find("OutputShelf/Shelf")
                .GetComponent<BoxCollider2D>();
            Assert.That(shelf.isTrigger, Is.False, name + " output shelf");
            Transform output = chamber.Find("OutputShelf/Transformation");
            foreach (string modelName in new[] {
                "EsterSampleTemplate", "WaterOutput" })
            {
                Transform model = output.Find(modelName);
                Assert.That(model.gameObject.activeSelf, Is.False,
                    name + " should reveal products only after Run");
                Assert.That(model.GetComponentsInChildren<BoxCollider2D>(true)
                    .Any(collider => !collider.isTrigger), Is.True,
                    name + " " + modelName);
            }
        }
    }

    [Test]
    public void PlayerSizedPhysicsCastHitsAFirstChamberPushReactant()
    {
        ReactionPushToken token = Find("Level3-1_ReactantProductSort")
            .GetComponentsInChildren<ReactionPushToken>(true)[0];
        Physics2D.SyncTransforms();
        Vector2 origin = (Vector2)token.transform.position +
            Vector2.left * 3f;
        RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, Vector2.one,
            0f, Vector2.right, 3f);
        Assert.That(hits.Any(hit => hit.collider != null &&
            !hit.collider.isTrigger &&
            hit.collider.GetComponentInParent<ReactionPushToken>() == token),
            Is.True, "A player-sized body must be blocked by the reactant.");
    }

    [Test]
    public void AllChambersUseFourByTwoPointFiveReactionTargets()
    {
        foreach (string name in new[] {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge" })
        {
            Transform chamber = Find(name).transform;
            BoxCollider2D target = chamber.Find("ReactionInputZone")
                .GetComponent<BoxCollider2D>();
            Assert.That(target.isTrigger, Is.True, name);
            Assert.That(target.size, Is.EqualTo(new Vector2(4f, 2.5f)), name);
            SpriteRenderer visual = target.transform.Find("ZoneVisual")
                .GetComponent<SpriteRenderer>();
            Assert.That(visual.bounds.size.x, Is.EqualTo(4f).Within(0.01f));
            Assert.That(visual.bounds.size.y, Is.EqualTo(2.5f).Within(0.01f));
            float width = Room3LayoutGeometry.ChamberWidth - 2f;
            Assert.That(chamber.Find("PushMovementBounds")
                .GetComponent<BoxCollider2D>().size,
                Is.EqualTo(new Vector2(width, 12f)));
        }
    }

    [Test]
    public void ShallowChambersKeepCandidateCartsAboveTheAssembly()
    {
        Bounds first = Find("Level3-1_ReactantProductSort").transform
            .Find("PushMovementBounds").GetComponent<BoxCollider2D>().bounds;
        Assert.That(first.size.x, Is.EqualTo(Room3LayoutGeometry.ChamberWidth - 2f).Within(0.01f));
        Assert.That(Find("GateToLevel2").transform.position.x,
            Is.EqualTo(Room3LayoutGeometry.FirstGateX).Within(0.01f));

        foreach (string name in new[] { "Level3-1_ReactantProductSort",
            "Level3-2_EsterModel", "Level3-3_SalicylateBridge" })
        {
            Transform chamber = Find(name).transform;
            Assert.That(chamber.Find("ReactionInputZone").position.y,
                Is.EqualTo(-3f).Within(0.01f), name);
            Transform table = chamber.Find("SeniorChemistB_CheckTable");
            Assert.That(table.position.y,
                Is.EqualTo(-6f).Within(0.01f), name);
            Bounds deskArt = table.Find("SolidTable/Visual")
                .GetComponent<SpriteRenderer>().bounds;
            Assert.That(table.Find("TableLabel").position.y,
                Is.LessThan(deskArt.min.y - 0.15f), name);
            Assert.That(chamber.Find("CatalystMarker"), Is.Null,
                "The assumed catalyst should not look like a movable puzzle tile.");
            foreach (ReactionPushToken input in chamber
                .GetComponentsInChildren<ReactionPushToken>(true))
                Assert.That(input.transform.position.y, Is.EqualTo(2f),
                    input.name);
        }
    }

    [Test]
    public void CandidateCartsClusterBesideTheirSideDocks()
    {
        Assert.That(Find("PlayerSpawn").transform.position.x,
            Is.EqualTo(3f).Within(0.01f));
        Assert.That(Find("EntryTrigger_room3_level1").transform.position.x,
            Is.LessThanOrEqualTo(8f),
            "The arrival strip should leave room for the welcome without a long empty run.");

        foreach (var expected in new[]
        {
            (name: "Level3-1_ReactantProductSort", count: 3),
            (name: "Level3-2_EsterModel", count: 4),
            (name: "Level3-3_SalicylateBridge", count: 5)
        })
        {
            Transform chamber = Find(expected.name).transform;
            ReactionPushToken[] inputs = chamber
                .GetComponentsInChildren<ReactionPushToken>(true)
                .OrderBy(input => input.transform.position.x).ToArray();
            Assert.That(inputs, Has.Length.EqualTo(expected.count), expected.name);
            float center = chamber.Find("StructureAssemblyBench/BenchTitle")
                .position.x;
            float acidDock = chamber.Find("ReactionInputZone/AcidDock").position.x;
            float alcoholDock = chamber.Find("ReactionInputZone/AlcoholDock")
                .position.x;
            ReactionPuzzleDefinition definition = chamber.Find("ReactionModel")
                .GetComponent<ReactionPuzzleController>().Definition;
            string[] acidIds = definition.slots[0].acceptedComponentIds;
            for (int index = 0; index < inputs.Length; index++)
            {
                ReactionPushToken input = inputs[index];
                float x = input.transform.position.x;
                Assert.That(input.transform.position.y, Is.EqualTo(2f));
                if (acidIds.Contains(input.ComponentId))
                {
                    Assert.That(x, Is.LessThan(center), input.name);
                    Assert.That(Mathf.Abs(x - acidDock), Is.LessThanOrEqualTo(4f));
                }
                else
                {
                    Assert.That(x, Is.GreaterThan(center), input.name);
                    Assert.That(Mathf.Abs(x - alcoholDock),
                        Is.LessThanOrEqualTo(5.1f));
                }
                if (index > 0)
                    Assert.That(x - inputs[index - 1].transform.position.x,
                        Is.GreaterThan(3f), input.name);
            }
        }
    }

    [Test]
    public void FirstChamberUsesSideDocksAndShortEastwardHandoff()
    {
        Transform chamber = Find("Level3-1_ReactantProductSort").transform;
        Assert.That(chamber.Find("PushMovementBounds").position.x,
            Is.EqualTo(Room3LayoutGeometry.EntranceWidth + Room3LayoutGeometry.ChamberWidth / 2f).Within(0.01f));
        float center = chamber.Find("StructureAssemblyBench/BenchTitle")
            .position.x;
        Assert.That(chamber.Find("ReactionInputZone/AcidDock").position.x,
            Is.LessThan(center - 8f));
        Assert.That(chamber.Find("ReactionInputZone/AlcoholDock").position.x,
            Is.GreaterThan(center + 8f));
        Transform shelf = chamber.Find("OutputShelf/Shelf");
        Transform table = chamber.Find("SeniorChemistB_CheckTable");
        Assert.That(shelf.position.x, Is.GreaterThan(center));
        Assert.That(Vector2.Distance(shelf.position, table.position),
            Is.LessThan(15.5f));
        Assert.That(Find("GateToLevel2").transform.position.x - table.position.x,
            Is.LessThan(12f));
        Assert.That(chamber.Find("PushMovementBounds").position.y,
            Is.EqualTo(-2f).Within(0.01f));
        Assert.That(shelf.position.y,
            Is.EqualTo(-15.4f).Within(0.01f));
        Assert.That(chamber.Find("RunReactionModel").position.y,
            Is.EqualTo(-10.7f).Within(0.01f));
        Assert.That(chamber.Find("ResetModel").position.y,
            Is.EqualTo(-10.7f).Within(0.01f));
        Assert.That(chamber.Find("ReactionInputZone/AcidDock").position.y,
            Is.EqualTo(-3f).Within(0.01f));
        Assert.That(chamber.Find("ScentHintBoard").position.y,
            Is.EqualTo(5f).Within(0.01f),
            "The scent note must remain attached to the north wall.");
        Transform roaming = Find("Route_room3_level1").transform
            .Find("RoamingBounds");
        Assert.That(roaming.position.y, Is.EqualTo(-18f).Within(0.01f));

        Physics2D.SyncTransforms();
        BoxCollider2D firstInput = chamber
            .GetComponentsInChildren<ReactionPushToken>(true)
            .OrderBy(token => token.transform.position.x).First()
            .GetComponent<BoxCollider2D>();
        Assert.That(firstInput.bounds.Intersects(Find("Room3_ChemistB")
            .GetComponent<BoxCollider2D>().bounds), Is.False,
            "The leftmost input must not overlap Chemist B at the entrance.");
        Assert.That(Find("Room3_ChemistTravelPaths").transform
            .Find("ToTable1/LeaveEntrance").position.x,
            Is.EqualTo(4.5f).Within(0.01f),
            "Chemist B should walk above the shifted input before crossing.");
        Assert.That(Find("Room3_ChemistTravelPaths").transform
            .Find("ToTable1/LeaveEntrance").position.y,
            Is.EqualTo(1.5f).Within(0.01f));
    }

    [Test]
    public void EveryChamberHasDocksAssemblyBenchAndStructuralOutputLabels()
    {
        foreach (string name in new[] {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge" })
        {
            Transform chamber = Find(name).transform;
            Transform zone = chamber.Find("ReactionInputZone");
            Assert.That(zone, Is.Not.Null, name);
            foreach (string dockName in new[] { "AcidDock", "AlcoholDock" })
            {
                Transform dock = zone.Find(dockName);
                Assert.That(dock, Is.Not.Null, name + " " + dockName);
                Assert.That(dock.GetComponent<BoxCollider2D>().isTrigger,
                    Is.True, dockName);
                Assert.That(dock.GetComponent<ReactionInputDock2D>(),
                    Is.Not.Null, dockName);
            }
            Assert.That(chamber.Find("CatalystMarker"), Is.Null, name);
            Transform run = chamber.Find("RunReactionModel");
            Assert.That(run, Is.Not.Null, name);
            Assert.That(run.Find("HeaterStateLabel"), Is.Null, name);
            Assert.That(run.Find("ActionLabel").GetComponent<TMP_Text>().text,
                Is.EqualTo("RUN MODEL"), name);
            Transform bench = chamber.Find("StructureAssemblyBench");
            Assert.That(bench, Is.Not.Null, name);
            Assert.That(bench.Find("SplitAcid"), Is.Null,
                "Docking either whole molecule now reveals its parts automatically.");
            Assert.That(bench.Find("SplitAlcohol"), Is.Null,
                "Docking either whole molecule now reveals its parts automatically.");
            Assert.That(bench.GetComponentsInChildren<ReactionStructureWorldControl2D>(true)
                .Count(control => control.Kind == ReactionStructureControlKind.Piece),
                Is.EqualTo(7), name);
            Assert.That(bench.GetComponentsInChildren<ReactionStructureWorldControl2D>(true)
                .Count(control => control.Kind == ReactionStructureControlKind.Socket),
                Is.EqualTo(name == "Level3-3_SalicylateBridge" ? 7 : 6), name);
            Transform output = chamber.Find("OutputShelf/Transformation");
            foreach (string labelName in new[] { "AcidFragmentLabel",
                "AlcoholFragmentLabel", "RetainedGroupLabel" })
                Assert.That(output.Find(labelName), Is.Not.Null,
                    name + " " + labelName);
        }
    }

    [Test]
    public void RoomThreeGatesAreConfiguredToDisappearOnUnlock()
    {
        foreach (string gateName in new[] { "GateToLevel2", "GateToLevel3" })
        {
            var gate = new SerializedObject(Find(gateName)
                .GetComponent<LevelGate>());
            SerializedProperty hide = gate.FindProperty("hideWhenUnlocked");
            Assert.That(hide, Is.Not.Null, gateName);
            Assert.That(hide.boolValue, Is.True, gateName);
        }
    }

    private static void AssertInteractiveSolid(GameObject item)
    {
        BoxCollider2D interaction = item.GetComponent<BoxCollider2D>();
        Assert.That(interaction, Is.Not.Null, item.name);
        Assert.That(interaction.isTrigger, Is.True, item.name);
        Assert.That(item.GetComponentsInChildren<BoxCollider2D>(true)
            .Any(collider => !collider.isTrigger), Is.True,
            item.name + " needs a solid physical body");
    }

    [Test]
    public void PlaceholdersHaveSpritesAndWorldTextFonts()
    {
        SpriteRenderer[] sprites = Components<SpriteRenderer>();
        Assert.That(sprites.Length, Is.GreaterThan(20));
        Sprite reference = sprites[0].sprite;
        Sprite assemblyBench = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/EsterQuest/Resources/InteractiveTables/AssemblyBench.png");
        Assert.That(assemblyBench, Is.Not.Null);
        foreach (SpriteRenderer sprite in sprites)
        {
            Assert.That(sprite.sprite, Is.Not.Null, sprite.name);
            bool stationArt = sprite.GetComponentInParent<ReactionPushToken>(true) != null ||
                sprite.GetComponentInParent<ReactionInputDock2D>(true) != null ||
                sprite.GetComponentInParent<ReactionPuzzleActionStation>(true) != null ||
                sprite.GetComponentInParent<FurnitureOccluder2D>(true) != null ||
                sprite.GetComponentInParent<ReactionTransformationPresenter>(true) != null;
            if (sprite.enabled && sprite.transform.parent?.name == "ScentHintBoard")
                Assert.That(sprite.sprite, Is.SameAs(RoomHintCatalog.Load().WallBoard), sprite.name);
            else if (sprite.name == "AssemblyTabletop" &&
                sprite.GetComponentInParent<ReactionStructureBench2D>(true) != null)
            {
                Assert.That(sprite.enabled, Is.True, sprite.name);
                Assert.That(sprite.sprite, Is.SameAs(assemblyBench), sprite.name);
            }
            else if (sprite.name.StartsWith("Tile_", System.StringComparison.Ordinal) &&
                sprite.GetComponentInParent<ReactionStructureDiagram2D>(true) != null)
                Assert.That(sprite.sprite.name, Does.Match("^hexagons_[0-2]$"), sprite.name);
            else if (sprite.enabled && sprite.GetComponentInParent<NpcSpriteAnimator2D>() == null &&
                sprite.transform.parent?.name != "RoomSurfaceArt" &&
                sprite.transform.root.name != "RoomDecor" &&
                sprite.name != "WoodDoorArt" && !stationArt)
                Assert.That(sprite.sprite, Is.SameAs(reference), sprite.name);
            Assert.That(sprite.sharedMaterial, Is.Not.Null);
        }

        TMP_Text[] labels = Components<TMP_Text>();
        Assert.That(labels.Length, Is.GreaterThan(20));
        foreach (TMP_Text label in labels)
        {
            Assert.That(label.font, Is.Not.Null, label.name);
            bool compactMarker = label.transform.parent != null &&
                label.transform.parent.name.StartsWith("Socket_");
            float minimum = compactMarker ? 0.7f :
                label.transform.parent != null &&
                label.transform.parent.name == "ScentHintBoard" ? 1.2f : 2f;
            Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(minimum),
                label.name + " is too small for the Bootstrap camera.");
        }
    }

    private void AssertGate(string name, string requiredLevel)
    {
        GameObject gateObject = Find(name);
        Assert.That(gateObject, Is.Not.Null);
        LevelGate gate = gateObject.GetComponent<LevelGate>();
        Assert.That(gate, Is.Not.Null);
        SerializedObject serialized = new SerializedObject(gate);
        Assert.That(serialized.FindProperty("requiredLevelId").stringValue,
            Is.EqualTo(requiredLevel));
        Assert.That(serialized.FindProperty("doorCollider").objectReferenceValue,
            Is.Not.Null);
    }

    private T[] Components<T>() where T : Component
    {
        var list = new List<T>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            list.AddRange(root.GetComponentsInChildren<T>(true));
        }

        return list.ToArray();
    }

    private static T[] ArrayFromScene<T>(Scene source) where T : Component
    {
        var list = new List<T>();
        foreach (GameObject root in source.GetRootGameObjects())
            list.AddRange(root.GetComponentsInChildren<T>(true));
        return list.ToArray();
    }

    private GameObject Find(string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform item in
                root.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == name)
                {
                    return item.gameObject;
                }
            }
        }

        return null;
    }
}
