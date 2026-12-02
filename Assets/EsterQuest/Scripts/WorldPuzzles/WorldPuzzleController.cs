using UnityEngine;
using UnityEngine.Events;

public class WorldPuzzleController : MonoBehaviour
{
    [Header("Progression")]
    [Tooltip("The level ID that becomes complete when this puzzle is solved.")]
    [SerializeField] private string levelId = "room1_level1";

    [Header("Required Puzzle Targets")]
    [Tooltip("Every target zone that must contain its correct object.")]
    [SerializeField] private PuzzleTargetZone[] requiredTargetZones;

    [Header("Feedback Text")]
    [TextArea(2, 4)]
    [SerializeField]
    private string successMessage =
        "Correct! The hydroxyl group identifies an alcohol.";

    [TextArea(2, 4)]
    [SerializeField]
    private string wrongMessage =
        "That sample does not match this analyzer. Check the functional group label.";

    [Header("Events")]
    [Tooltip("Connect this to your FeedbackPopupUI success method in the Inspector.")]
    [SerializeField] private UnityEvent<string> onPuzzleSolved;

    [Tooltip("Connect this to your FeedbackPopupUI wrong-answer method in the Inspector.")]
    [SerializeField] private UnityEvent<string> onWrongPlacement;

    [Header("World Response")]
    [SerializeField] private AnalyzerVisualState analyzerVisualState;

    private bool isSolved;

    private void OnEnable()
    {
        foreach (PuzzleTargetZone targetZone in requiredTargetZones)
        {
            if (targetZone == null)
            {
                continue;
            }

            targetZone.OnCorrectObjectEntered += HandleCorrectObjectEntered;
            targetZone.OnWrongObjectEntered += HandleWrongObjectEntered;
            targetZone.OnObjectLeft += HandleObjectLeft;
        }
    }

    private void OnDisable()
    {
        foreach (PuzzleTargetZone targetZone in requiredTargetZones)
        {
            if (targetZone == null)
            {
                continue;
            }

            targetZone.OnCorrectObjectEntered -= HandleCorrectObjectEntered;
            targetZone.OnWrongObjectEntered -= HandleWrongObjectEntered;
            targetZone.OnObjectLeft -= HandleObjectLeft;
        }
    }

    private void Start()
    {
        CheckPuzzleState();
    }

    private void HandleCorrectObjectEntered(PuzzleTargetZone targetZone)
    {
        Debug.Log(
            $"World puzzle: correct object entered target '{targetZone.TargetId}'."
        );

        CheckPuzzleState();
    }

    private void HandleWrongObjectEntered(
        PuzzleTargetZone targetZone,
        PushableObject wrongObject)
    {
        if (isSolved)
        {
            return;
        }

        Debug.Log(
            $"World puzzle: wrong object entered target '{targetZone.TargetId}'."
        );

        RecordWrongPlacement(targetZone, wrongObject);

        if (FeedbackPopupUI.Instance != null)
        {
            FeedbackPopupUI.Instance.ShowFailure(wrongMessage);
        }
        else
        {
            Debug.LogWarning(
                "FeedbackPopupUI is not available for wrong-placement feedback."
            );
        }
    }

    private void RecordWrongPlacement(
        PuzzleTargetZone targetZone,
        PushableObject wrongObject)
    {
        if (LabmateMistakeTracker.Instance == null ||
            targetZone == null ||
            wrongObject == null ||
            string.IsNullOrWhiteSpace(levelId) ||
            string.IsNullOrWhiteSpace(targetZone.TargetId))
        {
            return;
        }

        string sampleId = wrongObject.gameObject.name;

        if (sampleId.EndsWith("(Clone)"))
        {
            sampleId = sampleId.Substring(
                0,
                sampleId.Length - "(Clone)".Length);
        }

        const string cratePrefix = "SampleCrate_";

        if (sampleId.StartsWith(
                cratePrefix,
                System.StringComparison.OrdinalIgnoreCase))
        {
            sampleId = sampleId.Substring(cratePrefix.Length);
        }

        sampleId = sampleId.Trim()
            .Replace(' ', '_')
            .ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(sampleId))
        {
            return;
        }

        LabmateMistakeTracker.Instance.RecordMistake(
            levelId,
            $"{targetZone.TargetId}:{sampleId}");
    }

    private void HandleObjectLeft(PuzzleTargetZone targetZone)
    {
        if (isSolved)
        {
            return;
        }

        Debug.Log(
            $"World puzzle: object left target '{targetZone.TargetId}'."
        );
    }

    private void CheckPuzzleState()
    {

        Debug.Log(
            $"Checking world puzzle '{levelId}'. " +
            $"Required zones: {requiredTargetZones.Length}"
        );
        if (isSolved)
        {
            return;
        }

        if (requiredTargetZones == null || requiredTargetZones.Length == 0)
        {
            Debug.LogWarning(
                $"{gameObject.name}: No required target zones have been assigned."
            );
            return;
        }

        foreach (PuzzleTargetZone targetZone in requiredTargetZones)
        {
            if (targetZone == null)
            {
                Debug.LogWarning(
                    $"{gameObject.name}: A required target zone reference is missing."
                );
                return;
            }

            if (!targetZone.HasCorrectObject)
            {
                return;
            }
        }

        CompletePuzzle();
    }

    private void CompletePuzzle()
    {
        if (isSolved)
        {
            return;
        }

        isSolved = true;

        if (analyzerVisualState != null)
        {
            analyzerVisualState.SetActiveVisual();
        }
        else
        {
            Debug.LogWarning(
                "WorldPuzzleController has no AnalyzerVisualState assigned."
            );
        }

        Debug.Log($"World puzzle solved: {levelId}");

        if (FeedbackPopupUI.Instance != null)
        {
            FeedbackPopupUI.Instance.ShowSuccess(successMessage);
        }
        else
        {
            Debug.LogWarning(
                "FeedbackPopupUI is not available for puzzle-success feedback."
            );
        }

        if (LevelProgressionManager.Instance == null)
        {
            Debug.LogError(
                "WorldPuzzleController could not find LevelProgressionManager."
            );
            return;
        }

        LevelProgressionManager.Instance.CompleteLevel(levelId);
    }
}
