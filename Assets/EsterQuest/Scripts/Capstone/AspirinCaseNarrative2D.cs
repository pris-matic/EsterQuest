using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinCaseNarrative2D : MonoBehaviour
{
    [SerializeField] private AspirinCaseController2D controller;
    [SerializeField] private NpcInkInteractable mentor;

    private AspirinCaseController2D subscribedController;
    private InkDialogueController activeDialogue;
    private bool successDialoguePending;
    private bool endingAnnounced;
    private bool arrivalRecorded;
    private bool mentorIntroductionResolved;

    public string LastDialogueKnot { get; private set; }
    public event Action SuccessDialogueFinished;

    public void Configure(AspirinCaseController2D caseController, NpcInkInteractable reviewer)
    {
        DetachController();
        controller = caseController;
        mentor = reviewer;
        AttachController();
    }

    private void OnEnable() { AttachController(); }

    private void OnDisable()
    {
        DetachController();
        DetachDialogue();
    }

    private void OnDestroy()
    {
        DetachController();
        DetachDialogue();
    }

    private void Update()
    {
        if (!IsActiveRoom) return;
        if (!arrivalRecorded) RecordArrival();

        // The automatic introduction owns Mentor's first conversation. Once it
        // closes, ordinary interaction should give the short goal reminder.
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (!mentorIntroductionResolved && mentor != null && dialogue != null &&
            dialogue.HasPlayedAutomaticDialogue("mentor_room6_intro_once") &&
            !dialogue.IsDialogueActive)
        {
            mentor.SetDialogueKnot("mentor_room6_reminder");
            mentorIntroductionResolved = true;
        }
    }

    private bool IsActiveRoom
    {
        get
        {
            LevelProgressionManager progress = LevelProgressionManager.Instance;
            return SceneManager.GetActiveScene().handle == gameObject.scene.handle &&
                progress?.State != null && progress.State.currentRoomId == "room6" &&
                progress.State.currentLevelId == "room6_level1";
        }
    }

    private void RecordArrival()
    {
        if (!IsActiveRoom || JournalManager.Instance == null) return;
        JournalManager.Instance.AddDiscovery("progress_room6_arrival");
        arrivalRecorded = true;
    }

    private void AttachController()
    {
        if (controller == null || subscribedController == controller) return;
        DetachController();
        subscribedController = controller;
        subscribedController.Reviewed += OnReviewed;
        subscribedController.EvidenceInspected += OnEvidenceInspected;
    }

    private void DetachController()
    {
        if (subscribedController == null) return;
        subscribedController.Reviewed -= OnReviewed;
        subscribedController.EvidenceInspected -= OnEvidenceInspected;
        subscribedController = null;
    }

    private void OnEvidenceInspected(AspirinEvidenceStation station)
    {
        if (station == AspirinEvidenceStation.Structure)
            JournalManager.Instance?.AddDiscovery("disc_room6_case");
    }

    private void OnReviewed(AspirinCaseReview review)
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle) return;
        LastDialogueKnot = KnotFor(review);
        if (review.Status == AspirinReviewStatus.Incomplete)
        {
            JournalManager.Instance?.SetObjective("Choose a record at the " +
                review.Station.ToString().ToLowerInvariant() + " evidence station.");
            BeginMentorDialogue(LastDialogueKnot, false);
            return;
        }

        if (review.Status == AspirinReviewStatus.Wrong)
        {
            string category = review.Station.ToString().ToLowerInvariant();
            LabmateMistakeTracker.Instance?.RecordMistake("room6_level1", "room6:" + category);
            JournalManager.Instance?.AddHint("hint_room6_" + category);
            JournalManager.Instance?.SetObjective("Revise the " + category +
                " record, then present the case again.");
            BeginMentorDialogue(LastDialogueKnot, false);
            return;
        }

        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (progress == null || progress.IsLevelCleared("room6_level1")) return;
        progress.CompleteLevel("room6_level1");
        JournalManager.Instance?.SetObjective(
            "The aspirin case is complete. Talk with Mentor or review your journal.");
        successDialoguePending = true;
        if (mentor == null || InkDialogueController.Instance == null)
        {
            FinishSuccessDialogue();
            return;
        }
        if (!BeginMentorDialogue(LastDialogueKnot, true))
            StartCoroutine(WaitToBeginSuccessDialogue());
    }

    private IEnumerator WaitToBeginSuccessDialogue()
    {
        int remainingFrames = 120;
        while (successDialoguePending && remainingFrames-- > 0)
        {
            yield return null;
            if (BeginMentorDialogue(LastDialogueKnot, true)) yield break;
        }
        FinishSuccessDialogue();
    }

    private bool BeginMentorDialogue(string knot, bool isSuccess)
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (mentor == null || dialogue == null || dialogue.IsDialogueActive) return false;
        DetachDialogue();
        activeDialogue = dialogue;
        activeDialogue.DialogueEnded += OnDialogueEnded;
        mentor.SetDialogueKnot(knot);
        if (mentor.BeginConversation()) return true;
        DetachDialogue();
        mentor.SetDialogueKnot("mentor_room6_reminder");
        return false;
    }

    private void OnDialogueEnded()
    {
        DetachDialogue();
        mentor?.SetDialogueKnot("mentor_room6_reminder");
        if (successDialoguePending) FinishSuccessDialogue();
    }

    private void DetachDialogue()
    {
        if (activeDialogue == null) return;
        activeDialogue.DialogueEnded -= OnDialogueEnded;
        activeDialogue = null;
    }

    private void FinishSuccessDialogue()
    {
        successDialoguePending = false;
        if (endingAnnounced) return;
        endingAnnounced = true;
        SuccessDialogueFinished?.Invoke();
    }

    public static string KnotFor(AspirinCaseReview review)
    {
        if (review.Status == AspirinReviewStatus.Accepted) return "mentor_room6_success";
        if (review.Status == AspirinReviewStatus.Incomplete)
            return "mentor_room6_missing_" + review.Station.ToString().ToLowerInvariant();
        switch (review.Choice)
        {
            case AspirinEvidenceChoice.StructureCrudeAspirin:
                return "mentor_room6_structure_crude";
            case AspirinEvidenceChoice.StructureSalicylicAcid:
                return "mentor_room6_structure_salicylic";
            case AspirinEvidenceChoice.StructureMethylSalicylate:
                return "mentor_room6_structure_methyl_salicylate";
            case AspirinEvidenceChoice.ReactionFischerWater:
                return "mentor_room6_reaction_fischer";
            case AspirinEvidenceChoice.ReactionWrongDonor:
                return "mentor_room6_reaction_donor";
            case AspirinEvidenceChoice.ReactionMissingConditions:
                return "mentor_room6_reaction_conditions";
            case AspirinEvidenceChoice.IsolationFilterFirst:
                return "mentor_room6_isolation_filter_first";
            case AspirinEvidenceChoice.IsolationFiltrate:
                return "mentor_room6_isolation_filtrate";
            case AspirinEvidenceChoice.IsolationAppearanceMeansPure:
                return "mentor_room6_isolation_appearance";
            case AspirinEvidenceChoice.ApplicationSameAsSalicylic:
                return "mentor_room6_application_same";
            case AspirinEvidenceChoice.ApplicationScentProof:
                return "mentor_room6_application_scent";
            case AspirinEvidenceChoice.ApplicationReadyForPatients:
                return "mentor_room6_application_patients";
            default:
                return "mentor_room6_cross_station";
        }
    }
}
