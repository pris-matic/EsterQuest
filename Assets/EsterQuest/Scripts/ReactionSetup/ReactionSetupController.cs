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
    private readonly ModeledWarmCycle warmCycle = new ModeledWarmCycle();
    private PlayerController player;
    private float heatingElapsedSeconds;
    private float acceptedDurationSeconds;
    private bool currentOutcomeInspected;
    private string selectedCatalystSourceId = "";
    private string chargedCatalystId = "";
    private int catalystDropCount;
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
    public ModeledWarmStage WarmStage => warmCycle.Stage;
    public bool VesselLifted { get; private set; }
    public bool IsOutcomeInspectionComplete => currentOutcomeInspected;
    public bool AwaitingOutcomeInspection => LatestOutcome != null &&
        !currentOutcomeInspected;
    public string SelectedCatalystSourceId => selectedCatalystSourceId;
    public string ChargedCatalystId => chargedCatalystId;
    public int CatalystDropCount => catalystDropCount;
    public float HeatingElapsedSeconds => warmCycle.ElapsedSeconds;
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
    public bool TryAddMainReagent(string id, ReactionSetupReagentKind kind,
        out string reason)
    {
        if (!CanEdit())
        { reason = "Finish checking this batch or press RESET before adding a reagent."; return false; }
        if (!ApparatusReadyForLoading(out reason)) return false;
        if (string.IsNullOrWhiteSpace(id) ||
            (kind != ReactionSetupReagentKind.StartingMaterial &&
             kind != ReactionSetupReagentKind.SecondReactant))
        { reason = "Carry a starting-material or partner jar to this vessel."; return false; }
        id = id.Trim();
        if (kind == ReactionSetupReagentKind.StartingMaterial)
        {
            if (StartingMaterialLocked || !string.IsNullOrEmpty(configuration.startingMaterialId))
            { reason = "The starting material is already in the vessel. Press RESET for a new batch."; return false; }
            if (definition.startingMaterialOptions == null ||
                Array.IndexOf(definition.startingMaterialOptions, id) < 0)
            { reason = "This jar is not an available starting material for this bench."; return false; }
            configuration.startingMaterialId = id;
        }
        else
        {
            if (!string.IsNullOrEmpty(configuration.secondReactantId))
            { reason = "The alcohol or donor is already in the vessel. Press RESET for a new batch."; return false; }
            if (definition.secondReactantOptions == null ||
                Array.IndexOf(definition.secondReactantOptions, id) < 0)
            { reason = "This jar is not an available alcohol or donor for this bench."; return false; }
            configuration.secondReactantId = id;
        }
        Changed();
        reason = "Added " + id.Replace('_', ' ') + " to the reaction vessel. The used jar is beside the bath.";
        GameAudioController.PlayCue(GameAudioController.Cue.IngredientDrop);
        return true;
    }
    public bool SetAcetylDonor(string id) => SetSecondReactant(id);
    public bool SetMarkedSite(ReactionSetupSite site) => false;
    public bool SetCatalyst(string id) => SelectCatalystSource(id);
    public bool SelectCatalystSource(string id)
    {
        if (!CanEdit() || string.IsNullOrWhiteSpace(id)) return false;
        id = id.Trim();
        if (!IsAvailableCatalystSource(id)) return false;
        if (selectedCatalystSourceId == id) return true;
        if (catalystDropCount > 0) return false;
        selectedCatalystSourceId = id;
        chargedCatalystId = "";
        catalystDropCount = 0;
        configuration.catalystId = "";
        Changed();
        return true;
    }
    public bool TryChargeCatalystDropper(out string reason)
    {
        if (!CanEdit())
        { reason = "The reaction is already warming or awaiting inspection."; return false; }
        if (string.IsNullOrEmpty(selectedCatalystSourceId))
        { reason = "Choose a catalyst-source bottle before charging the dropper."; return false; }
        chargedCatalystId = selectedCatalystSourceId;
        reason = "Dropper charged from " + chargedCatalystId.Replace('_', ' ') +
            ". Dose the vessel at its marked point.";
        Changed();
        GameAudioController.PlayCue(GameAudioController.Cue.Interaction);
        return true;
    }
    public bool TryDoseCatalystDrop(out string reason)
    {
        if (!CanEdit())
        { reason = "The reaction is already warming or awaiting inspection."; return false; }
        if (!ApparatusReadyForLoading(out reason)) return false;
        if (string.IsNullOrEmpty(chargedCatalystId))
        { reason = "Charge the dropper before dosing the vessel."; return false; }
        if (catalystDropCount >= 5)
        { reason = "The vessel already has five visible drops."; return false; }
        configuration.catalystId = chargedCatalystId;
        catalystDropCount++;
        reason = catalystDropCount + " drop(s) added from " +
            chargedCatalystId.Replace('_', ' ') + ".";
        Changed();
        GameAudioController.PlayCue(GameAudioController.Cue.IngredientDrop);
        return true;
    }
    private bool ApparatusReadyForLoading(out string reason)
    {
        if (!configuration.bathPlaced || !configuration.vesselPrepared)
        { reason = "Seat the reaction vessel inside the water bath before adding a reagent."; return false; }
        if (!configuration.heaterDocked)
        { reason = "Dock the heater beneath the bath before adding anything to the vessel."; return false; }
        reason = string.Empty;
        return true;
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
        if (IsHeating)
        {
            // Moving off the dock is allowed during the run. Only reaching
            // PARKED begins the bath's residual-cooling interval.
            configuration.heaterDocked = docked;
            return;
        }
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
        bool reseatingAfterLift = VesselLifted;
        LatestOutcome = null;
        currentOutcomeInspected = false;
        acceptedDurationSeconds = definition.runDurationSeconds;
        warmCycle.Begin(acceptedDurationSeconds, acceptedDurationSeconds * 3f, 2f);
        heatingElapsedSeconds = 0f; VesselLifted = false;
        Stage = ReactionSetupStage.Heating;
        if (reseatingAfterLift)
            LastValidation = new ReactionSetupValidation(true, "",
                "The vessel is re-seated in the bath for this trial. " +
                LastValidation.message, "");
        HeatingChanged?.Invoke(true);
        GameAudioController.PlayCue(GameAudioController.Cue.ReactionBathWarm);
        return LastValidation;
    }
    public void TickHeat(float deltaSeconds)
    {
        if (!IsHeating || deltaSeconds <= 0f || float.IsNaN(deltaSeconds) ||
            float.IsInfinity(deltaSeconds) ||
            IsWorldPaused())
            return;
        warmCycle.Tick(deltaSeconds);
        heatingElapsedSeconds = warmCycle.ElapsedSeconds;
        if (warmCycle.TryFinishCooling(out ModeledWarmExposure exposure))
            FinishWarmRun(exposure, ModeledWarmStopMethod.HeaterRemoved);
    }

    public bool TryStopWarm(ModeledWarmStopMethod method,
        out ReactionSetupOutcome outcome, out string reason)
    {
        outcome = null;
        if (!IsHeating)
        {
            reason = "Start a complete setup with RUN before stopping the bath.";
            return false;
        }
        if (method == ModeledWarmStopMethod.HeaterRemoved)
        {
            if (!warmCycle.TryRemoveHeater())
            {
                reason = "The heater is already parked while the bath cools.";
                return false;
            }
            configuration.heaterDocked = false;
            reason = "Heater parked. The vessel remains warm while the bath cools; lift it to stop immediately or wait for the cooling beat.";
            return true;
        }
        if (method != ModeledWarmStopMethod.VesselLift ||
            !warmCycle.TryLift(out ModeledWarmExposure exposure))
        {
            reason = "This warm stage cannot be stopped again.";
            return false;
        }
        VesselLifted = true;
        outcome = FinishWarmRun(exposure, ModeledWarmStopMethod.VesselLift);
        reason = "Vessel lifted from the warm bath. The trial vial is on the output shelf.";
        return true;
    }

    private ReactionSetupOutcome FinishWarmRun(ModeledWarmExposure exposure,
        ModeledWarmStopMethod method)
    {
        LatestOutcome = ReactionSetupEvaluator.Simulate(definition, configuration,
            exposure, method);
        Stage = LatestOutcome.targetMatched ? ReactionSetupStage.Complete : ReactionSetupStage.AwaitSetup;
        HeatingChanged?.Invoke(false); RunCompleted?.Invoke(LatestOutcome);
        if (!string.IsNullOrEmpty(LatestOutcome.mistakeKey) &&
            LatestOutcome.mistakeKey != "short_warm" &&
            LatestOutcome.mistakeKey != "prolonged_warm" &&
            exposure != ModeledWarmExposure.Controlled)
            RecordMistake(exposure == ModeledWarmExposure.Short
                ? "short_warm" : "prolonged_warm");
        if (!string.IsNullOrEmpty(LatestOutcome.mistakeKey))
            RecordMistake(LatestOutcome.mistakeKey);
        if (!LatestOutcome.targetMatched)
        {
            JournalManager.Instance?.SetObjective(
                InspectionObjective() + ".");
            DialogueBoxUI.Instance?.ShowPlayerMonologue(
                string.IsNullOrEmpty(LatestOutcome.productName)
                    ? "That mixture looks different from what I expected. I'll take the jar to C."
                    : "There's a sample in the output jar. I wonder what C will find in it.");
            return LatestOutcome;
        }
        JournalManager journal = journalManager != null ? journalManager : JournalManager.Instance;
        journal?.SetObjective(InspectionObjective() + ".");
        DialogueBoxUI.Instance?.ShowPlayerMonologue(
            "The run stopped and the sample is on the shelf. I'll bring it to C.");
        return LatestOutcome;
    }
    public void CompleteAfterInspection(ReactionSetupOutcome inspectedOutcome)
    {
        if (currentOutcomeInspected || inspectedOutcome == null ||
            !ReferenceEquals(inspectedOutcome, LatestOutcome) ||
            (inspectedOutcome.targetMatched && Stage != ReactionSetupStage.Complete))
            return;
        currentOutcomeInspected = true;
        GameAudioController.PlayCue(inspectedOutcome.targetMatched
            ? GameAudioController.Cue.GentleSuccess : GameAudioController.Cue.GentleIncorrect);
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
        bool wasHeating = IsHeating;
        warmCycle.Reset();
        if (!wasHeating) return;
        Stage = ReactionSetupStage.AwaitSetup;
        heatingElapsedSeconds = 0f; acceptedDurationSeconds = 0f;
        VesselLifted = false;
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
        selectedCatalystSourceId = "";
        chargedCatalystId = "";
        catalystDropCount = 0;
        configuration = new ReactionSetupConfiguration {
            startingMaterialId = definition != null ? definition.initialStartingMaterialId : "",
            secondReactantId = definition != null ? definition.initialSecondReactantId : "",
            catalystId = "", bathPlaced = definition != null && definition.initialBathPlaced,
            vesselPrepared = definition != null && definition.initialVesselPrepared,
            heaterDocked = false
        };
        Stage = ReactionSetupStage.AwaitSetup; LatestOutcome = null; LastValidation = null;
        heatingElapsedSeconds = 0f; acceptedDurationSeconds = 0f;
        currentOutcomeInspected = false; VesselLifted = false; warmCycle.Reset();
    }
    private void Changed() { LastValidation = null; LatestOutcome = null;
        currentOutcomeInspected = false; VesselLifted = false;
        ConfigurationChanged?.Invoke(); }
    private bool CanEdit() => definition != null && Stage == ReactionSetupStage.AwaitSetup &&
        !AwaitingOutcomeInspection && !IsClearedInProgression();
    private bool IsAvailableCatalystSource(string id)
    {
        string[] sources = definition.catalystSourceIds;
        if (sources == null || sources.Length == 0)
            sources = definition.acceptedCatalystIds;
        return sources != null && Array.IndexOf(sources, id) >= 0;
    }
    private bool IsWorldPaused()
    {
        if (InkDialogueController.Instance != null &&
            InkDialogueController.Instance.IsDialogueActive)
            return true;
        if (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen)
            return true;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        return player != null && player.IsMovementLocked;
    }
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
