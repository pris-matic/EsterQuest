using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class PuzzleSampleCarryPlayModeTests
{
    [UnityTest]
    public IEnumerator HubDockLightsUpOnlyForTheHydroxylCart()
    {
        yield return new EnterPlayMode();
        yield return CheckHubDock();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckHubDock()
    {
        yield return EnterRoom("IntroductionHub");

        var target = InRoom<PuzzleTargetZone>().Single(zone => zone.TargetId == "alcohol_analyzer");
        var dock = target.transform.parent.Find("AnalyzerVisual")?.GetComponent<SpriteRenderer>();
        Assert.That(dock?.sprite?.name, Is.EqualTo("room1HydroxylDock_idle"),
            "The empty dock should show its idle artwork.");
        Assert.That(dock.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
        Assert.That(dock.color, Is.EqualTo(Color.white));

        PushableObject decoy = InRoom<PushableObject>().Single(cart => cart.name == "SampleCrate_Alkane");
        PushableObject rejected = null;
        target.OnWrongObjectEntered += (_, cart) => rejected = cart;
        Rigidbody2D wrongBody = decoy.GetComponent<Rigidbody2D>();
        Vector2 originalPosition = wrongBody.position;
        wrongBody.position = target.transform.position;
        Physics2D.SyncTransforms();
        yield return WaitFor(() => rejected == decoy, "The alkane cart should reach the rejection trigger.");
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room1_level1"), Is.False);
        Assert.That(dock.sprite.name, Is.EqualTo("room1HydroxylDock_idle"));
        wrongBody.position = originalPosition;
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();

        PushableObject correct = InRoom<PushableObject>().Single(cart => cart.name == target.RequiredObjectId);
        var board = correct.transform.Find("MolecularBoardVisual").GetComponent<SpriteRenderer>();
        float cartWidth = board.bounds.size.x;
        Assert.That(dock.bounds.size.x / cartWidth, Is.InRange(1.05f, 1.25f),
            "The dock should sit just wider than the cart.");
        Bounds triggerBounds = target.GetComponent<BoxCollider2D>().bounds;
        Assert.That(dock.bounds.Contains(triggerBounds.min) && dock.bounds.Contains(triggerBounds.max),
            Is.True, "The trigger should be within the painted dock.");
        Assert.That(dock.sortingOrder, Is.LessThan(board.sortingOrder));
        Rigidbody2D correctBody = correct.GetComponent<Rigidbody2D>();
        var wheelCenter = new Vector2(board.bounds.center.x,
            board.bounds.min.y + board.bounds.size.y * 0.12f);
        Vector2 centered = (Vector2)triggerBounds.center -
            (wheelCenter - correctBody.position);
        correctBody.position = centered + Vector2.left * 0.33f;
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room1_level1"),
            Is.False, "An overlapping cart must remain idle off center.");
        correctBody.position = centered;
        Physics2D.SyncTransforms();
        yield return WaitFor(() => LevelProgressionManager.Instance.IsLevelCleared("room1_level1"),
            "The hydroxyl cart should clear Room 1 through the dock trigger.");
        Assert.That(dock.sprite.name, Is.EqualTo("room1HydroxylDock_accepted"));
        Assert.That(dock.color, Is.EqualTo(Color.white));
    }

    [UnityTest]
    public IEnumerator HallDemoAnalyzerInspectionShowsBothPortraitsAndKeepsThePuzzleState()
    {
        yield return new EnterPlayMode();
        yield return CheckHallDemoAnalyzer();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckHallDemoAnalyzer()
    {
        yield return EnterRoom("FunctionalGroupHall");
        var ink = InkDialogueController.Instance;
        yield return WaitFor(() => ink.HasPlayedAutomaticDialogue("senior_chemist_a_room2_arrival_once"), "Chemist A's welcome");
        CloseDialogue();

        var demo = InRoom<InteractableObject>().Single(item => item.name == "EntryDemonstrationAnalyzer");
        var player = Object.FindAnyObjectByType<PlayerController>();
        PlacePlayer(player, demo.transform.position + new Vector3(-1.83f, -1.2f));
        var interactor = player.GetComponentInChildren<PlayerInteractor2D>();
        var focused = typeof(PlayerInteractor2D).GetField("currentInteractable", BindingFlags.Instance | BindingFlags.NonPublic);
        yield return WaitFor(() => focused.GetValue(interactor) is InteractableObject current && current == demo,
            "The analyzer takes focus from the aisle");

        var progress = LevelProgressionManager.Instance;
        string level = progress.State.currentLevelId;
        bool cleared = progress.IsLevelCleared("room2_level1");
        var ui = DialogueBoxUI.Instance.transform;
        var line = ui.Find("DialogueBox/DialogueViewport/DialogueText").GetComponent<TMP_Text>();
        var portrait = ui.Find("PortraitBox/PortraitInterior/PortraitArtwork").GetComponent<Image>();

        // Call the same interaction handler used by E after physics selects the target.
        typeof(PlayerInteractor2D).GetMethod("TryInteract", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(interactor, null);
        Assert.That(line.text, Does.Contain("<b>Player</b>"));
        Assert.That(portrait.sprite.name, Does.StartWith("mc"));
        ink.AdvanceDialogue();
        Assert.That(line.text, Does.Contain("<b>Fellow Labmate</b>"));
        Assert.That(portrait.sprite.name, Does.StartWith("labmate"));
        ink.AdvanceDialogue();
        Assert.That(line.text, Does.Contain("<b>Player</b>"));
        ink.AdvanceDialogue();
        Assert.That(ink.LastDialogueCompletedNaturally, Is.True);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(progress.State.currentLevelId, Is.EqualTo(level));
        Assert.That(progress.IsLevelCleared("room2_level1"), Is.EqualTo(cleared));
    }

    [UnityTest]
    public IEnumerator RoomTwoLiftsTheWhitePaperAndLetsTheAnalyzerTakeIt()
    {
        yield return new EnterPlayMode();
        yield return CheckRoomTwoCarry();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckRoomTwoCarry()
    {
        yield return EnterRoom("FunctionalGroupHall");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var decoy = InRoom<MoleculeSample>().Single(sample => sample.name == "Sample_Propanone_Decoy");
        var paper = Paper(decoy);
        yield return PickUp(player, decoy, paper);
        var shelfLabel = decoy.transform.Find("Room2PickupArt/SampleName").GetComponent<TMP_Text>();
        Assert.That(shelfLabel.enabled, Is.False, "The tabletop label leaves with the paper.");
        yield return TurnThroughFourDirections(player, 90f, 180f, -90f);

        var analyzer = InRoom<GenericSampleAnalyzer>().Single(item => item.name == "AnalyzerTable");
        PlacePlayer(player, analyzer.transform.position + Vector3.down * 1.25f);
        analyzer.Interact(null);
        yield return null;
        AssertReleased(player);
        Assert.That(paper.enabled, Is.True, "The white paper is available for another attempt.");
        Assert.That(shelfLabel.enabled, Is.False,
            "Returning the white sample does not bring back the floor caption.");
        Assert.That(analyzer.transform.Find("Room2AnalyzerArt/Content")
            .GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("functionGroupsAsset_11"));
        CloseDialogue();

        var slot = InRoom<SampleSubmissionSlot>().Single(item => item.name == "AreneSubmissionTable");
        var formulaPaper = InRoom<MoleculeSample>().Single(sample => sample.SampleId == "cyclohexane");
        TMP_Text formula = formulaPaper.transform.Find("Room2PickupArt/Formula").GetComponent<TMP_Text>();
        yield return PickUp(player, formulaPaper, Paper(formulaPaper));
        Assert.That(HeldItem(player).GetComponentInChildren<TMP_Text>().text, Is.EqualTo(formula.text));
        Assert.That(formula.enabled, Is.False, "The separate formula follows the paper.");
        PlacePlayer(player, slot.transform.position + Vector3.down * 1.25f);
        slot.Interact(null);
        yield return null;
        AssertReleased(player);
        Assert.That(formula.enabled, Is.True);
        Assert.That(slot.SubmittedSample, Is.SameAs(formulaPaper));
    }

    [UnityTest]
    public IEnumerator RoomThreeLiftsMiniatureJarsAndReleasesThemOnResetAndHandoff()
    {
        yield return new EnterPlayMode();
        yield return CheckRoomThreeCarry();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckRoomThreeCarry()
    {
        yield return EnterRoom("EsterificationChambers");
        var director = Object.FindAnyObjectByType<Room3ChemistBDirector>();
        Assert.That(director, Is.Not.Null);
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.ActiveNpc?.name == "Room3_ChemistB",
            "Chemist B's arrival dialogue");
        CloseDialogue();

        var player = Object.FindAnyObjectByType<PlayerController>();
        var puzzle = InRoom<ReactionPuzzleController>().Single(item => item.Definition.levelId == "room3_level1");
        PlacePlayer(player, puzzle.StructureBench.transform.position + Vector3.down * 3f);
        float oldTimeScale = Time.timeScale;
        Time.timeScale = 4f;
        try { yield return WaitFor(() => director.IsAtTable(0), "Chemist B reaches the first table"); }
        finally { Time.timeScale = oldTimeScale; }

        yield return MakeEster(puzzle, puzzle.Definition.TargetRecipe);
        var water = puzzle.transform.parent.GetComponentsInChildren<ProducedEsterSample>()
            .Single(sample => sample.Role == ProducedOutputRole.Byproduct);
        var waterJar = water.transform.Find("Box").GetComponent<SpriteRenderer>();
        yield return PickUp(player, water, waterJar, "newjars_9");
        Assert.That(HeldItem(player).sprite.name, Is.EqualTo("JARS_36"));
        puzzle.ResetAttempt();
        yield return null;
        AssertReleased(player);

        yield return MakeEster(puzzle, puzzle.Definition.TargetRecipe);
        var ester = puzzle.ProducedSample;
        var esterJar = ester.transform.Find("Box").GetComponent<SpriteRenderer>();
        yield return PickUp(player, ester, esterJar, "newjars_4");
        Assert.That(HeldItem(player).sprite.name, Is.EqualTo("JARS_38"));
        yield return TurnThroughFourDirections(player, -12f, 6f, 12f);

        var table = puzzle.transform.parent.GetComponentInChildren<EsterCheckTable>();
        PlacePlayer(player, table.transform.position + Vector3.down * 1.25f);
        table.Interact(null);
        yield return null;
        AssertReleased(player);
        Assert.That(table.LastResult.IsAccepted, Is.True);
        Assert.That(ester.transform.position, Is.EqualTo(table.transform.Find("SampleSnapPoint").position));
        Assert.That(esterJar.enabled, Is.True);
    }

    [UnityTest]
    public IEnumerator RoomThreePropylPropanoateInspectionUsesTheCorrectJarsSprite()
    {
        yield return new EnterPlayMode();
        yield return EnterRoom("EsterificationChambers");
        CloseDialogue();
        ReactionPuzzleController puzzle = InRoom<ReactionPuzzleController>()
            .Single(item => item.Definition.levelId == "room3_level2");
        ReactionTransformationDefinition recipe = puzzle.Definition.transformations
            .Single(item => item.productComponentIds[0] == "propyl_propanoate");
        yield return MakeEster(puzzle, recipe);
        CloseDialogue();

        ProducedEsterSample ester = puzzle.ProducedSample;
        ester.Interact(null);
        var artwork = DialogueBoxUI.Instance.transform.Find("InspectionArtwork").GetComponent<Image>();
        Assert.That(artwork.sprite.name, Is.EqualTo("JARS_5"));
        Assert.That(artwork.sprite.rect.size, Is.EqualTo(new Vector2(64f, 92f)));
        Assert.That(artwork.GetComponentsInChildren<TMP_Text>(), Is.Empty);
        CloseDialogue();
        ProducedEsterSample water = puzzle.transform.parent.GetComponentsInChildren<ProducedEsterSample>()
            .Single(sample => sample.Role == ProducedOutputRole.Byproduct);
        water.Interact(null);
        Assert.That(artwork.isActiveAndEnabled, Is.True);
        Assert.That(artwork.sprite.name, Is.EqualTo("newjars_9"));
        CloseDialogue();
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator PickUp(PlayerController player, InteractableObject item, SpriteRenderer source,
        string expectedCloseUp = null)
    {
        PlacePlayer(player, source.transform.position + new Vector3(0.75f, -0.85f));
        Face(player, Vector2.down);
        Vector3 origin = source.transform.position;
        float oldDelta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            item.Interact(null);
            yield return null;
            Assert.That(HeldItem(player), Is.Not.Null, "Picking up the sample creates a lifted item.");
            Assert.That(HeldItem(player).sprite, Is.SameAs(source.sprite));
            Assert.That(source.enabled, Is.False, "The piece left its surface when picked up.");
            Assert.That(Vector2.Distance(HeldItem(player).transform.position, origin), Is.LessThan(0.24f),
                "The lift starts at the original paper or jar.");
            for (int frame = 0; frame < 24; frame++) yield return null;
        }
        finally { Time.captureDeltaTime = oldDelta; }

        float gripDepth = PlayerArt(player).bounds.max.y - HeldItem(player).bounds.min.y;
        Assert.That(gripDepth, Is.InRange(0.25f, 0.54f),
            "The lifted item reaches the raised hands without hovering above the head.");
        Assert.That(PlayerArt(player).sprite.name, Is.EqualTo("mcCarrySprite_0"));
        if (expectedCloseUp != null)
        {
            var closeUp = DialogueBoxUI.Instance.transform.Find("InspectionArtwork").GetComponent<Image>();
            Assert.That(closeUp.isActiveAndEnabled, Is.True);
            Assert.That(closeUp.sprite.name, Is.EqualTo(expectedCloseUp));
        }
        CloseDialogue();
    }

    private static IEnumerator TurnThroughFourDirections(PlayerController player, float right, float up, float left)
    {
        foreach (var (direction, angle, frame) in new[] {
            (Vector2.right, right, "mcCarrySprite_3"), (Vector2.up, up, "mcCarrySprite_9"),
            (Vector2.left, left, "mcCarrySprite_6"), (Vector2.down, 0f, "mcCarrySprite_0") })
        {
            PlacePlayer(player, player.transform.position + (Vector3)direction * 0.2f);
            Face(player, direction);
            yield return null;
            Assert.That(PlayerArt(player).sprite.name, Is.EqualTo(frame));
            Assert.That(Mathf.DeltaAngle(HeldItem(player).transform.eulerAngles.z, angle),
                Is.EqualTo(0f).Within(0.1f));
            Assert.That(Vector2.Distance(HeldItem(player).transform.position, player.transform.position),
                Is.LessThan(2f), "The carried sample follows the player when turning and moving.");
        }
    }

    private static IEnumerator MakeEster(
        ReactionPuzzleController puzzle, ReactionTransformationDefinition recipe)
    {
        var room = puzzle.transform.parent;
        var carts = room.GetComponentsInChildren<ReactionPushToken>();
        var zone = room.GetComponentInChildren<ReactionCombinationZone>();
        zone.SetDockOccupant("acid", carts.Single(cart => cart.ComponentId == recipe.reactantComponentIds[0]), true);
        zone.SetDockOccupant("alcohol", carts.Single(cart => cart.ComponentId == recipe.reactantComponentIds[1]), true);
        yield return null;
        var model = puzzle.StructureBench.Model;
        ReactionStructureAssemblyTests.PlaceAllCorrectly(model);
        ReactionEvaluationResult run = puzzle.RunModel();
        Assert.That(run.Status, Is.EqualTo(ReactionEvaluationStatus.Produced), run.Message);
    }

    private static IEnumerator EnterRoom(string name)
    {
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "IntroductionHub" &&
            InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"), "Hub startup");
        CloseDialogue();
        if (name == "IntroductionHub") yield break;
        if (name == "EsterificationChambers")
            foreach (string level in new[] { "room1_level1", "room2_level1", "room2_level2", "room2_level3" })
                LevelProgressionManager.Instance.CompleteLevel(level);
        SceneFlowManager.Instance.TransitionToRoom(name);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == name &&
            !SceneFlowManager.Instance.IsTransitioning, name);
        if (name == "FunctionalGroupHall") CloseDialogue();
    }

    private static IEnumerator WaitFor(Func<bool> condition, string label)
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(condition(), Is.True, label);
    }

    private static T[] InRoom<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>()).ToArray();

    private static void CloseDialogue()
    {
        if (InkDialogueController.Instance != null && InkDialogueController.Instance.IsDialogueActive)
            InkDialogueController.Instance.EndDialogue();
        if (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen)
            DialogueBoxUI.Instance.HideDialogue();
    }

    private static void AssertReleased(PlayerController player)
    {
        Assert.That(PuzzleSelectionManager.Instance.HasSelection(), Is.False);
        Assert.That(HeldItem(player).enabled, Is.False);
        Assert.That(PlayerArt(player).sprite.name, Does.StartWith("mcWalkingSprite_"));
    }

    private static SpriteRenderer HeldItem(PlayerController player) =>
        player.transform.Find("HeldPuzzleSample")?.GetComponent<SpriteRenderer>();

    private static SpriteRenderer PlayerArt(PlayerController player) =>
        player.transform.Find("PlayerVisual").GetComponent<SpriteRenderer>();

    private static SpriteRenderer Paper(MoleculeSample sample) => sample.transform
        .Find("Room2PickupArt/WhiteFormulaPlaque").GetComponent<SpriteRenderer>();

    private static void Face(PlayerController player, Vector2 direction) => typeof(PlayerController)
        .GetField("facingDirection", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, direction);

    private static void PlacePlayer(PlayerController player, Vector3 position)
    {
        player.transform.position = position;
        player.GetComponent<Rigidbody2D>().position = position;
        Physics2D.SyncTransforms();
    }
}
