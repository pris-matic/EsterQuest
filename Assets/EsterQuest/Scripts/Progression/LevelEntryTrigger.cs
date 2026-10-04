using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public interface ILevelObjectiveState
{
    string GetObjectiveOnEntry();
}

public interface IRoomEntryLevelOverride
{
    string GetLevelIdOnEntry();
}

[RequireComponent(typeof(BoxCollider2D))]
public class LevelEntryTrigger : MonoBehaviour
{
    [Header("Level Identity")]
    [SerializeField] private string roomId;
    [SerializeField] private string levelId;

    [Header("Objective")]
    [TextArea(2, 4)]
    [SerializeField] private string objectiveText;
    [SerializeField] private MonoBehaviour objectiveStateSource;

    [Header("Optional")]
    [SerializeField] private GameObject puzzleContentToActivate;
    [SerializeField] private bool triggerOnlyOnce = true;
    [SerializeField] private bool suppressUnchangedEntries;

    private bool hasTriggered;

    private void Reset()
    {
        BoxCollider2D triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Additively preloaded rooms share the 2D physics world. A player
        // standing at the same coordinates in the current room must not
        // activate an entry trigger in a room they have not entered.
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle)
        {
            return;
        }

        if (hasTriggered && triggerOnlyOnce)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        LevelProgressionManager progression = LevelProgressionManager.Instance;
        JournalManager journal = JournalManager.Instance;
        if (IsEarlierSameRoomLevel(progression?.State, roomId, levelId))
        {
            return;
        }

        string enteringLevelId = ResolveLevelId();
        if (suppressUnchangedEntries && progression?.State != null &&
            journal != null && progression.State.currentRoomId == roomId &&
            progression.State.currentLevelId == enteringLevelId &&
            (puzzleContentToActivate == null ||
             puzzleContentToActivate.activeSelf))
        {
            string unchangedObjective = ResolveObjective();
            if (string.IsNullOrWhiteSpace(unchangedObjective) ||
                journal.CurrentObjective == unchangedObjective)
                return;
        }

        if (progression != null)
        {
            progression.SetCurrentLocation(roomId, enteringLevelId);
        }

        if (journal != null)
        {
            string currentObjective = ResolveObjective();
            if (!string.IsNullOrWhiteSpace(currentObjective))
                journal.SetObjective(currentObjective);
        }

        if (puzzleContentToActivate != null)
        {
            puzzleContentToActivate.SetActive(true);
        }

        hasTriggered = true;

        Debug.Log($"Entered level area: {roomId} / {enteringLevelId}");
    }

    private string ResolveObjective()
    {
        return objectiveStateSource is ILevelObjectiveState state
            ? state.GetObjectiveOnEntry() : objectiveText;
    }

    private string ResolveLevelId()
    {
        string overrideId = (objectiveStateSource as IRoomEntryLevelOverride)
            ?.GetLevelIdOnEntry();
        return string.IsNullOrWhiteSpace(overrideId) ? levelId : overrideId;
    }

    private static bool IsEarlierSameRoomLevel(
        ProgressionState state, string enteringRoomId, string enteringLevelId)
    {
        if (state == null || !string.Equals(enteringRoomId,
                state.currentRoomId, StringComparison.Ordinal))
        {
            return false;
        }

        return TryGetLevelOrdinal(enteringRoomId, state.currentLevelId,
                   out int current) &&
               TryGetLevelOrdinal(enteringRoomId, enteringLevelId,
                   out int entering) && entering < current;
    }

    private static bool TryGetLevelOrdinal(
        string roomId, string levelId, out int ordinal)
    {
        ordinal = -1;
        if (string.IsNullOrEmpty(roomId) || string.IsNullOrEmpty(levelId))
            return false;

        string prefix = roomId + "_level";
        return levelId.StartsWith(prefix, StringComparison.Ordinal) &&
               int.TryParse(levelId.Substring(prefix.Length), out ordinal) &&
               ordinal >= 0;
    }
}
