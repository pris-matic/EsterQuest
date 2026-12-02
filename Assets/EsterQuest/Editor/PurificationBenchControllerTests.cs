using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PurificationBenchFakePresenter : MonoBehaviour, IPurificationSamplePresenter
{
    public int Shown;
    public int Completed;
    public int Resets;
    public void ShowStep(PurificationStep step, Action onShown) { Shown++; onShown?.Invoke(); }
    public void RenderCompleted(PurificationChainResult result) { Completed++; }
    public void ResetView() { Resets++; }
}

public class PurificationBenchControllerTests
{
    GameObject progressObject;
    GameObject benchObject;
    LevelProgressionManager progress;
    PurificationBenchController2D bench;
    PurificationBenchFakePresenter presenter;

    [SetUp]
    public void SetUp()
    {
        progressObject = new GameObject("Room5ProgressionTest");
        progress = progressObject.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(progress, null);
        benchObject = new GameObject("Room5BenchTest");
        presenter = benchObject.AddComponent<PurificationBenchFakePresenter>();
        bench = benchObject.AddComponent<PurificationBenchController2D>();
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(benchObject);
        UnityEngine.Object.DestroyImmediate(progressObject);
    }

    void Configure(PurificationChainStage stage)
    {
        var id = stage == PurificationChainStage.AspirinIsolation ? "room5_level1" : "room5_level2";
        bench.Configure(stage, id, presenter);
        progress.SetCurrentLocation("room5", id);
        Assert.That(bench.IsActiveBay, Is.True,
            $"Active scene {SceneManager.GetActiveScene().handle}, bench scene {bench.gameObject.scene.handle}, " +
            $"manager {LevelProgressionManager.Instance != null}, room {progress.State.currentRoomId}, " +
            $"level {progress.State.currentLevelId}, target {id}");
    }

    void Connect(PurificationPortId output, PurificationPortId input)
    {
        Assert.That(bench.TryConnect(output, input, out var issue), Is.True, issue);
    }

    void CorrectWorkup()
    {
        bench.WorkupChoices.SetPreFilter(WorkupUseChoice.Bypass);
        bench.WorkupChoices.SetWash(WorkupWashChoice.Bicarbonate);
        bench.WorkupChoices.SetOutlet(WorkupOutletChoice.Organic);
        bench.WorkupChoices.SetDrying(WorkupUseChoice.Use);
        bench.WorkupChoices.SetDistillation(WorkupUseChoice.Bypass);
    }

    [Test]
    public void BenchTrialControllerExists()
    {
        Type controller = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            controller = assembly.GetType("PurificationBenchController2D");
            if (controller != null) break;
        }
        Assert.That(controller, Is.Not.Null, "The Room 5 bench trial controller is missing.");
    }

    [Test]
    public void DeliveredCrudeVialIsRequiredAndResetDoesNotConsumeIt()
    {
        Configure(PurificationChainStage.AspirinIsolation);
        Connect(PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
        Assert.That(bench.CanRun, Is.False);
        Assert.That(bench.TrySend(), Is.False);
        Assert.That(bench.FailedAttempts, Is.Zero);
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        Assert.That(bench.CanRun, Is.True);
        bench.ResetTrial();
        Assert.That(progress.State.room4CrudeState, Is.EqualTo(Room4CrudeState.Delivered));
    }

    [Test]
    public void SuccessfulAspirinRunRequiresDToFinishCheckingTheJar()
    {
        Configure(PurificationChainStage.AspirinIsolation);
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        Connect(PurificationPortId.SourceOut, PurificationPortId.CoolIn);
        Connect(PurificationPortId.CoolOut, PurificationPortId.FilterIn);
        Connect(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn);
        Assert.That(bench.TrySend(), Is.True);
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.StepPlayback));
        Assert.That(presenter.Shown, Is.EqualTo(1));
        Assert.That(bench.TrySend(), Is.False);
        Assert.That(bench.AdvanceRunStep(), Is.True);
        Assert.That(presenter.Shown, Is.EqualTo(2));
        Assert.That(bench.AdvanceRunStep(), Is.True);
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingInspection));
        Assert.That(bench.IsCompleted, Is.False);
        Assert.That(bench.TryPickUp(out var sample), Is.True);
        Assert.That(bench.BeginPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.IsCompleted, Is.False);
        Assert.That(bench.FinishPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.IsCompleted, Is.True);
        Assert.That(progress.IsLevelCleared("room5_level1"), Is.True);
    }

    [Test]
    public void WrongRunReportsOutcomeButDoesNotOpenTheDivider()
    {
        Configure(PurificationChainStage.AspirinIsolation);
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        PurificationOutcome observed = PurificationOutcome.AspirinIsolated;
        bench.ResultShown += (outcome, repeat) => observed = outcome;
        Connect(PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
        Assert.That(bench.TrySend(), Is.True);
        Assert.That(bench.AdvanceRunStep(), Is.True);
        Assert.That(observed, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
        Assert.That(bench.FailedAttempts, Is.Zero);
        Assert.That(bench.TryPickUp(out var sample), Is.True);
        Assert.That(bench.BeginPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.FinishPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.FailedAttempts, Is.EqualTo(1));
        Assert.That(progress.IsLevelCleared("room5_level1"), Is.False);
        bench.ResetTrial();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Editing));
    }

    [Test]
    public void IncompleteWorkupNamesFirstMissingLeverWithoutCountingAFailure()
    {
        Configure(PurificationChainStage.Extraction);
        Assert.That(bench.TrySend(), Is.False);
        Assert.That(bench.FailedAttempts, Is.Zero);
        Assert.That(bench.WorkupChoices.FirstMissing,
            Is.EqualTo(PurificationEsterControlId.PreFilter));
    }

    [Test]
    public void WrongWorkupRequiresDCheckAndTracksConsecutiveReason()
    {
        Configure(PurificationChainStage.Extraction);
        CorrectWorkup();
        bench.WorkupChoices.SetWash(WorkupWashChoice.Water);
        PurificationOutcome observed = PurificationOutcome.EsterPurified;
        int repeats = 0;
        bench.ResultShown += (outcome, count) => { observed = outcome; repeats = count; };
        Assert.That(bench.TrySend(), Is.True);
        for (int i = 0; i < 4; i++) Assert.That(bench.AdvanceRunStep(), Is.True);
        Assert.That(observed, Is.EqualTo(PurificationOutcome.EsterResidualAcid));
        Assert.That(repeats, Is.EqualTo(1));
        Assert.That(bench.FailedAttempts, Is.Zero);
        Assert.That(bench.TryPickUp(out var sample), Is.True);
        Assert.That(bench.BeginPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.FinishPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.FailedAttempts, Is.EqualTo(1));
        Assert.That(bench.TrySend(), Is.True);
        for (int i = 0; i < 4; i++) bench.AdvanceRunStep();
        Assert.That(repeats, Is.EqualTo(2));
    }

    [Test]
    public void ResetInvalidatesThePreviousResultJar()
    {
        Configure(PurificationChainStage.Extraction);
        CorrectWorkup();
        Assert.That(bench.TrySend(), Is.True);
        for (int i = 0; i < 4; i++) bench.AdvanceRunStep();
        Assert.That(bench.TryPickUp(out var sample), Is.True);
        bench.ResetTrial();
        Assert.That(sample.IsCurrent, Is.False);
        Assert.That(bench.BeginPresentation(sample.RunVersion), Is.False);
        Assert.That(bench.WorkupChoices.FirstMissing,
            Is.EqualTo(PurificationEsterControlId.PreFilter));
    }

    [Test]
    public void FreshProjectedRouteReplacesOldLinksWhileEditing()
    {
        Configure(PurificationChainStage.AspirinIsolation);
        var first = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        first.TryConnect(PurificationPortId.SourceOut, PurificationPortId.CoolIn, out _);
        var second = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        second.TryConnect(PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn, out _);
        MethodInfo replace = typeof(PurificationBenchController2D).GetMethod("ReplaceEditingRoute");
        Assert.That(replace, Is.Not.Null);
        Assert.That(replace.Invoke(bench, new object[] { first }), Is.EqualTo(true));
        Assert.That(replace.Invoke(bench, new object[] { second }), Is.EqualTo(true));
        Assert.That(bench.Route.Links.Count, Is.EqualTo(1));
        Assert.That(bench.Route.Links[0].Input, Is.EqualTo(PurificationPortId.DirectReceiverIn));
    }

    [Test]
    public void CorrectWorkupNeedsOneJarAndDDialogueEnd()
    {
        Configure(PurificationChainStage.Extraction);
        CorrectWorkup();
        Assert.That(bench.TrySend(), Is.True);
        for (int i = 0; i < 4; i++) bench.AdvanceRunStep();
        Assert.That(bench.IsCompleted, Is.False);
        Assert.That(bench.TryPickUp(out var sample), Is.True);
        Assert.That(bench.BeginPresentation(sample.RunVersion), Is.True);
        Assert.That(progress.IsLevelCleared("room5_level2"), Is.False);
        Assert.That(bench.FinishPresentation(sample.RunVersion), Is.True);
        Assert.That(bench.IsCompleted, Is.True);
        Assert.That(progress.IsLevelCleared("room5_level2"), Is.True);
    }

    [Test]
    public void ClearedBayReentersCompletedAndCannotBeReset()
    {
        Configure(PurificationChainStage.Extraction);
        progress.CompleteLevel("room5_level2");
        bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
        Assert.That(bench.IsCompleted, Is.True);
        Assert.That(bench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.EsterPurified));
        bench.ResetTrial();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Completed));
    }
}
