using UnityEngine;

public class SampleSubmissionSlot : InteractableObject
{
    [Header("Submission Slot")]
    [Tooltip("A readable name for this table or station.")]
    [SerializeField]
    private string stationDisplayName =
        "Submission Station";

    [Header("Room 2 analyzer face")]
    [SerializeField] private Room2AnalyzerFace2D analyzerFace;
    [SerializeField] private Room2CombinedAnalysisVisual2D combinedVisualState;

    public MoleculeSample SubmittedSample { get; private set; }

    public bool HasSubmittedSample()
    {
        return SubmittedSample != null;
    }

    public void ClearSubmittedSample()
    {
        SubmittedSample = null;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (combinedVisualState != null && combinedVisualState.IsSolved)
        {
            ShowMessage(interactionUI,
                "This combined analysis is complete. The matched samples are recorded.");
            return;
        }

        if (PuzzleSelectionManager.Instance == null)
        {
            ShowMessage(
                interactionUI,
                "Selection system is unavailable."
            );

            return;
        }

        if (!PuzzleSelectionManager.Instance.HasSelection())
        {
            ShowMessage(
                interactionUI,
                $"Select a sample before using the {stationDisplayName}."
            );

            return;
        }

        MoleculeSample selectedSample =
            PuzzleSelectionManager.Instance.SelectedObject
                .GetComponent<MoleculeSample>();

        if (selectedSample == null)
        {
            ShowMessage(
                interactionUI,
                "The selected object is not a valid molecular sample."
            );

            return;
        }

        if (combinedVisualState != null)
            combinedVisualState.BeginRetry();
        SubmittedSample = selectedSample;
        if (analyzerFace != null)
            analyzerFace.ShowSubmitted(selectedSample.SampleId,
                selectedSample.SampleDisplayName);

        PuzzleSelectionManager.Instance.ClearSelection();

        ShowMessage(
            interactionUI,
            $"{selectedSample.SampleDisplayName} submitted to the " +
            $"{stationDisplayName}."
        );

        Debug.Log(
            $"{stationDisplayName} received sample: " +
            $"{selectedSample.SampleId}"
        );
    }

    private void ShowMessage(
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
}
