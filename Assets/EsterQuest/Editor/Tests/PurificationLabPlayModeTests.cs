using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PurificationLabPlayModeTests
{
    [UnityTest]
    public IEnumerator WrongAspirinRouteShowsItsObservedResultWithoutMovingThePlayer()
    {
        yield return new EnterPlayMode();
        yield return VerifyWrongAspirinRouteInPlayMode();
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MissingCrudeVialKeepsFirstBenchGated()
    {
        yield return new EnterPlayMode();
        yield return VerifyMissingCrudeVialInPlayMode();
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FullChainClearsBothBaysAndReachesFinalChamber()
    {
        yield return new EnterPlayMode();
        yield return VerifyFullChainInPlayMode();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyMissingCrudeVialInPlayMode()
    {
        yield return EnterHub();
        SceneFlowManager.Instance.TransitionToRoom("PurificationLab");
        yield return WaitForScene("PurificationLab");
        yield return WaitFor(() => LevelProgressionManager.Instance.State.currentLevelId ==
            "room5_level1", "first bay entry");
        CloseDialogue();
        var bench = GameObject.Find("Room5_Level1").GetComponent<PurificationBenchController2D>();
        var panel = bench.transform.Find("BenchPanel").GetComponent<PurificationBenchPanel2D>();
        Assert.That(bench.CanRun, Is.False);
        Assert.That(bench.GetObjectiveOnEntry(), Does.Contain("crude aspirin vial"));
        panel.Open();
        Connect(panel, PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
        Assert.That(panel.PressSend(), Is.False);
        Assert.That(bench.IsCompleted, Is.False);
        panel.Close();
    }

    private static IEnumerator VerifyFullChainInPlayMode()
    {
        yield return EnterHub();
        SceneFlowManager.Instance.TransitionToRoom("ReactionSetupWing");
        yield return WaitForScene("ReactionSetupWing");
        CloseDialogue();
        // Room4EndToEndPlayModeTests covers obtaining the vial from the actual
        // output shelf; this test starts at that handoff state.
        LevelProgressionManager.Instance.SetRoom4CrudeState(Room4CrudeState.Carried);
        SceneFlowManager.Instance.TransitionToRoom("PurificationLab");
        yield return WaitForScene("PurificationLab");
        yield return WaitFor(() => LevelProgressionManager.Instance.State.room4CrudeState ==
            Room4CrudeState.Delivered, "vial receipt");
        yield return WaitFor(() => InkDialogueController.Instance.HasPlayedAutomaticDialogue(
            "senior_chemist_d_room5_arrival_once"), "first Chemist D introduction");
        CloseDialogue();

        var first = GameObject.Find("Room5_Level1").GetComponent<PurificationBenchController2D>();
        var firstPanel = first.transform.Find("BenchPanel").GetComponent<PurificationBenchPanel2D>();
        var divider = GameObject.Find("GateToLevel2").GetComponent<LevelGate>();
        var finalGate = GameObject.Find("ExitDoorToFinalChamber").GetComponent<LevelGate>();
        Assert.That(first.CanRun, Is.True);
        Assert.That(finalGate.IsUnlocked, Is.False);
        firstPanel.Open();
        AssertReadablePanelText(firstPanel);
        Connect(firstPanel, PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
        Assert.That(firstPanel.PressSend(), Is.True);
        Assert.That(firstPanel.FooterText, Does.Contain("E continue"));
        Assert.That(firstPanel.FooterText.Length, Is.LessThan(40),
            "The 640-pixel footer should not repeat the full step caption.");
        AssertReadableMovingStreamText(firstPanel);
        yield return PlayAllSteps(first, firstPanel, "wrong aspirin route");
        Assert.That(first.LastResult.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
        Assert.That(firstPanel.View, Is.EqualTo(PurificationPanelView.Result));
        firstPanel.InspectResult();
        Assert.That(first.IsCompleted, Is.False);
        firstPanel.Close();
        first.transform.Find("ResetTrial").GetComponent<PurificationResetControl2D>()
            .Interact(null);
        Assert.That(first.RunState, Is.EqualTo(PurificationBenchRunState.Editing));

        firstPanel.Open();
        Connect(firstPanel, PurificationPortId.SourceOut, PurificationPortId.CoolIn);
        Connect(firstPanel, PurificationPortId.CoolOut, PurificationPortId.FilterIn);
        Connect(firstPanel, PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn);
        Assert.That(firstPanel.PressSend(), Is.True);
        yield return PlayAllSteps(first, firstPanel, "aspirin isolation");
        Assert.That(first.LastResult.Outcome, Is.EqualTo(PurificationOutcome.AspirinIsolated));
        Assert.That(first.IsCompleted, Is.False, "Result inspection is required.");
        firstPanel.InspectResult();
        Assert.That(first.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingCollection));
        firstPanel.Close();
        first.transform.Find("ProductCollectionSlot")
            .GetComponent<PurificationProductCollector2D>().Interact(null);
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level1"), Is.True);
        Assert.That(JournalManager.Instance.IsEntryUnlocked("note_room5_aspirin_chain"), Is.True);
        Assert.That(divider.IsUnlocked, Is.True);
        CloseDialogue();

        var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        PlacePlayer(player, new Vector2(20.2f, -10f));
        yield return new WaitForFixedUpdate();
        yield return WaitFor(() => LevelProgressionManager.Instance.State.currentLevelId ==
            "room5_level2", "second bay entry");
        yield return WaitFor(() => InkDialogueController.Instance.HasPlayedAutomaticDialogue(
            "senior_chemist_d_room5_level2_once"), "second Chemist D introduction");
        CloseDialogue();
        yield return WaitFor(() => divider.IsSealedBehind, "divider seal after Chemist D");
        Assert.That(finalGate.IsUnlocked, Is.False);

        var second = GameObject.Find("Room5_Level2").GetComponent<PurificationBenchController2D>();
        var secondPanel = second.transform.Find("BenchPanel").GetComponent<PurificationBenchPanel2D>();
        secondPanel.Open();
        AssertReadablePanelText(secondPanel);
        second.SetWash(1, PurificationWash.Hydroxide);
        second.SetWash(2, PurificationWash.Bicarbonate);
        ConnectFractions(secondPanel);
        Assert.That(secondPanel.PressSend(), Is.True);
        yield return PlayAllSteps(second, secondPanel, "strong-first extraction");
        Assert.That(second.LastResult.Steps.Count, Is.EqualTo(2));
        Assert.That(second.LastResult.Outcome, Is.EqualTo(PurificationOutcome.StrongBaseFirst));
        Assert.That(finalGate.IsUnlocked, Is.False);
        secondPanel.InspectResult();
        Assert.That(secondPanel.OtherMethodsVisible, Is.True);
        secondPanel.Close();
        var chemist = GameObject.Find("SeniorChemistD").GetComponent<NpcInkInteractable>();
        Assert.That(chemist.BeginConversation(), Is.True);
        string dialogue = string.Join(" ", Array.ConvertAll(
            DialogueBoxUI.Instance.GetComponentsInChildren<TMP_Text>(true), text => text.text));
        Assert.That(dialogue.ToLowerInvariant(), Does.Contain("both acidic"));
        CloseDialogue();
        second.transform.Find("ResetTrial").GetComponent<PurificationResetControl2D>()
            .Interact(null);

        secondPanel.Open();
        second.SetWash(1, PurificationWash.Bicarbonate);
        second.SetWash(2, PurificationWash.Hydroxide);
        ConnectFractions(secondPanel);
        Assert.That(secondPanel.PressSend(), Is.True);
        yield return PlayAllSteps(second, secondPanel, "correct extraction");
        Assert.That(second.LastResult.Outcome,
            Is.EqualTo(PurificationOutcome.ThreeFractionsRouted));
        Assert.That(finalGate.IsUnlocked, Is.False, "Inspection is still required.");
        secondPanel.InspectResult();
        Assert.That(second.RunState, Is.EqualTo(PurificationBenchRunState.RecoveryCard));
        Assert.That(finalGate.IsUnlocked, Is.False, "Recovery explanation is still required.");
        second.AcknowledgeRecoveryCard();
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level2"), Is.True);
        Assert.That(JournalManager.Instance.IsEntryUnlocked("note_room5_extraction_fractions"), Is.True);
        Assert.That(finalGate.IsUnlocked, Is.True);
        secondPanel.Close();

        PlacePlayer(player, new Vector2(44.5f, -10f));
        yield return new WaitForFixedUpdate();
        PlacePlayer(player, new Vector2(47.3f, -10f));
        yield return WaitForScene("AspirinApplicationChamber");
        Assert.That(LevelProgressionManager.Instance.State.currentRoomId, Is.EqualTo("room6"));

        SceneFlowManager.Instance.TransitionToRoom("PurificationLab");
        yield return WaitForScene("PurificationLab");
        Assert.That(GameObject.Find("Room5_Level1").GetComponent<PurificationBenchController2D>()
            .IsCompleted, Is.True);
        Assert.That(GameObject.Find("Room5_Level2").GetComponent<PurificationBenchController2D>()
            .IsCompleted, Is.True);
    }

    private static IEnumerator EnterHub()
    {
        if (UnityEngine.Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"),
            "mentor introduction");
        CloseDialogue();
    }

    private static IEnumerator WaitForScene(string name)
    {
        yield return WaitFor(() => SceneManager.GetActiveScene().name == name &&
            SceneFlowManager.Instance != null && !SceneFlowManager.Instance.IsTransitioning,
            name + " transition");
    }

    private static IEnumerator PlayAllSteps(PurificationBenchController2D bench,
        PurificationBenchPanel2D panel, string checkpoint)
    {
        yield return WaitFor(() => {
            if (bench.RunState == PurificationBenchRunState.StepPlayback)
                panel.AdvanceStep();
            return bench.RunState == PurificationBenchRunState.AwaitingInspection;
        }, checkpoint);
    }

    private static void Connect(PurificationBenchPanel2D panel,
        PurificationPortId output, PurificationPortId input)
    {
        Assert.That(panel.Select(output), Is.True, output.ToString());
        Assert.That(panel.Select(input), Is.True, input.ToString() + ": " + panel.FooterText);
    }

    private static void AssertReadablePanelText(PurificationBenchPanel2D panel)
    {
        Transform canvas = panel.transform.Find("BenchCanvas");
        Assert.That(canvas, Is.Not.Null);
        foreach (TextMeshProUGUI label in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            Material fontMaterial = label.fontMaterial;
            Assert.That(fontMaterial, Is.Not.Null, label.name);
            Assert.That(fontMaterial.HasProperty("_FaceColor"), Is.True, label.name);
            Color face = fontMaterial.GetColor("_FaceColor");
            Assert.That(face.grayscale, Is.GreaterThan(0.75f),
                label.name + " has dark glyphs on the dark bench panel.");
        }
    }

    private static void AssertReadableMovingStreamText(PurificationBenchPanel2D panel)
    {
        int count = 0;
        foreach (TextMeshProUGUI label in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (label.name != "StreamName") continue;
            count++;
            Assert.That(label.fontMaterial.GetColor("_FaceColor").grayscale,
                Is.GreaterThan(0.75f), "Animated stream label has dark glyphs.");
        }
        Assert.That(count, Is.GreaterThan(0), "Expected a labeled stream during playback.");
    }

    private static void ConnectFractions(PurificationBenchPanel2D panel)
    {
        Connect(panel, PurificationPortId.Extraction1AqueousOut,
            PurificationPortId.BenzoateJarIn);
        Connect(panel, PurificationPortId.Extraction2AqueousOut,
            PurificationPortId.PhenoxideJarIn);
        Connect(panel, PurificationPortId.Extraction2OrganicOut,
            PurificationPortId.MethylbenzeneJarIn);
    }

    private static void PlacePlayer(PlayerController player, Vector2 location)
    {
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.linearVelocity = Vector2.zero; body.position = location; }
        player.transform.position = location;
        Physics2D.SyncTransforms();
    }

    private static void CloseDialogue()
    {
        InkDialogueController.Instance?.EndDialogue();
        DialogueBoxUI.Instance?.HideDialogue();
    }

    private static IEnumerator VerifyWrongAspirinRouteInPlayMode()
    {
        if (UnityEngine.Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "IntroductionHub");
        yield return WaitFor(() => LevelProgressionManager.Instance != null &&
            SceneFlowManager.Instance != null);
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"),
            "mentor introduction");
        InkDialogueController.Instance?.EndDialogue();
        DialogueBoxUI.Instance?.HideDialogue();
        LevelProgressionManager.Instance.SetRoom4CrudeState(Room4CrudeState.Carried);
        SceneFlowManager.Instance.TransitionToRoom("PurificationLab");
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "PurificationLab" &&
            !SceneFlowManager.Instance.IsTransitioning);
        yield return WaitFor(() => LevelProgressionManager.Instance.State.room4CrudeState ==
            Room4CrudeState.Delivered);
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue(
                "senior_chemist_d_room5_arrival_once"), "Chemist D arrival");
        InkDialogueController.Instance?.EndDialogue();
        DialogueBoxUI.Instance?.HideDialogue();
        yield return WaitFor(() => LevelProgressionManager.Instance.State.currentLevelId ==
            "room5_level1");
        BenchFixture fixture = BeginWrongAspirinRoute();
        yield return WaitFor(() => {
            if (fixture.Bench.RunState == PurificationBenchRunState.StepPlayback)
                fixture.Panel.AdvanceStep();
            return fixture.Bench.RunState == PurificationBenchRunState.AwaitingInspection;
        }, "sample playback");
        Assert.That(fixture.Bench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
        Assert.That(fixture.Bench.LastResult.Streams, Has.Some.Matches<PurificationStream>(
            stream => stream.Destination == PurificationPortId.DirectReceiverIn &&
                      (stream.Components & PurificationComponent.Aspirin) != 0));
        var cause = fixture.Panel.transform.Find("BenchCanvas/ResultView/OutcomeCause")
            .GetComponent<TextMeshProUGUI>();
        Assert.That(cause.text.ToLowerInvariant(), Does.Contain("without isolation"));
        Assert.That(Vector2.Distance(fixture.Player.transform.position, fixture.StartingPosition),
            Is.LessThan(0.05f), "The sample runs through the bench without player escort.");
        Assert.That(fixture.Bench.IsCompleted, Is.False);
    }

    private sealed class BenchFixture
    {
        public PurificationBenchController2D Bench;
        public PurificationBenchPanel2D Panel;
        public PlayerController Player;
        public Vector3 StartingPosition;
    }

    private static BenchFixture BeginWrongAspirinRoute()
    {
        string step = "find bay";
        try
        {
            var first = GameObject.Find("Room5_Level1");
            Assert.That(first, Is.Not.Null);
            step = "get bench component";
            var bench = first.GetComponent<PurificationBenchController2D>();
            step = "get panel component";
            var panel = first.transform.Find("BenchPanel")?.GetComponent<PurificationBenchPanel2D>();
            step = "get player";
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            Assert.That(bench, Is.Not.Null);
            Assert.That(panel, Is.Not.Null);
            Assert.That(player, Is.Not.Null);
            step = "open panel";
            var fixture = new BenchFixture { Bench = bench, Panel = panel, Player = player,
                StartingPosition = player.transform.position };
            panel.Open();
            Assert.That(panel.IsOpen, Is.True);
            step = "connect wrong route";
            Assert.That(panel.Select(PurificationPortId.SourceOut), Is.True);
            Assert.That(panel.Select(PurificationPortId.DirectReceiverIn), Is.True);
            Assert.That(panel.PressSend(), Is.True);
            return fixture;
        }
        catch (Exception error)
        {
            throw new InvalidOperationException("Room 5 PlayMode fixture failed at " + step, error);
        }
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator WaitFor(Func<bool> condition, string checkpoint = "room transition")
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(condition(), Is.True, "Timed out during Room 5 play flow: " + checkpoint);
    }
}
