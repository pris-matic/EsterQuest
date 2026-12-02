using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class PurificationConveyorSendTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private PurificationBenchController2D bench;
    private PurificationConveyorController2D choices;
    private PurificationWorldRoute2D display;
    private PurificationWorldSend2D send;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Conveyor send fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        var bay = new GameObject("Bay");
        bay.transform.SetParent(root.transform);
        var presenter = bay.AddComponent<PurificationBenchFakePresenter>();
        bench = bay.AddComponent<PurificationBenchController2D>();
        bench.Configure(PurificationChainStage.AspirinIsolation, "room5_level1", presenter);
        progress.SetCurrentLocation("room5", "room5_level1");
        display = bay.AddComponent<PurificationWorldRoute2D>();
        var status = new GameObject("Local SEND status").AddComponent<TextMeshPro>();
        status.transform.SetParent(bay.transform);
        display.Configure(bench, null, null, status);
        choices = bay.AddComponent<PurificationConveyorController2D>();
        choices.Configure(bench, display);
        send = new GameObject("SEND").AddComponent<PurificationWorldSend2D>();
        send.transform.SetParent(bay.transform);
        send.Configure(bench, choices, display);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    [Test]
    public void MissingVialNamesRoom4HandoffBeforeSelectors()
    {
        progress.SetRoom4CrudeState(Room4CrudeState.NotProduced);
        send.Interact(null);
        Assert.That(bench.LastResult, Is.Null);
        Assert.That(display.StatusText, Does.Contain("Room 4"));
    }

    [Test]
    public void MissingActiveSelectorNamesItsStation()
    {
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        send.Interact(null);
        Assert.That(display.StatusText, Does.Contain("sample feed"));
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Editing));
    }

    [Test]
    public void CompleteWrongRouteRunsAndDCheckKeepsChoices()
    {
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        choices.Cycle(PurificationConveyorControlId.Feed); // COOL
        choices.Cycle(PurificationConveyorControlId.Feed); // FILTER
        choices.Cycle(PurificationConveyorControlId.Feed); // DIRECT
        send.Interact(null);
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.StepPlayback));
        Assert.That(bench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
        send.Interact(null);
        Assert.That(bench.FailedAttempts, Is.Zero, "A second SEND during playback must not start another run.");
        bench.AdvanceRunStep();
        Assert.That(bench.TryPickUp(out var sample), Is.True);
        Assert.That(bench.BeginPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.FinishPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Editing));
        Assert.That(choices.Choices.Feed, Is.EqualTo(AspirinFeedChoice.Direct));
        Assert.That(bench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
    }

    [Test]
    public void ResetDoesNotConsumeDeliveredVial()
    {
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        choices.Cycle(PurificationConveyorControlId.Feed);
        var reset = new GameObject("RESET").AddComponent<PurificationResetControl2D>();
        reset.transform.SetParent(root.transform);
        reset.Configure(bench, display, choices);
        reset.Interact(null);
        Assert.That(progress.State.room4CrudeState, Is.EqualTo(Room4CrudeState.Delivered));
        Assert.That(choices.Choices.Feed, Is.EqualTo(AspirinFeedChoice.Unset));
        Assert.That(bench.Route.Links.Count, Is.Zero);
    }
}
