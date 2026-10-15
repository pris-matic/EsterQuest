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
