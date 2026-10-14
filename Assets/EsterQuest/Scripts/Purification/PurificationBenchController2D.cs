using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum PurificationBenchRunState
{
    Editing, StepPlayback, AwaitingInspection, AwaitingCollection, RecoveryCard, Completed
}

public interface IPurificationSamplePresenter
{
    void ShowStep(PurificationStep step, Action onShown);
    void RenderCompleted(PurificationChainResult result);
    void ResetView();
}

public sealed class PurificationBenchController2D : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private PurificationChainStage stage;
    [SerializeField] private string levelId;
    [SerializeField] private MonoBehaviour presenterSource;

    private IPurificationSamplePresenter presenter;
    private int stepIndex;
    private bool stepShown;
    private bool resultInspected;
    private bool completedHere;
    private PurificationOutcome? previousOutcome;

    public event Action<PurificationOutcome, int> ResultShown;
    public PurificationChainRoute Route { get; private set; }
    public PurificationChainResult LastResult { get; private set; }
    public int FailedAttempts { get; private set; }
    public int RepeatedOutcomeCount { get; private set; }
    public bool OtherMethodsAvailable { get; private set; }
    public PurificationBenchRunState RunState { get; private set; }
    public PurificationRouteValidation LastRouteValidation { get; private set; }
    public bool IsActiveBay
    {
        get
        {
            var progress = LevelProgressionManager.Instance;
            return SceneManager.GetActiveScene().handle == gameObject.scene.handle &&
                   progress != null && progress.State.currentRoomId == "room5" &&
                   progress.State.currentLevelId == levelId;
        }
    }
    public bool IsCompleted { get { return completedHere || IsPersistentlyCleared; } }
    public bool CanRun
    {
        get
        {
            return !IsCompleted && (stage != PurificationChainStage.AspirinIsolation ||
                   LevelProgressionManager.Instance?.State.room4CrudeState == Room4CrudeState.Delivered);
        }
    }

    private bool IsPersistentlyCleared => !string.IsNullOrEmpty(levelId) &&
        LevelProgressionManager.Instance?.IsLevelCleared(levelId) == true;

    private void Awake()
    {
        Route = new PurificationChainRoute(stage);
        presenter = presenterSource as IPurificationSamplePresenter;
        RunState = PurificationBenchRunState.Editing;
        SyncClearedBay();
    }

    public void Configure(PurificationChainStage stageValue, string id, MonoBehaviour presenterComponent)
    {
        if (!(presenterComponent is IPurificationSamplePresenter visual))
            throw new ArgumentException("Bench presenter must implement IPurificationSamplePresenter.", nameof(presenterComponent));
        stage = stageValue;
        levelId = id;
        presenterSource = presenterComponent;
        presenter = visual;
        Route = new PurificationChainRoute(stage);
        LastResult = null;
        stepIndex = 0;
        stepShown = false;
        resultInspected = false;
        completedHere = false;
        RunState = PurificationBenchRunState.Editing;
        SyncClearedBay();
    }
    public bool TryConnect(PurificationPortId output, PurificationPortId input, out string issue)
    {
        if (RunState != PurificationBenchRunState.Editing || IsCompleted || !IsActiveBay)
        {
            issue = "The bench is not editing this bay.";
            return false;
        }
        return Route.TryConnect(output, input, out issue);
    }
    public void SetWash(int pass, PurificationWash wash)
    {
        if (RunState == PurificationBenchRunState.Editing && IsActiveBay && !IsCompleted)
            Route.SetWash(pass, wash);
    }
    public void SetSourceMethod(PurificationSourceMethod method)
    {
        if (RunState != PurificationBenchRunState.Editing || !IsActiveBay || IsCompleted) return;
        if (method != PurificationSourceMethod.Extraction && !OtherMethodsAvailable) return;
        Route.SetSourceMethod(method);
    }
    public bool TrySend()
    {
        if (RunState != PurificationBenchRunState.Editing || !IsActiveBay || !CanRun) return false;
        LastRouteValidation = PurificationRouteValidator.Validate(Route);
        if (!LastRouteValidation.IsComplete) return false;
        LastResult = PurificationChainEvaluator.Evaluate(Route);
        RunState = PurificationBenchRunState.StepPlayback;
        resultInspected = false;
        stepIndex = 0;
        ShowCurrentStep();
        return true;
    }
    public bool AdvanceRunStep()
    {
        if (RunState != PurificationBenchRunState.StepPlayback || !stepShown || LastResult == null)
            return false;
        if (++stepIndex < LastResult.Steps.Count)
        {
            ShowCurrentStep();
            return true;
        }
        RunState = PurificationBenchRunState.AwaitingInspection;
        presenter?.RenderCompleted(LastResult);
        if (!LastResult.Success) FailedAttempts++;
        RepeatedOutcomeCount = previousOutcome == LastResult.Outcome ? RepeatedOutcomeCount + 1 : 1;
        previousOutcome = LastResult.Outcome;
        ResultShown?.Invoke(LastResult.Outcome, RepeatedOutcomeCount);
        return true;
    }
    public void MarkResultInspected()
    {
        if (RunState != PurificationBenchRunState.AwaitingInspection || LastResult == null || !IsActiveBay)
            return;
        resultInspected = true;
        if (stage == PurificationChainStage.Extraction)
            OtherMethodsAvailable = true;
        if (!LastResult.Success) return;
        RunState = stage == PurificationChainStage.AspirinIsolation
            ? PurificationBenchRunState.AwaitingCollection
            : PurificationBenchRunState.RecoveryCard;
    }
    public void AcknowledgeRecoveryCard()
    {
        if (RunState != PurificationBenchRunState.RecoveryCard || !resultInspected ||
            LastResult?.Success != true || stage != PurificationChainStage.Extraction || !IsActiveBay)
            return;
        CompleteStage();
    }
    public bool TryCollectAspirin()
    {
        if (RunState != PurificationBenchRunState.AwaitingCollection || !resultInspected ||
            LastResult?.Outcome != PurificationOutcome.AspirinIsolated || !IsActiveBay)
            return false;
        CompleteStage();
        return true;
    }
    public void ResetTrial()
    {
        if (IsCompleted || Route == null) return;
        Route.Reset();
        LastResult = null;
        stepIndex = 0;
        stepShown = false;
        resultInspected = false;
        RunState = PurificationBenchRunState.Editing;
        presenter?.ResetView();
        if (IsActiveBay) JournalManager.Instance?.SetObjective(GetObjectiveOnEntry());
    }
    public string GetObjectiveOnEntry()
    {
        if (IsCompleted)
            return stage == PurificationChainStage.AspirinIsolation
                ? "Proceed through the divider to the extraction bench."
                : "Proceed to the final chamber.";
        if (stage == PurificationChainStage.AspirinIsolation && !CanRun)
            return "Bring the crude aspirin vial from Room 4 to the purification bench.";
        return stage == PurificationChainStage.AspirinIsolation
            ? "Connect a route to isolate aspirin crystals, then inspect and collect the result."
            : "Choose washes and route three fractions to their labeled jars.";
    }

    private void ShowCurrentStep()
    {
        stepShown = false;
        if (LastResult == null || stepIndex >= LastResult.Steps.Count)
            throw new InvalidOperationException("A complete run must have a displayed station step.");
        if (presenter == null) { stepShown = true; return; }
        presenter.ShowStep(LastResult.Steps[stepIndex], () => stepShown = true);
    }

    private void CompleteStage()
    {
        if (IsCompleted) return;
        completedHere = true;
        RunState = PurificationBenchRunState.Completed;
        LevelProgressionManager.Instance?.CompleteLevel(levelId);
        JournalManager.Instance?.SetObjective(GetObjectiveOnEntry());
    }

    private void SyncClearedBay()
    {
        if (!IsPersistentlyCleared) return;
        var canonical = new PurificationChainRoute(stage);
        if (stage == PurificationChainStage.AspirinIsolation)
        {
            canonical.TryConnect(PurificationPortId.SourceOut, PurificationPortId.CoolIn, out _);
            canonical.TryConnect(PurificationPortId.CoolOut, PurificationPortId.FilterIn, out _);
            canonical.TryConnect(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn, out _);
        }
        else
        {
            canonical.SetWash(1, PurificationWash.Bicarbonate);
            canonical.SetWash(2, PurificationWash.Hydroxide);
            canonical.TryConnect(PurificationPortId.Extraction1AqueousOut, PurificationPortId.BenzoateJarIn, out _);
            canonical.TryConnect(PurificationPortId.Extraction2AqueousOut, PurificationPortId.PhenoxideJarIn, out _);
            canonical.TryConnect(PurificationPortId.Extraction2OrganicOut, PurificationPortId.MethylbenzeneJarIn, out _);
        }
        Route = canonical;
        LastResult = PurificationChainEvaluator.Evaluate(canonical);
        RunState = PurificationBenchRunState.Completed;
        completedHere = true;
        presenter?.RenderCompleted(LastResult);
    }
}
