using UnityEngine;

public class ObjectiveCompletionRelay : MonoBehaviour
{
    [SerializeField] private MultiObjectiveChecker objectiveChecker;

    [Tooltip("A unique ID for this completed station or task.")]
    [SerializeField] private string objectiveId;

    public void ReportCompletion()
    {
        if (objectiveChecker == null)
        {
            Debug.LogWarning(
                $"{gameObject.name}: MultiObjectiveChecker is missing."
            );
            return;
        }

        objectiveChecker.RegisterObjective(objectiveId);
    }
}