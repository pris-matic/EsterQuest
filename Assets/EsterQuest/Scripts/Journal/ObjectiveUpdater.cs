using UnityEngine;

public class ObjectiveUpdater : MonoBehaviour
{
    [TextArea(2, 4)]
    [SerializeField]
    private string newObjective =
        "Explore the next area.";

    public void UpdateObjective()
    {
        if (JournalManager.Instance == null)
        {
            Debug.LogWarning(
                "JournalManager is missing. Objective was not updated."
            );

            return;
        }

        JournalManager.Instance.SetObjective(newObjective);

        Debug.Log($"Objective updated: {newObjective}");
    }
}