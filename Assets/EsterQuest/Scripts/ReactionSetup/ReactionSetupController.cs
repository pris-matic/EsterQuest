using System;
using System.Collections.Generic;
using UnityEngine;

public enum ReactionSetupStage { AwaitSetup, Heating, Complete }

public sealed class ReactionSetupController : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private ReactionSetupDefinition definition;
    [SerializeField] private LevelProgressionManager progression;
    [SerializeField] private LabmateMistakeTracker mistakeTracker;
    [SerializeField] private JournalManager journalManager;
    private ReactionSetupConfiguration configuration;
    private float heatingElapsedSeconds;
    private float acceptedDurationSeconds;
    private bool currentOutcomeInspected;
    private readonly Dictionary<string, int> mistakeCounts = new Dictionary<string, int>();
    public ReactionSetupDefinition Definition => definition;
    public ReactionSetupConfiguration Configuration => configuration;
    public ReactionSetupValidation LastValidation { get; private set; }
    public ReactionSetupOutcome LatestOutcome { get; private set; }
    public ReactionSetupStage Stage { get; private set; }
    public bool StartingMaterialLocked => definition != null && definition.startingMaterialLocked;
    public bool ReactantsLocked => StartingMaterialLocked;
    public bool AuditVerifiedThisSession => LatestOutcome != null && LatestOutcome.targetMatched &&
        definition != null && definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis;
    public bool IsHeating => Stage == ReactionSetupStage.Heating;
    public bool IsOutcomeInspectionComplete => currentOutcomeInspected;
    public bool AwaitingOutcomeInspection => LatestOutcome != null &&
        !currentOutcomeInspected;
    public float HeatingElapsedSeconds => heatingElapsedSeconds;
    public float HeatProgress01 => IsHeating && acceptedDurationSeconds > 0f ? Mathf.Clamp01(heatingElapsedSeconds / acceptedDurationSeconds) : 0f;
    public event Action<ReactionSetupOutcome> RunCompleted;
    public event Action<bool> HeatingChanged;
    public event Action StationCompleted;
    public event Action AttemptReset;
    public event Action ConfigurationChanged;
    private void Awake() { if (definition != null) Configure(definition); }
    private void Start() { RestoreCompletedProgress(); }
    private void Update() { if (IsHeating) TickHeat(Time.deltaTime); }
    public void BindServices(LevelProgressionManager progress, LabmateMistakeTracker mistakes, JournalManager journal = null)
    { progression = progress; mistakeTracker = mistakes; journalManager = journal; RestoreCompletedProgress(); }
    public void Configure(ReactionSetupDefinition stationDefinition)
    { StopHeat(); definition = stationDefinition; RestoreAuthoredSetup(); RestoreCompletedProgress(); ConfigurationChanged?.Invoke(); }
    public bool SetStartingMaterial(string id)
    {
        if (!CanEdit() || StartingMaterialLocked || string.IsNullOrWhiteSpace(id)) return false;
        configuration.startingMaterialId = id.Trim(); Changed(); return true;
    }
    public bool SetSecondReactant(string id)
    {
        if (!CanEdit() || string.IsNullOrWhiteSpace(id)) return false;
        configuration.secondReactantId = id.Trim(); Changed(); return true;
    }
    public bool SetAcetylDonor(string id) => SetSecondReactant(id);
    public bool SetMarkedSite(ReactionSetupSite site) => false;
    public bool SetCatalyst(string id)
    {
        if (!CanEdit() || string.IsNullOrWhiteSpace(id)) return false;
        configuration.catalystId = id.Trim(); Changed(); return true;
    }
    public void SetVesselPrepared(bool prepared)
    {
        if (Stage == ReactionSetupStage.Complete || AwaitingOutcomeInspection) return;
        if (prepared && !configuration.bathPlaced) return;
        if (IsHeating) { if (!prepared) StopHeat(); else return; }
        configuration.vesselPrepared = prepared; Changed();
    }
    public void SetBathPlaced(bool placed)
    {
        if (Stage == ReactionSetupStage.Complete || AwaitingOutcomeInspection) return;
        if (IsHeating) { if (!placed) StopHeat(); else return; }
        configuration.bathPlaced = placed;
        if (!placed) configuration.vesselPrepared = false;
        Changed();
    }
    public void SetHeaterDocked(bool docked)
    {
        if (Stage == ReactionSetupStage.Complete || AwaitingOutcomeInspection) return;
        if (IsHeating) { if (!docked) StopHeat(); else return; }
        if (configuration.heaterDocked == docked) return;
        configuration.heaterDocked = docked; Changed();
    }
    public ReactionSetupValidation TryRun()
    {
        RestoreCompletedProgress();
        if (AwaitingOutcomeInspection)
            return Reject(InspectionObjective() + " before trying again.");
        if (Stage == ReactionSetupStage.Complete) return Reject("This station is complete. Review the result in your journal.");
        if (IsHeating) return Reject("The modeled run is already warming.");
        LastValidation = ReactionSetupEvaluator.Evaluate(definition, configuration);
        if (!LastValidation.canRun) { RecordMistake(LastValidation.mistakeKey); return LastValidation; }
        LatestOutcome = null;
        currentOutcomeInspected = false;
        acceptedDurationSeconds = definition.runDurationSeconds;
        heatingElapsedSeconds = 0f; Stage = ReactionSetupStage.Heating;
        HeatingChanged?.Invoke(true); return LastValidation;
    }
    public void TickHeat(float deltaSeconds)
    {
        if (!IsHeating || deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds)) return;
        heatingElapsedSeconds = Mathf.Min(acceptedDurationSeconds, heatingElapsedSeconds + deltaSeconds);
        if (heatingElapsedSeconds < acceptedDurationSeconds) return;
        LatestOutcome = ReactionSetupEvaluator.Simulate(definition, configuration);
        Stage = LatestOutcome.targetMatched ? ReactionSetupStage.Complete : ReactionSetupStage.AwaitSetup;
        HeatingChanged?.Invoke(false); RunCompleted?.Invoke(LatestOutcome);
        if (!LatestOutcome.targetMatched)
        {
            RecordMistake(LatestOutcome.mistakeKey);
            JournalManager.Instance?.SetObjective(
                InspectionObjective() + ".");
            DialogueBoxUI.Instance?.ShowPlayerMonologue(
                string.IsNullOrEmpty(LatestOutcome.productName)
                    ? "The run did not establish an aspirin product. Inspect the trial mixture with Senior Chemist C, then revise the setup."
                    : LatestOutcome.productName + " formed, but the target differs. " +
                      (definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis
                          ? "Show the ester to Senior Chemist C before revising the setup."
                          : "Show the product jar to Senior Chemist C before revising the setup."));
            return;
        }
        JournalManager journal = journalManager != null ? journalManager : JournalManager.Instance;
        journal?.SetObjective(InspectionObjective() + ".");
        DialogueBoxUI.Instance?.ShowPlayerMonologue(
            LatestOutcome.productName + " and " + LatestOutcome.coProductName +
            " formed. " + InspectionObjective() + " before continuing.");
    }
    public void CompleteAfterInspection(ReactionSetupOutcome inspectedOutcome)
    {
        if (currentOutcomeInspected || inspectedOutcome == null ||
            !ReferenceEquals(inspectedOutcome, LatestOutcome) ||
            (inspectedOutcome.targetMatched && Stage != ReactionSetupStage.Complete))
            return;
        currentOutcomeInspected = true;
        var journal = journalManager != null ? journalManager : JournalManager.Instance;
        var progress = progression != null ? progression : LevelProgressionManager.Instance;
        if (!inspectedOutcome.targetMatched)
        {
            journal?.SetObjective("Revise the setup using Senior Chemist C's feedback, then run it again.");
            return;
        }
        if (definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis)
        {
            journal?.AddDiscovery("progress_room4_level1_audit");
            progress?.CompleteLevel(definition.levelId);
            journal?.SetObjective(definition.completionObjective);
        }
        else
        {
            journal?.AddDiscovery("note_room4_aspirin_crude");
            progress?.SetRoom4CrudeState(Room4CrudeState.ReadyForPickup);
            journal?.SetObjective(definition.completionObjective);
        }
        StationCompleted?.Invoke();
    }
    public void StopHeat()
    {
        if (!IsHeating) return;
        Stage = ReactionSetupStage.AwaitSetup; heatingElapsedSeconds = 0f; acceptedDurationSeconds = 0f;
        HeatingChanged?.Invoke(false);
    }
    public void ResetAttempt()
    {
        RestoreCompletedProgress();
        if (Stage == ReactionSetupStage.Complete || AwaitingOutcomeInspection) return;
        StopHeat(); RestoreAuthoredSetup(); Changed(); AttemptReset?.Invoke();
    }
    public string GetObjectiveOnEntry()
    {
        if (definition == null) return "";
        if (AwaitingOutcomeInspection)
            return InspectionObjective() + ".";
        if (definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis)
            return Stage == ReactionSetupStage.Complete ? definition.completionObjective : definition.objective;
        var progress = progression != null ? progression : LevelProgressionManager.Instance;
        if (progress != null)
        {
            if (progress.State.room4CrudeState == Room4CrudeState.ReadyForPickup) return definition.completionObjective;
            if (progress.State.room4CrudeState == Room4CrudeState.Carried) return "Take the collected crude sample to the Purification Lab.";
            if (progress.State.room4CrudeState == Room4CrudeState.Delivered) return "Crude sample delivered to the Purification Lab.";
            if (progress.IsLevelCleared(definition.levelId)) return "Proceed to the Purification Lab.";
        }
        return definition.objective;
    }
    private string InspectionObjective() =>
        definition != null &&
        definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis
            ? "Present the ester jar to Senior Chemist C"
            : LatestOutcome != null &&
              string.IsNullOrEmpty(LatestOutcome.productName)
                ? "Present the trial mixture to Senior Chemist C"
            : "Present the crude aspirin jar to Senior Chemist C";
    private void RestoreAuthoredSetup()
    {
        configuration = new ReactionSetupConfiguration {
            startingMaterialId = definition != null ? definition.initialStartingMaterialId : "",
            secondReactantId = definition != null ? definition.initialSecondReactantId : "",
            catalystId = "", bathPlaced = definition != null && definition.initialBathPlaced,
            vesselPrepared = definition != null && definition.initialVesselPrepared,
            heaterDocked = false
        };
        Stage = ReactionSetupStage.AwaitSetup; LatestOutcome = null; LastValidation = null;
        heatingElapsedSeconds = 0f; acceptedDurationSeconds = 0f;
        currentOutcomeInspected = false;
    }
    private void Changed() { LastValidation = null; LatestOutcome = null;
        currentOutcomeInspected = false; ConfigurationChanged?.Invoke(); }
    private bool CanEdit() => definition != null && Stage == ReactionSetupStage.AwaitSetup &&
        !AwaitingOutcomeInspection && !IsClearedInProgression();
    private ReactionSetupValidation Reject(string message)
    { LastValidation = new ReactionSetupValidation(false, "", message, ""); return LastValidation; }
    private void RecordMistake(string key)
    {
        if (definition == null || string.IsNullOrWhiteSpace(key)) return;
        if (key == "empty_second_reactant") key = definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis ? "empty_alcohol" : "empty_acetyl_donor";
        else if (key == "wrong_second_reactant") key = definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis ? "wrong_alcohol" : "wrong_acetyl_donor";
        mistakeCounts.TryGetValue(key, out int count); mistakeCounts[key] = ++count;
        var tracker = mistakeTracker != null ? mistakeTracker : LabmateMistakeTracker.Instance;
        tracker?.RecordMistake(definition.levelId, definition.levelId + ":" + key);
        var journal = journalManager != null ? journalManager : JournalManager.Instance;
        journal?.AddHint("hint_room4_" + key);
    }
    private void RestoreCompletedProgress()
    {
        var progress = progression != null ? progression : LevelProgressionManager.Instance;
        bool pendingSample = definition != null &&
            definition.taskMode == ReactionSetupTaskMode.AspirinSynthesis && progress != null &&
            progress.State.room4CrudeState != Room4CrudeState.NotProduced;
        if (!IsClearedInProgression() && !pendingSample) return;
        bool stageChanged = Stage != ReactionSetupStage.Complete;
        StopHeat(); Stage = ReactionSetupStage.Complete;
        if (LatestOutcome != null && !LatestOutcome.targetMatched) LatestOutcome = null;
        configuration.bathPlaced = true;
        configuration.vesselPrepared = true;
        configuration.heaterDocked = true;
        if (stageChanged) ConfigurationChanged?.Invoke();
    }
    private bool IsClearedInProgression()
    {
        var progress = progression != null ? progression : LevelProgressionManager.Instance;
        return definition != null && progress != null && progress.IsLevelCleared(definition.levelId);
    }
}
