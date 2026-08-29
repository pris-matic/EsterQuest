using TMPro;
using UnityEngine;

public class ObjectiveUI : MonoBehaviour
{
    [SerializeField] private TMP_Text objectiveText;

    private void Start()
    {
        if (JournalManager.Instance == null)
        {
            Debug.LogWarning("ObjectiveUI could not find JournalManager.");
            return;
        }

        JournalManager.Instance.OnObjectiveUpdated += UpdateObjective;

        UpdateObjective(JournalManager.Instance.CurrentObjective);
    }

    private void OnDestroy()
    {
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.OnObjectiveUpdated -= UpdateObjective;
        }
    }

    public void UpdateObjective(string objective)
    {
        if (objectiveText == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(objective))
        {
            objectiveText.text = "Objective: No active objective.";
            return;
        }

        objectiveText.text = $"Objective: {objective}";
    }
}