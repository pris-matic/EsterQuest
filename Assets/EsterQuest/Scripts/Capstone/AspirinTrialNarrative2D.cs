using System;
using UnityEngine;

// The physical trial determines completion; Mentor explains the observed result.
public sealed class AspirinTrialNarrative2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D trial;
    [SerializeField] private NpcInkInteractable mentor;
    private InkDialogueController activeDialogue;
    private bool successDialoguePending;
    private bool endingAnnounced;
    private bool arrivalRecorded;
    private bool introductionResolved;

    public string LastDialogueKnot { get; private set; }
    public bool CanReplayCompletedReview =>
        LevelProgressionManager.Instance?.IsLevelCleared("room6_level1") == true &&
        trial != null && trial.State.CurrentStarterCarrier == null &&
        trial.State.HeldStarterCandidate == AspirinTrialStarter.None;
    public event Action SuccessDialogueFinished;

    public void Configure(AspirinTrialController2D controller, NpcInkInteractable reviewer)
    {
        DetachTrial(); trial = controller; mentor = reviewer; AttachTrial();
    }
    private void OnEnable() => AttachTrial();
    private void OnDisable() { DetachTrial(); DetachDialogue(); }
    private void OnDestroy() { DetachTrial(); DetachDialogue(); }

    private void Update()
    {
        if (trial == null || !trial.IsActiveRoom) return;
        if (!arrivalRecorded && JournalManager.Instance != null)
        {
            JournalManager.Instance.AddDiscovery("progress_room6_arrival");
            arrivalRecorded = true;
        }
        InkDialogueController ink = InkDialogueController.Instance;
        if (!introductionResolved && mentor != null && ink != null &&
            ink.HasPlayedAutomaticDialogue("mentor_room6_intro_once") &&
            !ink.IsDialogueActive)
        {
            mentor.SetDialogueKnot("mentor_room6_reminder");
            introductionResolved = true;
        }
    }

    public AspirinTrialReview Present()
    {
        if (trial == null || !trial.IsActiveRoom) return null;
        // Mentor performs the qualitative check when the player hands over
        // the current dry sample. There is no separate player-operated analyzer.
        if (trial.State.CurrentQuality == null)
            trial.CheckQualityAtMentor();
        AspirinTrialReview review = trial.State.Review();
        // Scene reentry resets the in-room sample, but a completed physical
        // handoff remains recorded in progression. Let Mentor finish or replay
        // the explanation when no new trial is underway.
        if (review.Status == AspirinTrialReviewStatus.MissingSample &&
            CanReplayCompletedReview)
            review = new AspirinTrialReview(AspirinTrialReviewStatus.Accepted,
                null, null, null, null, string.Empty,
                "This trial was already completed. Mentor can review its recorded result.");
        LastDialogueKnot = KnotFor(review);
        if (review.Accepted)
        {
            // Review owns the sampled evidence. The jar leaves the player's
            // hands as soon as Mentor accepts it, including when dialogue is
            // interrupted or the completed explanation is replayed.
            trial.State.HandAcceptedSampleToMentor(review.PolishedSample);
            if (!LevelProgressionManager.Instance.IsLevelCleared("room6_level1"))
                LevelProgressionManager.Instance.CompleteLevel("room6_level1");
            JournalManager.Instance?.SetObjective(
                "The connected aspirin trial is complete. Review the result with Mentor or in your journal.");
        }
        else if (review.Status != AspirinTrialReviewStatus.MissingSample)
            RecordMistake(review.MistakeKey);
        if (!StartMentor(LastDialogueKnot, review.Accepted))
            trial.Notice(review.Observation);
        return review;
    }

    private void OnDialogueEnded()
    {
        bool announceEnding = successDialoguePending &&
            activeDialogue != null && activeDialogue.LastDialogueCompletedNaturally;
        DetachDialogue();
        mentor?.SetDialogueKnot("mentor_room6_reminder");
        successDialoguePending = false;
        if (!announceEnding || trial == null || !trial.IsActiveRoom) return;
        if (endingAnnounced) return;
        endingAnnounced = true;
        SuccessDialogueFinished?.Invoke();
    }

    private bool StartMentor(string knot, bool successfulResult)
    {
        InkDialogueController ink = InkDialogueController.Instance;
        if (mentor == null || ink == null || ink.IsDialogueActive) return false;
        DetachDialogue();
        activeDialogue = ink;
        successDialoguePending = successfulResult;
        activeDialogue.DialogueEnded += OnDialogueEnded;
        mentor.SetDialogueKnot(knot);
        if (mentor.BeginConversation()) return true;
        successDialoguePending = false;
        DetachDialogue();
        mentor.SetDialogueKnot("mentor_room6_reminder");
        return false;
    }
    private void AttachTrial()
    {
        if (trial == null) return;
        trial.StructureInspected -= OnStructureInspected;
        trial.StarterDispatched -= OnStarterDispatched;
        trial.ChargePrepared -= OnChargePrepared;
        trial.ReactionProduced -= OnReactionProduced;
        trial.ResultProduced -= OnResultProduced;
        trial.PolishProduced -= OnPolishProduced;
        trial.QualityObserved -= OnQualityObserved;
        trial.StructureInspected += OnStructureInspected;
        trial.StarterDispatched += OnStarterDispatched;
        trial.ChargePrepared += OnChargePrepared;
        trial.ReactionProduced += OnReactionProduced;
        trial.ResultProduced += OnResultProduced;
        trial.PolishProduced += OnPolishProduced;
        trial.QualityObserved += OnQualityObserved;
    }
    private void DetachTrial()
    {
        if (trial == null) return;
        trial.StructureInspected -= OnStructureInspected;
        trial.StarterDispatched -= OnStarterDispatched;
        trial.ChargePrepared -= OnChargePrepared;
        trial.ReactionProduced -= OnReactionProduced;
        trial.ResultProduced -= OnResultProduced;
        trial.PolishProduced -= OnPolishProduced;
        trial.QualityObserved -= OnQualityObserved;
    }
    private void DetachDialogue()
    {
        if (activeDialogue != null)
            activeDialogue.DialogueEnded -= OnDialogueEnded;
        activeDialogue = null;
    }
    private void OnStructureInspected(AspirinTrialStarter value)
    {
        if (trial.IsActiveRoom)
            JournalManager.Instance?.AddDiscovery("disc_room6_case");
    }
    private void OnStarterDispatched(AspirinTrialStarterCarrier carrier)
    {
        if (trial.IsActiveRoom && carrier != null)
            JournalManager.Instance?.AddDiscovery("disc_room6_dispatch");
    }
    private void OnChargePrepared(AspirinTrialPreparedCharge charge)
    {
        if (trial.IsActiveRoom && charge != null)
            JournalManager.Instance?.AddDiscovery("disc_room6_prepared_charge");
    }
    private void OnReactionProduced(AspirinTrialReaction reaction)
    {
        if (trial.IsActiveRoom)
            JournalManager.Instance?.AddDiscovery("disc_room6_reaction");
    }
    private void OnResultProduced(AspirinTrialJar jar)
    {
        if (trial.IsActiveRoom)
            JournalManager.Instance?.AddDiscovery("disc_room6_isolation");
    }
    private void OnPolishProduced(AspirinTrialPolishedSample sample)
    {
        if (trial.IsActiveRoom && sample != null)
            JournalManager.Instance?.AddDiscovery("disc_room6_polish");
    }
    private void OnQualityObserved(AspirinTrialQualityObservation observation)
    {
        if (trial.IsActiveRoom)
            JournalManager.Instance?.AddDiscovery("disc_room6_quality");
    }
    private static string KnotFor(AspirinTrialReview review)
    {
        if (review == null || review.Status == AspirinTrialReviewStatus.MissingSample)
            return "mentor_room6_missing_sample";
        if (review.Accepted) return "mentor_room6_success";
        if (review.Status == AspirinTrialReviewStatus.WrongReaction)
        {
            switch (review.MistakeKey)
            {
                case "room6:starter_benzoic": return "mentor_room6_starter_benzoic";
                case "room6:starter_methyl_salicylate": return "mentor_room6_starter_methyl_salicylate";
                case "room6:starter_phenol": return "mentor_room6_starter_phenol";
                case "room6:partner_propanoic": return "mentor_room6_wrong_acyl";
                case "room6:starter": return "mentor_room6_wrong_starter";
                case "room6:condition": return "mentor_room6_missing_condition";
                default: return "mentor_room6_wrong_partner";
            }
        }
        if (review.Status == AspirinTrialReviewStatus.IncompleteWarm)
            return "mentor_room6_short_warm";
        if (review.Status == AspirinTrialReviewStatus.ProlongedWarm)
            return "mentor_room6_prolonged_warm";
        if (review.Jar != null &&
            review.Jar.Outcome == AspirinTrialJarOutcome.NonTargetResult)
            return "mentor_room6_non_target_downstream";
        if (review.Status == AspirinTrialReviewStatus.ReagentLimited)
            return "mentor_room6_reagent_limited";
        if (review.Status == AspirinTrialReviewStatus.InsufficientSample)
            return "mentor_room6_insufficient_sample";
        if (review.Jar == null) return "mentor_room6_crude_vial";
        if (review.Jar.Outcome == AspirinTrialJarOutcome.DistillationNoCrystals)
            return "mentor_room6_distillation";
        if (review.Jar.Outcome == AspirinTrialJarOutcome.AspirinInFiltrate)
            return "mentor_room6_filtrate";
        if (review.Jar.Outcome == AspirinTrialJarOutcome.FilterGapLoss)
            return "mentor_room6_filter_gap";
        if (review.Jar.Outcome == AspirinTrialJarOutcome.NonTargetResult)
            return "mentor_room6_non_target_downstream";
        if (review.Status == AspirinTrialReviewStatus.MissingPolish)
            return "mentor_room6_first_pass";
        if (review.Status == AspirinTrialReviewStatus.WetSample)
            return "mentor_room6_wet_sample";
        if (review.Status == AspirinTrialReviewStatus.MissingQuality)
            return "mentor_room6_quality_missing";
        if (review.Status == AspirinTrialReviewStatus.WrongQuality)
            return "mentor_room6_broad_range";
        if (review.Status == AspirinTrialReviewStatus.WrongPolish)
            return review.PolishedSample?.Outcome == AspirinTrialPolishOutcome.LowYield
                ? "mentor_room6_low_yield" :
                review.PolishedSample?.Outcome == AspirinTrialPolishOutcome.NoCrystals
                    ? "mentor_room6_no_crystals" : "mentor_room6_incomplete_polish";
        return "mentor_room6_early_filtration";
    }
    private static void RecordMistake(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        LabmateMistakeTracker.Instance?.RecordMistake("room6_level1", key);
        JournalManager.Instance?.AddHint("hint_" + key.Replace(':', '_'));
    }
}
