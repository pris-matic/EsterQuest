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

    void CorrectExtraction()
    {
        bench.SetWash(1, PurificationWash.Bicarbonate);
        bench.SetWash(2, PurificationWash.Hydroxide);
        Connect(PurificationPortId.Extraction1AqueousOut, PurificationPortId.BenzoateJarIn);
        Connect(PurificationPortId.Extraction2AqueousOut, PurificationPortId.PhenoxideJarIn);
        Connect(PurificationPortId.Extraction2OrganicOut, PurificationPortId.MethylbenzeneJarIn);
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
    public void SuccessfulAspirinRunRequiresViewingAndCollectingTheSolid()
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
        Assert.That(bench.TryCollectAspirin(), Is.False);
        bench.MarkResultInspected();
        Assert.That(bench.TryCollectAspirin(), Is.True);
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
        Assert.That(bench.FailedAttempts, Is.EqualTo(1));
        bench.MarkResultInspected();
        Assert.That(progress.IsLevelCleared("room5_level1"), Is.False);
        bench.ResetTrial();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Editing));
    }

    [Test]
    public void IncompleteExtractionDoesNotCountAsAFailedChemistryRun()
    {
        Configure(PurificationChainStage.Extraction);
        Assert.That(bench.TrySend(), Is.False);
        Assert.That(bench.FailedAttempts, Is.Zero);
        bench.SetSourceMethod(PurificationSourceMethod.Filter);
        Assert.That(bench.Route.SourceMethod, Is.EqualTo(PurificationSourceMethod.Extraction));
    }

    [Test]
    public void WrongExtractionResultUnlocksMethodsAndTracksConsecutiveReason()
    {
        Configure(PurificationChainStage.Extraction);
        CorrectExtraction();
        bench.SetWash(1, PurificationWash.Hydroxide);
        PurificationOutcome observed = PurificationOutcome.ThreeFractionsRouted;
        int repeats = 0;
        bench.ResultShown += (outcome, count) => { observed = outcome; repeats = count; };
        Assert.That(bench.TrySend(), Is.True);
        Assert.That(bench.AdvanceRunStep(), Is.True);
        Assert.That(bench.AdvanceRunStep(), Is.True);
        Assert.That(observed, Is.EqualTo(PurificationOutcome.StrongBaseFirst));
        Assert.That(repeats, Is.EqualTo(1));
        Assert.That(bench.OtherMethodsAvailable, Is.False);
        bench.MarkResultInspected();
        Assert.That(bench.OtherMethodsAvailable, Is.True);
        bench.ResetTrial();
        CorrectExtraction();
        bench.SetWash(1, PurificationWash.Hydroxide);
        Assert.That(bench.TrySend(), Is.True);
        bench.AdvanceRunStep(); bench.AdvanceRunStep();
        Assert.That(repeats, Is.EqualTo(2));
        Assert.That(bench.FailedAttempts, Is.EqualTo(2));
        bench.MarkResultInspected();
        bench.ResetTrial();
        CorrectExtraction();
        bench.SetWash(2, PurificationWash.Bicarbonate);
        Assert.That(bench.TrySend(), Is.True);
        bench.AdvanceRunStep(); bench.AdvanceRunStep();
        Assert.That(observed, Is.EqualTo(PurificationOutcome.WeakBaseTwice));
        Assert.That(repeats, Is.EqualTo(1));
    }

    [Test]
    public void ReturningFromOtherMethodRetainsEditedExtractionChoices()
    {
        Configure(PurificationChainStage.Extraction);
        CorrectExtraction();
        bench.SetWash(1, PurificationWash.Hydroxide);
        Assert.That(bench.TrySend(), Is.True);
        bench.AdvanceRunStep(); bench.AdvanceRunStep(); bench.MarkResultInspected();
        bench.ResetTrial();
        CorrectExtraction();
        bench.SetSourceMethod(PurificationSourceMethod.Filter);
        Assert.That(bench.Route.SourceMethod, Is.EqualTo(PurificationSourceMethod.Filter));
        bench.SetSourceMethod(PurificationSourceMethod.Extraction);
        Assert.That(bench.Route.FirstWash, Is.EqualTo(PurificationWash.Bicarbonate));
        Assert.That(bench.Route.SecondWash, Is.EqualTo(PurificationWash.Hydroxide));
        Assert.That(PurificationRouteValidator.Validate(bench.Route).IsComplete, Is.True);
    }

    [Test]
    public void ThreeFractionsNeedResultInspectionAndRecoveryCardAcknowledgement()
    {
        Configure(PurificationChainStage.Extraction);
        CorrectExtraction();
        Assert.That(bench.TrySend(), Is.True);
        bench.AdvanceRunStep(); bench.AdvanceRunStep();
        Assert.That(bench.IsCompleted, Is.False);
        bench.MarkResultInspected();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.RecoveryCard));
        Assert.That(progress.IsLevelCleared("room5_level2"), Is.False);
        bench.AcknowledgeRecoveryCard();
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
        Assert.That(bench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.ThreeFractionsRouted));
        bench.ResetTrial();
        Assert.That(bench.RunState, Is.EqualTo(PurificationBenchRunState.Completed));
    }
}
