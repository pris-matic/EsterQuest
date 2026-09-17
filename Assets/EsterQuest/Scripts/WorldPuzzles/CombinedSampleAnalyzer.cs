using UnityEngine;
using UnityEngine.Events;

public class CombinedSampleAnalyzer : InteractableObject
{
    [Header("Submission Tables")]
    [SerializeField] private SampleSubmissionSlot firstSubmissionSlot;
    [SerializeField] private SampleSubmissionSlot secondSubmissionSlot;

    [Header("Correct Samples")]
    [SerializeField] private string correctFirstSampleId = "phenol";
    [SerializeField]
    private string correctSecondSampleId =
        "benzoic_acid";

    [Header("Progression")]
    [SerializeField] private string levelId = "room2_level3";

    [Header("Feedback")]
    [TextArea(2, 5)]
    [SerializeField]
    private string noSamplesMessage =
        "Analysis cannot begin.\n\n" +
        "Submit a possible phenolic hydroxyl sample and a possible " +
        "carboxylic acid sample before using the analyzer.";

    [TextArea(2, 5)]
    [SerializeField]
    private string missingFirstSampleMessage =
        "Analysis incomplete.\n\n" +
        "The phenolic hydroxyl input is empty. " +
        "Submit a sample with –OH attached directly to an aromatic ring.";

    [TextArea(2, 5)]
    [SerializeField]
    private string missingSecondSampleMessage =
        "Analysis incomplete.\n\n" +
        "The carboxylic acid input is empty. " +
        "Submit a sample containing –COOH.";

    [TextArea(2, 5)]
    [SerializeField]
    private string firstCorrectOnlyMessage =
        "Partial pattern detected.\n\n" +
        "The first sample is correct, but the submitted second sample does not match –COOH.";

    [TextArea(2, 5)]
    [SerializeField]
    private string secondCorrectOnlyMessage =
        "Partial pattern detected.\n\n" +
        "The second sample is correct, but the submitted first sample does not have –OH attached directly " +
        "to an aromatic ring.";

    [TextArea(2, 5)]
    [SerializeField]
    private string bothIncorrectMessage =
        "Analysis mismatch.\n\n" +
        "The submitted samples do not provide the functional-group " +
        "patterns found in salicylic acid.";

    [TextArea(2, 6)]
    [SerializeField]
    private string successMessage =
        "Analysis complete.\n\n" +
        "Salicylic acid contains a phenolic hydroxyl group, with –OH " +
        "attached directly to an aromatic ring, and a carboxylic acid " +
        "group, –COOH.";

    [Header("World Response")]
    [SerializeField] private AnalyzerVisualState analyzerVisualState;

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

        if (firstSubmissionSlot == null ||
            secondSubmissionSlot == null)
        {
            Debug.LogWarning(
                $"{gameObject.name}: Submission slot references are missing."
            );

            ShowInfo(
                interactionUI,
                "Analyzer setup is incomplete."
            );

            return;
        }

        bool hasFirstSample =
            firstSubmissionSlot.HasSubmittedSample();

        bool hasSecondSample =
            secondSubmissionSlot.HasSubmittedSample();

        if (!hasFirstSample && !hasSecondSample)
        {
            ShowInfo(interactionUI, noSamplesMessage);
            return;
        }

        if (!hasFirstSample)
        {
            ShowInfo(interactionUI, missingFirstSampleMessage);
            return;
        }

        if (!hasSecondSample)
        {
            ShowInfo(interactionUI, missingSecondSampleMessage);
            return;
        }

        MoleculeSample firstSample =
            firstSubmissionSlot.SubmittedSample;

        MoleculeSample secondSample =
            secondSubmissionSlot.SubmittedSample;

        bool firstIsCorrect =
            firstSample.SampleId == correctFirstSampleId;

        bool secondIsCorrect =
            secondSample.SampleId ==
            correctSecondSampleId;

        if (firstIsCorrect && secondIsCorrect)
        {
            CompleteAnalysis();
            return;
        }

        if (firstIsCorrect)
        {
            RecordMistake(
                $"salicylic:second_slot:{secondSample.SampleId}");
            ShowFailure(firstCorrectOnlyMessage);
            ResetSubmissionSlots();
            return;
        }

        if (secondIsCorrect)
        {
            RecordMistake(
                $"salicylic:first_slot:{firstSample.SampleId}");
            ShowFailure(secondCorrectOnlyMessage);
            ResetSubmissionSlots();
            return;
        }

        RecordMistake(
            $"salicylic:both_slots:{firstSample.SampleId}:" +
            secondSample.SampleId);
        ShowFailure(bothIncorrectMessage);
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

        if (analyzerVisualState != null)
        {
            analyzerVisualState.SetActiveVisual();
        }

        ShowSuccess(successMessage);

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

        onAnalysisCompleted?.Invoke();

        Debug.Log(
            $"Combined sample analysis completed: {levelId}"
        );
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
        if (FeedbackPopupUI.Instance != null)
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
        string message
    )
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
        if (firstSubmissionSlot != null)
        {
            firstSubmissionSlot.ClearSubmittedSample();
        }

        if (secondSubmissionSlot != null)
        {
            secondSubmissionSlot.ClearSubmittedSample();
        }

        Debug.Log("Salicylic Acid Analyzer: submission slots reset.");
    }
}
