using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class LevelEntryTrigger : MonoBehaviour
{
    [Header("Level Identity")]
    [SerializeField] private string roomId;
    [SerializeField] private string levelId;

    [Header("Objective")]
    [TextArea(2, 4)]
    [SerializeField] private string objectiveText;

    [Header("Optional")]
    [SerializeField] private GameObject puzzleContentToActivate;
    [SerializeField] private bool triggerOnlyOnce = true;

    private bool hasTriggered;

    private void Reset()
    {
        BoxCollider2D triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered && triggerOnlyOnce)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (LevelProgressionManager.Instance != null)
        {
            LevelProgressionManager.Instance.SetCurrentLocation(roomId, levelId);
        }

        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.SetObjective(objectiveText);
        }

        if (puzzleContentToActivate != null)
        {
            puzzleContentToActivate.SetActive(true);
        }

        hasTriggered = true;

        Debug.Log($"Entered level area: {roomId} / {levelId}");
    }
}