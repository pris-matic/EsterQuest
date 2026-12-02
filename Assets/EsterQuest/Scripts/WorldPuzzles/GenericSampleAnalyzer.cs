using UnityEngine;
using UnityEngine.Events;

public class GenericSampleAnalyzer : InteractableObject
{
    [Header("Puzzle Answer")]
    [Tooltip("The sample ID that is correct for this puzzle.")]
    [SerializeField] private string correctSampleId;

    [Header("Progression")]
    [Tooltip("The level ID that becomes complete after a correct result.")]
    [SerializeField] private string levelId = "room2_level1";

    [Tooltip("Stable source ID used by the Fellow Labmate hint dialogue.")]
    [SerializeField] private string mistakeSourceId;

    [Header("Level Completion")]
    [Tooltip(
    "Enable only when one successful analyzer result completes the full level."
    )]
    [SerializeField] private bool completesLevelDirectly = true;

    [Header("Feedback Messages")]
    [TextArea(2, 5)]
    [SerializeField]
    private string noSelectionMessage =
        "Analyzer Status: Awaiting Sample\n\n" +
        "Inspect a sample before starting the analysis.";

    [TextArea(2, 5)]
    [SerializeField]
    private string correctMessage =
        "Analysis Complete.\n\n" +
        "Correct sample identified.";

    [TextArea(2, 5)]
    [SerializeField]
    private string incorrectMessage =
        "Analysis Incomplete.\n\n" +
        "This sample does not match the required pattern. Try again.";

    [Header("Events")]
    [Tooltip("Use this to open gates, update objectives, or activate effects.")]
    [SerializeField] private UnityEvent onCorrectAnalysis;

    [Header("World Response")]
    [SerializeField] private AnalyzerVisualState analyzerVisualState;
    [SerializeField] private Room2AnalyzerFace2D analyzerFace;

    private bool isSolved;

    public override void Interact(InteractionUI interactionUI)
    {
        if (isSolved)
        {
            ShowMessage(
                interactionUI,
                "This analysis station has already completed its task."
            );

            return;
        }

        if (PuzzleSelectionManager.Instance == null)
        {
            ShowMessage(
                interactionUI,
                "Analyzer Error: No selection manager is available."
            );

            return;
        }

        if (!PuzzleSelectionManager.Instance.HasSelection())
        {
            ShowMessage(interactionUI, noSelectionMessage);
            return;
        }

        MoleculeSample selectedSample =
            PuzzleSelectionManager.Instance.SelectedObject
                .GetComponent<MoleculeSample>();

        if (selectedSample == null)
        {
            ShowMessage(
                interactionUI,
                "Analyzer Error: The selected object is not a molecule sample."
            );

            return;
        }

        bool isCorrect =
            selectedSample.SampleId == correctSampleId;

        if (analyzerFace != null)
            analyzerFace.PresentAnalysis(selectedSample.SampleId,
                selectedSample.SampleDisplayName, isCorrect);

        if (isCorrect)
        {
            HandleCorrectAnalysis(interactionUI, selectedSample);
        }
        else
        {
            HandleIncorrectAnalysis(interactionUI, selectedSample);
        }
    }

    private void HandleCorrectAnalysis(
        InteractionUI interactionUI,
        MoleculeSample selectedSample
    )
    {
        isSolved = true;

        ShowMessage(interactionUI, correctMessage);
        GameAudioController.PlayCue(GameAudioController.Cue.GentleSuccess);

        Debug.Log(
            $"Analyzer correct: {selectedSample.SampleId}"
        );

        if (analyzerVisualState != null)
        {
            analyzerVisualState.SetActiveVisual();
        }

        if (completesLevelDirectly)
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

        PuzzleSelectionManager.Instance.ClearSelection();

        onCorrectAnalysis?.Invoke();
    }

    private void HandleIncorrectAnalysis(
        InteractionUI interactionUI,
        MoleculeSample selectedSample
    )
    {
        if (LabmateMistakeTracker.Instance != null &&
            !string.IsNullOrWhiteSpace(levelId) &&
            !string.IsNullOrWhiteSpace(mistakeSourceId) &&
            !string.IsNullOrWhiteSpace(selectedSample.SampleId))
        {
            LabmateMistakeTracker.Instance.RecordMistake(
                levelId,
                $"{mistakeSourceId}:{selectedSample.SampleId}");
        }

        ShowMessage(interactionUI, incorrectMessage);
        GameAudioController.PlayCue(GameAudioController.Cue.GentleIncorrect);

        Debug.Log(
            $"Analyzer incorrect: {selectedSample.SampleId}"
        );

        PuzzleSelectionManager.Instance.ClearSelection();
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
