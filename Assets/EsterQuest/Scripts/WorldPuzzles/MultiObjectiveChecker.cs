using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MultiObjectiveChecker : MonoBehaviour
{
    [Header("Progression")]
    [Tooltip("The level ID completed when all required objectives are done.")]
    [SerializeField] private string levelId = "room2_level2";

    [Header("Required Objectives")]
    [Tooltip("Number of unique objectives required to complete this level.")]
    [SerializeField] private int requiredObjectiveCount = 2;

    [Header("Completion")]
    [TextArea(2, 4)]
    [SerializeField]
    private string completionObjective =
        "Both samples have been classified correctly. Explore the next area.";

    [SerializeField] private UnityEvent onAllObjectivesCompleted;

    private readonly HashSet<string> completedObjectiveIds = new();
    private bool isCompleted;

    public void RegisterObjective(string objectiveId)
    {
        if (isCompleted)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(objectiveId))
        {
            Debug.LogWarning(
                $"{gameObject.name}: Cannot register an empty objective ID."
            );
            return;
        }

        bool wasAdded = completedObjectiveIds.Add(objectiveId);

        if (!wasAdded)
        {
            Debug.Log(
                $"Objective already completed: {objectiveId}"
            );
            return;
        }

        Debug.Log(
            $"Objective completed: {objectiveId} " +
            $"({completedObjectiveIds.Count}/{requiredObjectiveCount})"
        );

        if (completedObjectiveIds.Count >= requiredObjectiveCount)
        {
            CompleteLevel();
        }
    }

    private void CompleteLevel()
    {
        if (isCompleted)
        {
            return;
        }

        isCompleted = true;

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

        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.SetObjective(completionObjective);
        }

        onAllObjectivesCompleted?.Invoke();

        Debug.Log($"All objectives completed for: {levelId}");
    }
}