using UnityEngine;
using UnityEngine.Events;

public class CombinedSampleAnalyzer : InteractableObject
{
    [Header("Submission Tables")]
    [SerializeField] private SampleSubmissionSlot areneSubmissionSlot;
    [SerializeField] private SampleSubmissionSlot hydroxylSubmissionSlot;
    [SerializeField]
    private SampleSubmissionSlot carboxylicAcidSubmissionSlot;

    [Header("Correct Reference Samples")]
    [SerializeField]
    private string correctAreneSampleId = "methylbenzene";
    [SerializeField]
    private string correctHydroxylSampleId = "isopropanol";
    [SerializeField]
    private string correctCarboxylicAcidSampleId = "ethanoic_acid";

    [Header("Progression")]
    [SerializeField] private string levelId = "room2_level3";

    [Header("Feedback")]
    [TextArea(2, 5)]
    [SerializeField]
    private string noSamplesMessage =
        "Analysis cannot begin.\n\n" +
        "Submit one reference sample to each of the three tables.";

    [TextArea(2, 5)]
    [SerializeField]
    private string missingAreneMessage =
        "Analysis incomplete.\n\n" +
        "The arene reference table is empty.";

    [TextArea(2, 5)]
    [SerializeField]
    private string missingHydroxylMessage =
        "Analysis incomplete.\n\n" +
        "The hydroxyl reference table is empty.";

    [TextArea(2, 5)]
    [SerializeField]
    private string missingCarboxylicAcidMessage =
        "Analysis incomplete.\n\n" +
        "The carboxylic acid reference table is empty.";

    [TextArea(2, 5)]
    [SerializeField]
    private string incorrectAreneMessage =
        "Arene pattern mismatch.\n\n" +
        "A carbon ring alone is not enough. Compare its bonding pattern " +
        "with the aromatic ring in salicylic acid.";

    [TextArea(2, 5)]
    [SerializeField]
    private string incorrectHydroxylMessage =
        "Hydroxyl pattern mismatch.\n\n" +
        "Find a reference containing -OH, then compare where that group " +
        "is attached in salicylic acid.";

    [TextArea(2, 5)]
    [SerializeField]
    private string incorrectCarboxylicAcidMessage =
        "Carboxylic acid pattern mismatch.\n\n" +
        "Look for C=O and -OH attached to the same carbon.";

    [TextArea(2, 7)]
    [SerializeField]
    private string successMessage =
        "Analysis complete.\n\n" +
        "Salicylic acid contains an arene ring, a hydroxyl group, and a " +
        "carboxylic acid group. Its -OH is bonded directly to the arene, " +
        "so that hydroxyl is phenolic rather than an alcohol group.";

    [Header("World Response")]
    [SerializeField] private AnalyzerVisualState analyzerVisualState;
    [SerializeField] private Room2CombinedAnalysisVisual2D combinedVisualState;

    [Header("Completion Event")]
    [Tooltip(
        "Connect GateToEsterification, objective updates, effects, " +
        "or other completion responses here."
    )]
    [SerializeField] private UnityEvent onAnalysisCompleted;

    private bool isSolved;

    public override void Interact(InteractionUI interactionUI)
    {
        if (isSolved)
        {
            ShowInfo(
                interactionUI,
                "The Salicylic Acid analysis has already been completed."
            );
            return;
        }

        if (areneSubmissionSlot == null ||
            hydroxylSubmissionSlot == null ||
            carboxylicAcidSubmissionSlot == null)
        {
            Debug.LogWarning(
                $"{gameObject.name}: Submission slot references are missing."
            );
            ShowInfo(interactionUI, "Analyzer setup is incomplete.");
            return;
        }

        bool hasArene = areneSubmissionSlot.HasSubmittedSample();
        bool hasHydroxyl = hydroxylSubmissionSlot.HasSubmittedSample();
        bool hasCarboxylicAcid =
            carboxylicAcidSubmissionSlot.HasSubmittedSample();

        if (!hasArene && !hasHydroxyl && !hasCarboxylicAcid)
        {
            ShowInfo(interactionUI, noSamplesMessage);
            return;
        }

        if (!hasArene)
        {
            ShowInfo(interactionUI, missingAreneMessage);
            return;
        }

        if (!hasHydroxyl)
        {
            ShowInfo(interactionUI, missingHydroxylMessage);
            return;
        }

        if (!hasCarboxylicAcid)
        {
            ShowInfo(interactionUI, missingCarboxylicAcidMessage);
            return;
        }

        MoleculeSample areneSample = areneSubmissionSlot.SubmittedSample;
        MoleculeSample hydroxylSample =
            hydroxylSubmissionSlot.SubmittedSample;
        MoleculeSample carboxylicAcidSample =
            carboxylicAcidSubmissionSlot.SubmittedSample;

        if (areneSample.SampleId != correctAreneSampleId)
        {
            FailAnalysis(
                $"salicylic:arene:{areneSample.SampleId}",
                incorrectAreneMessage);
            return;
        }

        if (hydroxylSample.SampleId != correctHydroxylSampleId)
        {
            FailAnalysis(
                $"salicylic:hydroxyl:{hydroxylSample.SampleId}",
                incorrectHydroxylMessage);
            return;
        }

        if (carboxylicAcidSample.SampleId !=
            correctCarboxylicAcidSampleId)
        {
            FailAnalysis(
                "salicylic:carboxylic_acid:" +
                carboxylicAcidSample.SampleId,
                incorrectCarboxylicAcidMessage);
            return;
        }

        CompleteAnalysis();
    }

    private void FailAnalysis(string mistakeKey, string message)
    {
        if (combinedVisualState != null)
            combinedVisualState.PresentFailure();
        RecordMistake(mistakeKey);
        ShowFailure(message);
        ResetSubmissionSlots();
    }

    private void RecordMistake(string mistakeKey)
    {
        if (LabmateMistakeTracker.Instance == null ||
            string.IsNullOrWhiteSpace(levelId))
        {
            return;
        }

        LabmateMistakeTracker.Instance.RecordMistake(levelId, mistakeKey);
    }

    private void CompleteAnalysis()
    {
        isSolved = true;

        if (combinedVisualState != null)
            combinedVisualState.PresentSuccess();

        if (analyzerVisualState != null)
        {
            analyzerVisualState.SetActiveVisual();
        }

        if (combinedVisualState != null)
            GameAudioController.PlayCue(GameAudioController.Cue.GentleSuccess);
        else ShowSuccess(successMessage);

        if (!string.IsNullOrWhiteSpace(levelId))
        {
            if (LevelProgressionManager.Instance != null)
            {
                LevelProgressionManager.Instance.CompleteLevel(levelId);
            }
            else
            {
                Debug.LogWarning(
                    "LevelProgressionManager is missing. " +
                    "The level was not marked complete."
                );
            }
        }

        onAnalysisCompleted?.Invoke();
        Debug.Log($"Combined sample analysis completed: {levelId}");
    }

    private void ShowSuccess(string message)
    {
        if (FeedbackPopupUI.Instance != null)
        {
            FeedbackPopupUI.Instance.ShowSuccess(message);
        }
        else if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(message);
        }
        else
        {
            Debug.LogWarning(message);
        }
    }

    private void ShowFailure(string message)
    {
        if (combinedVisualState != null && DialogueBoxUI.Instance != null)
        {
            GameAudioController.PlayCue(GameAudioController.Cue.GentleIncorrect);
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        }
        else if (FeedbackPopupUI.Instance != null)
        {
            FeedbackPopupUI.Instance.ShowFailure(message);
        }
        else if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(message);
        }
        else
        {
            Debug.LogWarning(message);
        }
    }

    private void ShowInfo(
        InteractionUI interactionUI,
        string message)
    {
        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(message);
        }
        else if (interactionUI != null)
        {
            interactionUI.ShowMessage(message);
        }
        else
        {
            Debug.LogWarning(message);
        }
    }

    private void ResetSubmissionSlots()
    {
        areneSubmissionSlot.ClearSubmittedSample();
        hydroxylSubmissionSlot.ClearSubmittedSample();
        carboxylicAcidSubmissionSlot.ClearSubmittedSample();
        Debug.Log("Salicylic Acid Analyzer: submission slots reset.");
    }
}
