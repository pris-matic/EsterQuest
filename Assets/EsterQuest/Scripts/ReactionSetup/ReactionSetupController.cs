using System;
using UnityEngine;

public enum ReactionSetupComparisonStage
{
    AwaitBaseline,
    AwaitCollection,
    AwaitComparison,
    Complete
}

public sealed class ReactionSetupController : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private ReactionSetupDefinition definition;
    [SerializeField] private LevelProgressionManager progression;
    [SerializeField] private LabmateMistakeTracker mistakeTracker;
    [SerializeField] private JournalManager journalManager;

    private ReactionSetupConfiguration configuration;
    private ReactionSetupRouteSnapshot acceptedRoute;
    private ReactionSetupRunKind acceptedRunKind;
    private float heatingElapsedSeconds;
    private float acceptedDurationSeconds;
    private float pairDurationSeconds;
    private bool productNoteUnlocked;

    public ReactionSetupDefinition Definition => definition;
    public ReactionSetupConfiguration Configuration => configuration;
    public ReactionSetupValidation LastValidation { get; private set; }
    public ReactionSetupOutcome BaselineOutcome { get; private set; }
    public ReactionSetupOutcome CollectionOutcome { get; private set; }
    public ReactionSetupOutcome LatestOutcome => CollectionOutcome ?? BaselineOutcome;
    public int FreshChargesRemaining { get; private set; }
    public bool IsHeating { get; private set; }
    public bool NeedsFreshChargeReset { get; private set; }
    public ReactionSetupComparisonStage Stage { get; private set; }
    public float HeatingElapsedSeconds => heatingElapsedSeconds;
    public float HeatProgress01 => IsHeating && acceptedDurationSeconds > 0f
        ? Mathf.Clamp01(heatingElapsedSeconds / acceptedDurationSeconds) : 0f;

    public event Action<ReactionSetupOutcome> RunCompleted;
    public event Action<bool> HeatingChanged;
    public event Action StationCompleted;

    private void Awake()
    {
        if (definition != null)
            Initialize(definition);
    }

    private void Start()
    {
        RestoreCompletedProgress();
    }

    private void Update()
    {
        if (IsHeating)
            TickHeat(Time.deltaTime);
    }

    public void BindServices(LevelProgressionManager progress,
        LabmateMistakeTracker mistakes, JournalManager journal = null)
    {
        progression = progress;
        mistakeTracker = mistakes;
        journalManager = journal;
        RestoreCompletedProgress();
    }

    public void Configure(ReactionSetupDefinition stationDefinition)
    {
        Initialize(stationDefinition);
    }

    public bool SetAcid(string id)
    {
        if (!CanReplaceReagents() || string.IsNullOrWhiteSpace(id))
            return false;
        configuration.acidId = id.Trim();
        return true;
    }

    public bool SetAlcohol(string id)
    {
        if (!CanReplaceReagents() || string.IsNullOrWhiteSpace(id))
            return false;
        configuration.alcoholId = id.Trim();
        return true;
    }

    public void SetHeaterMode(ReactionSetupHeaterMode mode)
    {
        if (Stage == ReactionSetupComparisonStage.Complete)
            return;
        if (IsHeating)
        {
            if (mode != ReactionSetupHeaterMode.Electric)
                StopHeat();
            return;
        }
        configuration.heaterMode = mode;
    }

    public void SetCondenserOpen(bool open)
    {
        if (!IsHeating && Stage != ReactionSetupComparisonStage.Complete)
            configuration.condenserOpen = open;
    }

    public void SetRoute(ReactionSetupRouteSnapshot route)
    {
        if (Stage != ReactionSetupComparisonStage.Complete)
            configuration.route = route;
    }

    public ReactionSetupValidation TryRun()
    {
        if (definition == null)
            return StoreRejection("This station has no reaction definition.");
        if (Stage == ReactionSetupComparisonStage.Complete)
            return StoreRejection("This station's comparison is complete.");
        if (IsHeating)
            return StoreRejection("The current fresh charge is still heating.");
        if (NeedsFreshChargeReset)
            return StoreRejection("That charge was interrupted. Reset for two fresh charges.");
        if (Stage == ReactionSetupComparisonStage.AwaitComparison)
            return StoreRejection("Compare the two finished mixtures at the stand.");
        if (FreshChargesRemaining <= 0)
            return StoreRejection("Reset for two fresh charges before another run.");
        if (Stage == ReactionSetupComparisonStage.AwaitCollection &&
            !Mathf.Approximately(definition.runDurationSeconds, pairDurationSeconds))
            return StoreRejection("The paired trials need the same model heating time. Reset first.");

        ReactionSetupRunKind requested = Stage ==
            ReactionSetupComparisonStage.AwaitBaseline
            ? ReactionSetupRunKind.Baseline : ReactionSetupRunKind.CollectWater;
        LastValidation = ReactionSetupEvaluator.Evaluate(
            definition, configuration, requested);
        if (!LastValidation.canRun)
        {
            RecordMistake(LastValidation.mistakeKey);
            return LastValidation;
        }

        if (requested == ReactionSetupRunKind.Baseline)
            pairDurationSeconds = definition.runDurationSeconds;
        acceptedRoute = configuration.route;
        acceptedRunKind = requested;
        acceptedDurationSeconds = pairDurationSeconds;
        heatingElapsedSeconds = 0f;
        FreshChargesRemaining--;
        IsHeating = true;
        HeatingChanged?.Invoke(true);
        return LastValidation;
    }

    public void TickHeat(float deltaSeconds)
    {
        if (!IsHeating || deltaSeconds <= 0f)
            return;
        heatingElapsedSeconds = Mathf.Min(acceptedDurationSeconds,
            heatingElapsedSeconds + deltaSeconds);
        if (heatingElapsedSeconds < acceptedDurationSeconds)
            return;

        IsHeating = false;
        HeatingChanged?.Invoke(false);
        ReactionSetupOutcome outcome = ReactionSetupEvaluator.Simulate(
            definition, acceptedRoute, acceptedDurationSeconds);
        acceptedRoute = null;
        if (acceptedRunKind == ReactionSetupRunKind.Baseline)
        {
            BaselineOutcome = outcome;
            Stage = ReactionSetupComparisonStage.AwaitCollection;
        }
        else
        {
            CollectionOutcome = outcome;
            Stage = ReactionSetupComparisonStage.AwaitComparison;
        }

        UnlockProductNoteOnce();
        RunCompleted?.Invoke(outcome);
        ShowTrialThought(outcome, acceptedRunKind);
    }

    public void StopHeat()
    {
        if (!IsHeating)
            return;
        IsHeating = false;
        acceptedRoute = null;
        heatingElapsedSeconds = 0f;
        NeedsFreshChargeReset = true;
        HeatingChanged?.Invoke(false);
    }

    public bool CompareResults()
    {
        if (Stage != ReactionSetupComparisonStage.AwaitComparison ||
            IsHeating || NeedsFreshChargeReset ||
            BaselineOutcome == null || CollectionOutcome == null ||
            BaselineOutcome.esterLevel != ReactionSetupEsterAmount.Some ||
            CollectionOutcome.esterLevel != ReactionSetupEsterAmount.More ||
            !BaselineOutcome.reactantsRemain ||
            !CollectionOutcome.reactantsRemain ||
            !Mathf.Approximately(BaselineOutcome.durationSeconds,
                CollectionOutcome.durationSeconds) ||
            BaselineOutcome.productName != CollectionOutcome.productName)
            return false;

        Stage = ReactionSetupComparisonStage.Complete;
        LevelProgressionManager progress = progression != null
            ? progression : LevelProgressionManager.Instance;
        progress?.CompleteLevel(definition.levelId);
        JournalManager journal = journalManager != null
            ? journalManager : JournalManager.Instance;
        if (!string.IsNullOrWhiteSpace(definition.completionObjective))
            journal?.SetObjective(definition.completionObjective);
        DialogueBoxUI.Instance?.ShowPlayerMonologue(
            "Both fresh charges used the same model heating time. Ordinary reflux " +
            "returned water to the flask. In the second run, the connected trap " +
            "held water outside while the upper organic liquid returned. The " +
            "display shows more ester, but this is still a crude mixture with " +
            "reactants remaining. It needs purification.");
        StationCompleted?.Invoke();
        return true;
    }

    public bool DryLatestSample()
    {
        if (IsHeating || LatestOutcome == null ||
            LatestOutcome.sampleWaterReducedByDrying)
            return false;

        if (CollectionOutcome != null)
            CollectionOutcome = CollectionOutcome.WithDriedSample();
        else
            BaselineOutcome = BaselineOutcome.WithDriedSample();
        RecordMistake("after_run_drying");
        DialogueBoxUI.Instance?.ShowPlayerMonologue(
            "The finished sample holds less water now. Its recorded ester " +
            "amount did not change; drying happened after the reaction.");
        return true;
    }

    public void ResetAttempt()
    {
        if (Stage == ReactionSetupComparisonStage.Complete ||
            IsClearedInProgression())
            return;
        if (IsHeating)
            StopHeat();
        Stage = ReactionSetupComparisonStage.AwaitBaseline;
        FreshChargesRemaining = 2;
        NeedsFreshChargeReset = false;
        BaselineOutcome = null;
        CollectionOutcome = null;
        acceptedRoute = null;
        pairDurationSeconds = 0f;
        acceptedDurationSeconds = 0f;
        heatingElapsedSeconds = 0f;
        configuration.route = null;
        LastValidation = null;
    }

    public string GetObjectiveOnEntry()
    {
        if (definition == null)
            return string.Empty;
        return Stage == ReactionSetupComparisonStage.Complete ||
            IsClearedInProgression()
            ? definition.completionObjective : definition.objective;
    }

    private void Initialize(ReactionSetupDefinition stationDefinition)
    {
        if (IsHeating)
        {
            IsHeating = false;
            HeatingChanged?.Invoke(false);
        }
        definition = stationDefinition;
        configuration = default;
        configuration.condenserOpen = true;
        acceptedRoute = null;
        acceptedDurationSeconds = 0f;
        pairDurationSeconds = 0f;
        heatingElapsedSeconds = 0f;
        BaselineOutcome = null;
        CollectionOutcome = null;
        LastValidation = null;
        FreshChargesRemaining = 2;
        NeedsFreshChargeReset = false;
        productNoteUnlocked = false;
        Stage = ReactionSetupComparisonStage.AwaitBaseline;
        RestoreCompletedProgress();
    }

    private bool CanReplaceReagents()
    {
        return definition != null &&
            Stage == ReactionSetupComparisonStage.AwaitBaseline &&
            !IsHeating && !NeedsFreshChargeReset &&
            FreshChargesRemaining == 2;
    }

    private ReactionSetupValidation StoreRejection(string message)
    {
        LastValidation = new ReactionSetupValidation(false, string.Empty,
            message, string.Empty);
        return LastValidation;
    }

    private void RecordMistake(string suffix)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.levelId) ||
            string.IsNullOrWhiteSpace(suffix))
            return;

        LabmateMistakeTracker tracker = mistakeTracker != null
            ? mistakeTracker : LabmateMistakeTracker.Instance;
        tracker?.RecordMistake(definition.levelId,
            definition.levelId + ":" + suffix);

        string entryId = "hint_room4_" + suffix;
        JournalManager journal = journalManager != null
            ? journalManager : JournalManager.Instance;
        journal?.AddHint(entryId);
    }

    private void UnlockProductNoteOnce()
    {
        if (productNoteUnlocked || definition == null)
            return;
        string entryId = definition.levelId == "room4_level1"
            ? "note_room4_butyl_ethanoate"
            : definition.levelId == "room4_level2"
                ? "note_room4_benzyl_butanoate" : string.Empty;
        if (string.IsNullOrEmpty(entryId))
            return;
        JournalManager journal = journalManager != null
            ? journalManager : JournalManager.Instance;
        if (journal == null) return;
        journal.AddDiscovery(entryId);
        productNoteUnlocked = true;
    }

    private void ShowTrialThought(ReactionSetupOutcome outcome,
        ReactionSetupRunKind kind)
    {
        if (DialogueBoxUI.Instance == null)
            return;
        string product = string.IsNullOrEmpty(outcome.productName)
            ? "ester" : char.ToLowerInvariant(outcome.productName[0]) +
                outcome.productName.Substring(1);
        if (kind == ReactionSetupRunKind.Baseline)
        {
            string scent = string.IsNullOrWhiteSpace(definition.scentNote)
                ? string.Empty
                : " The reference note describes a " +
                    definition.scentNote.Trim().TrimEnd('.') + ".";
            DialogueBoxUI.Instance.ShowPlayerMonologue(
                "The ordinary reflux run made some " + product +
                ", and acid and alcohol still remain." + scent +
                " The scent is a reference, not proof of what is in this mixture.");
        }
        else
        {
            DialogueBoxUI.Instance.ShowPlayerMonologue(
                "The trap held water outside the flask during this run, " +
                "while upper organic liquid returned. The display shows more " +
                product +
                ", with reactants still present. It needs purification.");
        }
    }

    private void RestoreCompletedProgress()
    {
        if (definition != null && IsClearedInProgression())
            Stage = ReactionSetupComparisonStage.Complete;
    }

    private bool IsClearedInProgression()
    {
        LevelProgressionManager progress = progression != null
            ? progression : LevelProgressionManager.Instance;
        return definition != null && progress != null &&
            progress.IsLevelCleared(definition.levelId);
    }
}
