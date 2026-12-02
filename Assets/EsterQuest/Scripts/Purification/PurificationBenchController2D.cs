using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum PurificationBenchRunState
{
    Editing, StepPlayback, AwaitingInspection, AwaitingCollection, RecoveryCard, Completed,
    AwaitingPresentation, Presenting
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
    public event Action<PurificationOutcome, int> ResultChecked;
    public PurificationChainRoute Route { get; private set; }
    public PurificationEsterWorkupChoices WorkupChoices { get; private set; }
    public PurificationChainResult LastResult { get; private set; }
    public PurificationResultSample CurrentSample { get; private set; }
    public int RunVersion { get; private set; }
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
        WorkupChoices = new PurificationEsterWorkupChoices();
        presenter = presenterSource as IPurificationSamplePresenter;
        RunState = PurificationBenchRunState.Editing;
        SyncClearedBay();
    }

    private void Start()
    {
        // Old saved scenes still contain the former three-fraction layout.
        // Upgrade those generated placeholders in play until the editor's
        // scene-authoring command can be run and saved on this machine.
        if (gameObject.scene.name == "PurificationLab")
        {
            PurificationLabRuntimeUpgrade2D.Upgrade(this);
            (presenterSource as PurificationConveyorPresenter2D)?.InstallArtwork();
        }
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
        WorkupChoices = new PurificationEsterWorkupChoices();
        LastResult = null;
        CurrentSample = null;
        RunVersion++;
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
    public bool ReplaceEditingRoute(PurificationChainRoute route)
    {
        if (route == null || route.Stage != stage || RunState != PurificationBenchRunState.Editing ||
            IsCompleted || !IsActiveBay ||
            route.Stage == PurificationChainStage.Extraction &&
            route.SourceMethod != PurificationSourceMethod.Extraction && !OtherMethodsAvailable)
            return false;
        Route = route;
        LastRouteValidation = PurificationRouteValidator.Validate(Route);
        return true;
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
    public bool TrySend() => TrySend(out _, out _);

    public bool TrySend(out string reason, out PurificationPortId missingOutput)
    {
        reason = null;
        missingOutput = default(PurificationPortId);
        if (!IsActiveBay)
        {
            reason = "Use the SEND control in the current bay.";
            return false;
        }
        if (IsCompleted)
        {
            reason = "This purification stage is already complete.";
            return false;
        }
        if (RunState != PurificationBenchRunState.Editing)
        {
            reason = RunState == PurificationBenchRunState.StepPlayback
                ? "The sample is still travelling through the apparatus."
                : "Take the current result jar to Senior Chemist D before another run.";
            return false;
        }
        if (!CanRun)
        {
            reason = "Bring the crude aspirin vial from Room 4 to this bay first.";
            return false;
        }
        if (stage == PurificationChainStage.Extraction)
        {
            if (!WorkupChoices.IsComplete)
            {
                reason = "Choose " + WorkupChoices.FirstMissing.Value + " before SEND.";
                return false;
            }
            LastResult = PurificationEsterWorkupEvaluator.Evaluate(WorkupChoices);
        }
        else
        {
            LastRouteValidation = PurificationRouteValidator.Validate(Route);
            if (!LastRouteValidation.IsComplete)
            {
                missingOutput = LastRouteValidation.MissingOutput;
                reason = MissingRouteReason(LastRouteValidation);
                return false;
            }
            LastResult = PurificationChainEvaluator.Evaluate(Route);
        }
        RunVersion++;
        CurrentSample = null;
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
        CurrentSample = new PurificationResultSample(this, RunVersion, LastResult);
        RepeatedOutcomeCount = previousOutcome == LastResult.Outcome ? RepeatedOutcomeCount + 1 : 1;
        previousOutcome = LastResult.Outcome;
        ResultShown?.Invoke(LastResult.Outcome, RepeatedOutcomeCount);
        return true;
    }
    public void MarkResultInspected()
    {
        // The result is assessed by D after the player picks up its jar.
        TryPickUp(out _);
    }
    public void AcknowledgeRecoveryCard()
    {
        // The old recovery card is no longer part of the live Room 5 path.
    }
    public bool TryCollectAspirin()
    {
        return TryPickUp(out _);
    }
    public bool TryPickUp(out PurificationResultSample sample)
    {
        sample = CurrentSample;
        if (!IsActiveBay || sample == null || !sample.IsCurrent ||
            (RunState != PurificationBenchRunState.AwaitingInspection &&
             RunState != PurificationBenchRunState.AwaitingPresentation)) return false;
        RunState = PurificationBenchRunState.AwaitingPresentation;
        return true;
    }
    public bool BeginPresentation(int version)
    {
        if (!IsActiveBay || CurrentSample == null || !CurrentSample.IsCurrent ||
            version != RunVersion || RunState != PurificationBenchRunState.AwaitingPresentation)
            return false;
        RunState = PurificationBenchRunState.Presenting;
        return true;
    }
    public void CancelPresentation(int version)
    {
        if (RunState == PurificationBenchRunState.Presenting && version == RunVersion)
            RunState = PurificationBenchRunState.AwaitingPresentation;
    }
    public bool FinishPresentation(int version)
    {
        if (!IsActiveBay || RunState != PurificationBenchRunState.Presenting ||
            CurrentSample == null || !CurrentSample.IsCurrent || version != RunVersion)
            return false;
        PurificationOutcome outcome = LastResult.Outcome;
        bool wasSuccessful = LastResult.Success;
        GameAudioController.PlayCue(wasSuccessful
            ? GameAudioController.Cue.GentleSuccess : GameAudioController.Cue.GentleIncorrect);
        if (wasSuccessful) CompleteStage();
        else
        {
            FailedAttempts++;
            if (stage == PurificationChainStage.AspirinIsolation &&
                outcome == PurificationOutcome.NoCrystalsAtFilter)
                JournalManager.Instance?.AddHint("feedback_room5_empty_filter");
            RunState = PurificationBenchRunState.Editing;
        }
        CurrentSample = null;
        ResultChecked?.Invoke(outcome, RepeatedOutcomeCount);
        return true;
    }
    public void ResetTrial()
    {
        if (IsCompleted || Route == null) return;
        Route.Reset();
        WorkupChoices?.Reset();
        RunVersion++;
        CurrentSample = null;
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
            ? "Isolate aspirin crystals, collect the result jar, then show it to Senior Chemist D."
            : "Purify the prepared methyl-benzoate sample, collect its result jar, then show it to D.";
    }

    private void ShowCurrentStep()
    {
        stepShown = false;
        if (LastResult == null || stepIndex >= LastResult.Steps.Count)
            throw new InvalidOperationException("A complete run must have a displayed station step.");
        if (presenter == null) { stepShown = true; return; }
        presenter.ShowStep(LastResult.Steps[stepIndex], () => stepShown = true);
    }

    private static string MissingRouteReason(PurificationRouteValidation validation)
    {
        if (validation.Issue == PurificationRouteIssue.UnsetWash)
            return validation.MissingOutput == PurificationPortId.Extraction2In
                ? "Choose wash 2 before SEND." : "Choose wash 1 before SEND.";
        switch (validation.MissingOutput)
        {
            case PurificationPortId.SourceOut: return "Choose where the sample feed goes before SEND.";
            case PurificationPortId.CoolOut: return "Choose the cooling outlet before SEND.";
            case PurificationPortId.FilterSolidOut: return "Choose the filter outlet before SEND.";
            case PurificationPortId.Extraction1AqueousOut: return "Choose the first aqueous receiver before SEND.";
            case PurificationPortId.Extraction2AqueousOut: return "Choose the second aqueous receiver before SEND.";
            case PurificationPortId.Extraction2OrganicOut: return "Choose the final organic receiver before SEND.";
            default: return "Finish the active conveyor route before SEND.";
        }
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
            WorkupChoices.SetPreFilter(WorkupUseChoice.Bypass);
            WorkupChoices.SetWash(WorkupWashChoice.Bicarbonate);
            WorkupChoices.SetOutlet(WorkupOutletChoice.Organic);
            WorkupChoices.SetDrying(WorkupUseChoice.Use);
            WorkupChoices.SetDistillation(WorkupUseChoice.Bypass);
        }
        Route = canonical;
        LastResult = stage == PurificationChainStage.AspirinIsolation
            ? PurificationChainEvaluator.Evaluate(canonical)
            : PurificationEsterWorkupEvaluator.Evaluate(WorkupChoices);
        RunState = PurificationBenchRunState.Completed;
        completedHere = true;
        presenter?.RenderCompleted(LastResult);
    }
}
