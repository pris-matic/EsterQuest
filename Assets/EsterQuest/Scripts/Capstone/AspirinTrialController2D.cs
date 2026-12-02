using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// The Room 6 trial is deliberately independent of the Room 3–5 completion controllers.
public sealed class AspirinTrialController2D : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private AspirinTrialSample2D reactionShelf;
    [SerializeField] private AspirinTrialSample2D resultShelf;
    [SerializeField] private AspirinTrialSample2D polishedShelf;
    [SerializeField] private AspirinTrialConveyor2D conveyor;
    [SerializeField] private AspirinTrialDock2D starterDock;
    [SerializeField] private AspirinTrialDock2D partnerDock;
    [SerializeField] private AspirinTrialHeater2D heater;
    [SerializeField] private TMP_Text noticeLabel;
    [SerializeField] private TMP_Text polishingNoticeLabel;
    [SerializeField] private TMP_Text qualityNoticeLabel;
    [SerializeField] private TMP_Text warmStatusLabel;
    [SerializeField] private AspirinTrialHandoffBelt2D starterBelt;
    [SerializeField] private AspirinTrialHandoffBelt2D preparedBelt;
    [SerializeField] private AspirinTrialHandoffBelt2D reactionBelt;
    [SerializeField] private AspirinTrialHandoffBelt2D crudeBelt;
    [SerializeField] private AspirinTrialHandoffBelt2D diagnosticBelt;
    [SerializeField] private AspirinTrialHandoffBelt2D finishedBelt;
    private PlayerController warmPlayer;

    public AspirinTrialState State { get; } = new AspirinTrialState();
    public string LastNotice { get; private set; } = string.Empty;
    public float PreparationMassGrams => State.PreparationMassGrams;
    public bool PreparationBalanceTared => State.IsPreparationBalanceTared;
    public bool PreparationFlaskDry => State.IsPreparationFlaskDry;
    public float MeasuredPartnerVolumeMl => State.MeasuredPartnerVolumeMl;
    public float PouredPartnerVolumeMl => State.PouredPartnerVolumeMl;
    public int CatalystDropCount => State.CatalystDropCount;
    public bool IsWaterAdded => State.IsWaterAdded;
    public AspirinTrialRinse CrudeFirstRinse => State.CurrentJar?.FirstRinse ?? AspirinTrialRinse.Unset;
    public bool IsActiveRoom
    {
        get
        {
            LevelProgressionManager progress = LevelProgressionManager.Instance;
            return isActiveAndEnabled && gameObject.scene.handle == SceneManager.GetActiveScene().handle &&
                progress?.State != null && progress.State.currentRoomId == "room6" &&
                progress.State.currentLevelId == "room6_level1";
        }
    }

    public event Action StateChanged;
    public event Action<AspirinTrialReaction> ReactionProduced;
    public event Action<AspirinTrialJar> ResultProduced;
    public event Action<AspirinTrialPolishedSample> PolishProduced;
    public event Action<AspirinTrialQualityObservation> QualityObserved;
    public event Action<string> NoticeChanged;
    public event Action<AspirinTrialStarter> StructureInspected;
    public event Action<AspirinTrialStarterCarrier> StarterDispatched;
    public event Action<AspirinTrialPreparedCharge> ChargePrepared;

    private void Awake()
    {
        // Older saved copies of this room still contain the former player-run
        // quality station. Hide it until the editor scene migration rebuilds.
        foreach (string name in new[] { "QualityCheck", "QualityCheckLabel",
            "QualityAnalyzerArtSlot", "QualityReferenceLabel" })
        {
            Transform legacy = transform.Find(name);
            if (legacy != null) legacy.gameObject.SetActive(false);
        }
        if (Application.isPlaying)
            AspirinTrialRoomBuilder2D.RefreshExistingWayfinding(
                transform.parent, transform);
    }

    private void Start()
    {
        // A committed older Room 6 scene can be opened before the editor
        // migration runs. Replace its analyzer trial in memory for this play
        // session; a newly built trial already has its preparation balance.
        if (Application.isPlaying && transform.parent != null &&
            transform.Find("PreparationBalance") == null)
            AspirinTrialRoomBuilder2D.Build(transform.parent);
    }

    public void Configure(AspirinTrialSample2D reaction, AspirinTrialSample2D result,
        AspirinTrialConveyor2D route, AspirinTrialDock2D starter,
        AspirinTrialDock2D partner, AspirinTrialHeater2D warming,
        AspirinTrialSample2D polished = null)
    {
        reactionShelf = reaction;
        resultShelf = result;
        polishedShelf = polished;
        conveyor = route;
        starterDock = starter;
        partnerDock = partner;
        heater = warming;
        Refresh();
    }

    public void ConfigureNotice(TMP_Text label)
    {
        noticeLabel = label;
        if (noticeLabel != null) noticeLabel.text = LastNotice;
    }
    public void ConfigureWorkupNotices(TMP_Text polishing, TMP_Text quality)
    {
        polishingNoticeLabel = polishing;
        qualityNoticeLabel = quality;
        RefreshWorkupNotices();
    }

    public void ConfigureWarmStatus(TMP_Text label)
    {
        warmStatusLabel = label;
        RefreshWarmStatus();
    }

    public void ConfigureHandoffs(AspirinTrialHandoffBelt2D starter,
        AspirinTrialHandoffBelt2D prepared,
        AspirinTrialHandoffBelt2D reaction,
        AspirinTrialHandoffBelt2D crude,
        AspirinTrialHandoffBelt2D diagnostic,
        AspirinTrialHandoffBelt2D finished)
    {
        starterBelt = starter;
        preparedBelt = prepared;
        reactionBelt = reaction;
        crudeBelt = crude;
        diagnosticBelt = diagnostic;
        finishedBelt = finished;
        Changed();
    }

    // Called by the visible belt when a sample starts moving or arrives.
    public void RefreshHandoffObjective() => Changed();

    private void Update()
    {
        AdvanceWarm(Time.deltaTime);
        AdvanceWorkupCooling(Time.deltaTime);
    }

    private void AdvanceWorkupCooling(float seconds)
    {
        if (!IsActiveRoom || State.WorkupStage != AspirinTrialWorkupStage.Cooling) return;
        State.TickWorkupCooling(seconds);
        if (State.WorkupStage != AspirinTrialWorkupStage.Cooled) return;
        Notice("The vessel is cloudy with formed crystals. Take it from the cooling tray to the filter.");
        Changed();
    }

    private void AdvanceWarm(float seconds)
    {
        if (!IsActiveRoom || State.WarmStage == ModeledWarmStage.Idle) return;
        if (InkDialogueController.Instance?.IsDialogueActive == true ||
            DialogueBoxUI.Instance?.IsOpen == true ||
            conveyor?.IsCameraBusy == true) return;
        if (warmPlayer == null) warmPlayer = FindAnyObjectByType<PlayerController>();
        if (warmPlayer != null && warmPlayer.IsMovementLocked) return;
        ModeledWarmStage previous = State.WarmStage;
        AspirinTrialReaction previousVial = State.CurrentReaction;
        State.TickWarm(seconds);
        if (!ReferenceEquals(previousVial, State.CurrentReaction))
        {
            FinishWarm();
            return;
        }
        if (previous != State.WarmStage)
        {
            Notice(State.WarmStage == ModeledWarmStage.Ready
                ? "Bath ready. Lift the vessel now, or park the heater and let residual warmth clear."
                : State.WarmStage == ModeledWarmStage.Prolonged
                    ? "The bath has stayed warm beyond the controlled window. Stop the run and inspect this trial."
                    : "Heater parked. The bath is still cooling around the vessel.");
            Changed();
        }
        else RefreshWarmStatus();
    }

    public string GetObjectiveOnEntry()
    {
        if (LevelProgressionManager.Instance?.IsLevelCleared("room6_level1") ?? false)
            return "The connected aspirin trial is complete. Review your journal or speak to Mentor.";
        if (State.CurrentStarterCarrier != null &&
            State.ReceivedPreparationCarrier == null && starterBelt != null &&
            !starterBelt.HasArrived(State.SelectionVersion))
            return "Station 1: Follow the dispatched starter on its belt to Station 2.";
        if (State.CurrentPreparedCharge != null &&
            State.LoadedSynthesisCharge == null && preparedBelt != null &&
            !preparedBelt.HasArrived(State.PreparationVersion))
            return "Station 2: Send the measured flask on its belt to Station 3.";
        if (State.CurrentReaction != null && State.FedReaction == null &&
            reactionBelt != null && !reactionBelt.HasArrived(State.RunVersion))
            return reactionBelt.HasSeenVersion(State.RunVersion)
                ? "Station 3: Follow the reaction vial on its belt to Station 4."
                : "Station 3: Send the current reaction vial to Station 4.";
        if (State.CurrentJar != null && !State.CurrentJar.HasRetainedCrystals)
            return ReferenceEquals(State.HeldResult, State.CurrentJar)
                ? "Station 6: Carry the diagnostic jar to Mentor for a check."
                : "Station 4: Take the no-solid result jar and carry it to Mentor.";
        if (State.CurrentJar != null && State.CurrentJar.HasRetainedCrystals &&
            State.FedPolishingJar == null && crudeBelt != null)
            return crudeBelt.HasArrived(State.SendVersion)
                ? "Station 5: Feed the arrived first-pass solid into the workup bench."
                : "Station 4: Collect, briefly cold-rinse, and send the crude solid to Station 5.";
        if (State.CurrentPolishedSample != null &&
            (State.CurrentPolishedSample.IsDry ||
             State.CurrentPolishedSample.Outcome == AspirinTrialPolishOutcome.NoCrystals))
            return ReferenceEquals(State.HeldPolishedSample, State.CurrentPolishedSample)
                ? "Station 6: Carry the current workup result to Mentor for her check."
                : "Station 6: Take the current result from Station 5's output shelf and carry it to Mentor.";
        switch (State.ActiveStation)
        {
            case 1:
                return "Station 1: Inspect and pick up a starter, then DISPATCH it to the preparation bench.";
            case 2:
                return "Station 2: Take the starter, tare the balance, weigh it, and load a clean, dry flask.";
            case 3:
                return "Station 3: Install bath and vessel, pour the measured liquid, add catalyst drops, then control the warm bath.";
            case 4:
                if (State.CurrentJar != null && !State.CurrentJar.HasRetainedCrystals)
                    return "Station 4: This route retained no solid. Take its jar to Mentor for a diagnosis, or reset the route.";
                if (State.CurrentJar != null)
                    return "Station 4: Collect the retained crude jar; it receives one brief cold rinse.";
                return "Station 4: Add ice water, fit filter paper, connect vacuum, then cool and filter to collect crude solid.";
            case 5:
                return "Station 5: Dissolve the crude solid with warm ethanol, cool it, then filter, choose rinse water, and dry.";
            default:
                return "Station 6: Present the result you carried to Mentor's table.";
        }
    }

    public bool DispatchStarter(AspirinTrialStarter value)
    {
        if (!IsActiveRoom) return false;
        bool sent = State.TryDispatchStarter(value, out string message);
        Notice(message); Changed();
        if (sent) StarterDispatched?.Invoke(State.CurrentStarterCarrier);
        return sent;
    }
    public bool PickStarterCandidate(AspirinTrialStarter value)
    {
        if (!IsActiveRoom) return false;
        bool picked = State.TryPickStarterCandidate(value, out string message);
        if (picked) InspectStructure(value);
        Notice(message); Changed(); return picked;
    }
    public bool ReturnStarterCandidate()
    {
        if (!IsActiveRoom) return false;
        bool returned = State.TryReturnStarterCandidate(out string message);
        Notice(message); Changed(); return returned;
    }
    public bool DispatchHeldStarter()
    {
        if (!IsActiveRoom) return false;
        bool dispatched = State.TryDispatchHeldStarter(out string message);
        Notice(message); Changed();
        if (dispatched) StarterDispatched?.Invoke(State.CurrentStarterCarrier);
        return dispatched;
    }
    public bool HoldStarterCarrier(AspirinTrialStarterCarrier carrier)
    {
        if (!IsActiveRoom) return false;
        bool held = State.TryHoldStarterCarrier(carrier, out string message);
        Notice(message); Changed(); return held;
    }
    public bool ReceiveStarterAtPreparation()
    {
        if (!IsActiveRoom) return false;
        bool received = State.TryReceiveStarterAtPreparation(out string message);
        Notice(message); Changed(); return received;
    }
    public bool TarePreparationBalance()
    {
        if (!IsActiveRoom) return false;
        bool tared = State.TryTarePreparationBalance(out string message);
        Notice(message); Changed(); return tared;
    }
    public bool AdjustChargeMass(float deltaGrams)
    {
        if (!IsActiveRoom) return false;
        bool changed = State.TryAdjustChargeMass(deltaGrams, out string message);
        if (!changed) Notice(message);
        Changed(); return changed;
    }
    public bool MarkPreparationFlaskWet()
    {
        if (!IsActiveRoom) return false;
        bool marked = State.TryMarkPreparationFlaskWet(out string message);
        Notice(message); Changed(); return marked;
    }
    public bool DryPreparationFlask()
    {
        if (!IsActiveRoom) return false;
        bool dried = State.TryDryPreparationFlask(out string message);
        Notice(message); Changed(); return dried;
    }
    public bool SealPreparedCharge()
    {
        if (!IsActiveRoom) return false;
        bool sealedCharge = State.TrySealPreparedCharge(out string message);
        Notice(message); Changed();
        if (sealedCharge) ChargePrepared?.Invoke(State.CurrentPreparedCharge);
        return sealedCharge;
    }
    public bool HoldPreparedCharge()
    {
        if (!IsActiveRoom) return false;
        bool held = State.TryHoldPreparedCharge(out string message);
        Notice(message); Changed(); return held;
    }
    public bool ResetPreparation()
    {
        if (!IsActiveRoom) return false;
        bool reset = State.TryResetPreparation(out string message);
        Notice(message); Changed(); return reset;
    }
    public bool FeedAnalyzer()
    {
        if (!IsActiveRoom) return false;
        bool fed = State.TryFeedAnalyzer(out string message);
        Notice(message); Changed(); return fed;
    }
    public bool SetSiteChoice(AspirinTrialSiteChoice value)
    {
        if (!IsActiveRoom) return false;
        bool needsRescan = State.CurrentDiagnosis != null &&
            State.SiteChoice != value;
        State.SetSiteChoice(value);
        if (needsRescan)
            Notice("Structure mark changed. Re-read the analyzer to save the new note; your physical batch remains current.");
        Changed(); return true;
    }
    public bool Analyze()
    {
        if (!IsActiveRoom) return false;
        bool analyzed = State.TryAnalyze(out string message);
        Notice(message); Changed();
        if (analyzed)
            GameAudioController.PlayCue(State.CurrentDiagnosis.IsAccurate
                ? GameAudioController.Cue.GentleSuccess : GameAudioController.Cue.GentleIncorrect);
        // Legacy analyzer copies may remain in unsaved scenes. The rebuilt
        // chamber no longer creates this interaction or uses its diagnosis.
        return analyzed;
    }
    public bool HoldDiagnosedCarrier()
    {
        if (!IsActiveRoom) return false;
        bool held = State.TryHoldDiagnosedCarrier(out string message);
        Notice(message); Changed(); return held;
    }
    public bool LoadSynthesis()
    {
        if (!IsActiveRoom) return false;
        bool loaded = State.TryLoadSynthesis(out string message);
        Notice(message); Changed(); return loaded;
    }
    public void ResetDispatch()
    {
        if (!IsActiveRoom) return;
        starterDock?.ResetDock();
        State.ResetDispatch();
        Notice("Starter and uncommitted rack choice reset. Pick a sample to dispatch.");
        Changed();
    }

    public bool SetStarter(AspirinTrialStarter value)
    {
        if (!IsActiveRoom) return false;
        State.SetStarter(value); Changed(); return true;
    }
    public bool SetPartner(AspirinTrialPartner value)
    {
        if (!IsActiveRoom) return false;
        bool changed = State.TrySetPartner(value, out string message);
        Notice(message); Changed(); return changed;
    }
    public bool SetHeater(bool docked)
    {
        if (!IsActiveRoom) return false;
        State.SetHeaterDocked(docked); Changed(); return true;
    }
    public void NotifyApparatusChanged() => Changed();
    public bool SetCatalyst(AspirinTrialCatalyst value)
    {
        if (!IsActiveRoom) return false;
        bool changed = State.TrySetCatalyst(value, out string message);
        if (changed) State.TryChargeCatalystDropper(out _);
        Notice(message); Changed(); return changed;
    }
    public bool SelectCatalystSource(AspirinTrialCatalyst value)
    {
        if (!IsActiveRoom) return false;
        bool changed = State.TrySetCatalyst(value, out string message);
        Notice(message); Changed(); return changed;
    }
    public bool ChargeCatalystDropper()
    {
        if (!IsActiveRoom) return false;
        bool charged = State.TryChargeCatalystDropper(out string message);
        Notice(message); Changed(); return charged;
    }
    public bool MeasurePartnerVolume(float deltaMl)
    {
        if (!IsActiveRoom) return false;
        bool measured = State.TryMeasurePartnerVolume(deltaMl, out string message);
        if (!measured) Notice(message);
        Changed(); return measured;
    }
    public bool DiscardMeasuredPartner()
    {
        if (!IsActiveRoom) return false;
        bool discarded = State.TryDiscardMeasuredPartner(out string message);
        Notice(message); Changed(); return discarded;
    }
    public bool PourPartner()
    {
        if (!IsActiveRoom) return false;
        bool poured = State.TryPourPartner(out string message);
        Notice(message); Changed();
        if (poured) GameAudioController.PlayCue(GameAudioController.Cue.LiquidPour);
        return poured;
    }
    public bool AddCatalystDrop()
    {
        if (!IsActiveRoom) return false;
        bool added = State.TryAddCatalystDrop(out string message);
        Notice(message); Changed();
        if (added) GameAudioController.PlayCue(GameAudioController.Cue.IngredientDrop);
        return added;
    }
    public bool AddWater()
    {
        if (!IsActiveRoom) return false;
        bool added = State.TryAddWater(out string message);
        Notice(message); Changed();
        if (added) GameAudioController.PlayCue(GameAudioController.Cue.LiquidPour);
        return added;
    }
    public bool RinseCrude(AspirinTrialRinse rinse)
    {
        if (!IsActiveRoom) return false;
        bool applied = State.TryRinseCrude(rinse, out string message);
        Notice(message); Changed();
        if (applied) ResultProduced?.Invoke(State.CurrentJar);
        return applied;
    }
    public bool SetCooling(AspirinTrialCooling value)
    {
        if (!IsActiveRoom) return false;
        State.SetCooling(value); Changed();
        GameAudioController.PlayCue(GameAudioController.Cue.LeverSwitch);
        return true;
    }
    public bool SetSeparation(AspirinTrialSeparation value)
    {
        if (!IsActiveRoom) return false;
        State.SetSeparation(value); Changed();
        GameAudioController.PlayCue(GameAudioController.Cue.LeverSwitch);
        return true;
    }
    public bool SetOutlet(AspirinTrialOutlet value)
    {
        if (!IsActiveRoom) return false;
        State.SetOutlet(value); Changed();
        GameAudioController.PlayCue(GameAudioController.Cue.LeverSwitch);
        return true;
    }
    public bool FitFilterPaper(AspirinTrialFilterPaper value)
    {
        if (!IsActiveRoom) return false;
        State.SetFilterPaper(value);
        Notice(value == AspirinTrialFilterPaper.Matching
            ? "The paper fits the first filter funnel without a visible gap."
            : value == AspirinTrialFilterPaper.Undersized
                ? "This paper leaves a visible gap in the first filter funnel. You can replace it before SEND."
                : "The first filter funnel has no paper fitted.");
        Changed();
        return true;
    }
    public bool ToggleFilterVacuum()
    {
        if (!IsActiveRoom) return false;
        State.SetVacuumConnected(!State.VacuumConnected);
        Notice(State.VacuumConnected
            ? "Vacuum line connected to the receiving flask."
            : "Vacuum line disconnected from the receiving flask.");
        Changed();
        return true;
    }

    public bool Run()
    {
        if (!IsActiveRoom) return false;
        bool ran = State.TryRun(out string message);
        Notice(message);
        Changed();
        if (ran) GameAudioController.PlayCue(GameAudioController.Cue.AspirinBathWarm);
        if (!ran && State.LoadedSynthesisCharge != null &&
                 State.Partner != AspirinTrialPartner.None)
        {
            LabmateMistakeTracker.Instance?.RecordMistake("room6_level1", "room6:condition");
            JournalManager.Instance?.AddHint("hint_room6_condition");
        }
        return ran;
    }

    public bool LiftVessel()
    {
        if (!IsActiveRoom) return false;
        bool lifted = State.TryLiftVessel(out string message);
        Notice(message);
        Changed();
        if (lifted) FinishWarm();
        return lifted;
    }

    public bool ParkHeater()
    {
        if (!IsActiveRoom) return false;
        bool parked = State.TryRemoveHeater(out string message);
        Notice(message);
        Changed();
        return parked;
    }

    private void FinishWarm()
    {
        AspirinTrialReaction vial = State.CurrentReaction;
        if (vial == null) return;
        Notice("The warm-bath run filled a reaction vial. Send it from the shelf to Station 4 on its belt.");
        Changed();
        ReactionProduced?.Invoke(vial);
        if (vial.Exposure == ModeledWarmExposure.Short ||
            vial.Exposure == ModeledWarmExposure.Prolonged)
            RecordMistake(vial.MistakeKey);
    }
    public bool HoldReaction(AspirinTrialReaction sample)
    {
        if (!IsActiveRoom) return false;
        bool held = State.TryHoldReaction(sample, out string message);
        Notice(message); Changed(); return held;
    }
    public bool Feed()
    {
        if (!IsActiveRoom) return false;
        bool fed = State.TryFeed(out string message);
        Notice(message); Changed(); return fed;
    }

    public bool ReceiveReactionAtIsolation(int runVersion)
    {
        if (!IsActiveRoom) return false;
        bool received = State.TryReceiveReactionFromBelt(runVersion,
            out string message);
        if (received)
        {
            Notice(message);
            Changed();
        }
        return received;
    }
    public bool Send()
    {
        if (!IsActiveRoom) return false;
        if (conveyor != null) return conveyor.Send();
        return FinishSend();
    }
    public bool FinishSend()
    {
        if (!IsActiveRoom) return false;
        bool sent = State.TrySend(out string message);
        Notice(message); Changed();
        if (sent) ResultProduced?.Invoke(State.CurrentJar);
        return sent;
    }
    public bool HoldResult(AspirinTrialJar sample)
    {
        if (!IsActiveRoom) return false;
        bool held = State.TryHoldResult(sample, out string message);
        Notice(message); Changed(); return held;
    }
    public bool FeedPolishing()
    {
        if (!IsActiveRoom) return false;
        bool fed = State.TryFeedPolishing(out string message);
        Notice(message); Changed(); return fed;
    }

    public bool FeedPolishingOrPickUp()
    {
        if (!IsActiveRoom) return false;
        if (ReferenceEquals(State.FedPolishingJar, State.CurrentJar) &&
            State.WorkupStage != AspirinTrialWorkupStage.Unloaded)
            return Workup(AspirinTrialWorkupAction.PickUp);
        return FeedPolishing();
    }

    public bool Workup(AspirinTrialWorkupAction action)
    {
        if (!IsActiveRoom) return false;
        bool done = State.TryWorkup(action, out string message);
        Notice(message);
        Changed();
        if (done && action == AspirinTrialWorkupAction.Filter)
            PolishProduced?.Invoke(State.CurrentPolishedSample);
        return done;
    }
    public bool ApplySelectedRinse()
    {
        if (!IsActiveRoom) return false;
        bool done = State.TryApplySelectedRinse(out string message);
        Notice(message);
        Changed();
        return done;
    }
    public bool SetRinse(AspirinTrialRinse value)
    {
        if (!IsActiveRoom) return false;
        State.SetRinse(value); Changed(); return true;
    }
    public bool SetSolvent(AspirinTrialSolvent value)
    {
        if (!IsActiveRoom) return false;
        State.SetSolvent(value); Changed(); return true;
    }
    public bool SetRecollection(AspirinTrialRecollection value)
    {
        if (!IsActiveRoom) return false;
        State.SetRecollection(value); Changed(); return true;
    }
    public bool Polish()
    {
        if (!IsActiveRoom) return false;
        bool ran = State.TryPolish(out string message);
        Notice(message); Changed();
        if (ran)
        {
            PolishProduced?.Invoke(State.CurrentPolishedSample);
            if (!string.IsNullOrEmpty(State.CurrentPolishedSample.MistakeKey))
                RecordMistake(State.CurrentPolishedSample.MistakeKey);
        }
        return ran;
    }
    public bool Dry()
    {
        if (!IsActiveRoom) return false;
        bool dried = State.TryDry(out string message);
        Notice(message); Changed(); return dried;
    }
    public bool CheckQualityAtMentor()
    {
        if (!IsActiveRoom) return false;
        bool checkedSample = State.TryInspectQuality(out _);
        if (checkedSample)
        {
            GameAudioController.PlayCue(State.CurrentQuality.Supportive
                ? GameAudioController.Cue.GentleSuccess : GameAudioController.Cue.GentleIncorrect);
            QualityObserved?.Invoke(State.CurrentQuality);
            if (!State.CurrentQuality.Supportive)
                RecordMistake(State.CurrentQuality.Pattern ==
                    AspirinTrialQualityPattern.NarrowShifted
                    ? "room6:partner_propanoic" :
                    !string.IsNullOrEmpty(State.CurrentQuality.SourceSample.MistakeKey)
                        ? State.CurrentQuality.SourceSample.MistakeKey : "room6:quality");
            Changed();
        }
        return checkedSample;
    }
    public bool HoldPolished(AspirinTrialPolishedSample sample)
    {
        if (!IsActiveRoom) return false;
        bool held = State.TryHoldPolished(sample, out string message);
        Notice(message); Changed(); return held;
    }
    public void InspectStructure(AspirinTrialStarter starter)
    {
        if (IsActiveRoom) StructureInspected?.Invoke(starter);
    }
    public void ResetRig()
    {
        if (!IsActiveRoom) return;
        starterDock?.ResetDock();
        partnerDock?.ResetDock();
        State.ResetRig();
        heater?.ResetToHome();
        foreach (AspirinTrialPushApparatus2D piece in
            GetComponentsInChildren<AspirinTrialPushApparatus2D>(true))
            piece.ResetToHome();
        Notice("Reaction rig reset. Pick a starter sample and set up another trial.");
        Changed();
    }
    public void ResetRoute()
    {
        if (!IsActiveRoom) return;
        State.ResetRoute();
        Notice("Conveyor route reset. The current reaction vial stays at the feed.");
        Changed();
    }
    public void Notice(string message)
    {
        LastNotice = message ?? string.Empty;
        if (noticeLabel != null) noticeLabel.text = LastNotice;
        RefreshWorkupNotices();
        NoticeChanged?.Invoke(LastNotice);
    }
    private void RefreshWorkupNotices()
    {
        if (polishingNoticeLabel != null)
            polishingNoticeLabel.text = State.ActiveStation == 5
                ? LastNotice : "Await the current crude first-pass jar at this bench.";
        if (qualityNoticeLabel != null)
            qualityNoticeLabel.text = State.ActiveStation == 6
                ? LastNotice : "Carry the final result from the output shelf to Mentor.";
    }
    private static void RecordMistake(string key)
    {
        LabmateMistakeTracker.Instance?.RecordMistake("room6_level1", key);
        JournalManager.Instance?.AddHint("hint_" + key.Replace(':', '_'));
    }
    private void Changed()
    {
        Refresh();
        StateChanged?.Invoke();
        if (!IsActiveRoom) return;
        JournalManager journal = JournalManager.Instance;
        string objective = GetObjectiveOnEntry();
        if (journal != null && journal.CurrentObjective != objective)
            journal.SetObjective(objective);
    }
    private void Refresh()
    {
        RefreshWarmStatus();
        RefreshWorkupNotices();
        reactionShelf?.Refresh();
        resultShelf?.Refresh();
        polishedShelf?.Refresh();
        conveyor?.Refresh();
    }

    private void RefreshWarmStatus()
    {
        if (warmStatusLabel == null) return;
        string status = State.WarmStage == ModeledWarmStage.Warming ? "WARMING · WAIT FOR READY" :
            State.WarmStage == ModeledWarmStage.Ready ? "READY · LIFT OR PARK HEATER" :
            State.WarmStage == ModeledWarmStage.Prolonged ? "PROLONGED · STOP AND INSPECT" :
            State.WarmStage == ModeledWarmStage.Cooling
                ? "COOLING · " + Mathf.CeilToInt(State.WarmCoolingRemainingSeconds) + "s" :
            State.CurrentReaction != null ? "VIAL READY · SEND TO STATION 4" :
            "BATH IDLE · LOAD REAGENTS";
        if (warmStatusLabel.text != status) warmStatusLabel.text = status;
    }
}
