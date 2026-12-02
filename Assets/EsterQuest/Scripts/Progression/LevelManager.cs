using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    [Header("Level Identity")]
    [SerializeField] private string roomId;
    [SerializeField] private string levelId;

    [Header("Level Setup")]
    [TextArea(2, 4)]
    [SerializeField] private string initialObjective = "";
    [SerializeField] private MonoBehaviour objectiveStateSource;

    [Tooltip(
        "Only the room entrance LevelManager should initialize on scene load. " +
        "Later areas are activated by their LevelEntryTrigger.")]
    [SerializeField] private bool initializeOnStart = true;

    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform playerTransform;

    private IEnumerator Start()
    {
        if (!initializeOnStart)
            yield break;

        // Additively loaded rooms start before SceneFlowManager has moved the
        // player and made the destination active. Do not publish that room's
        // location or objective while the player is still in the old room.
        while (SceneManager.GetActiveScene().handle != gameObject.scene.handle)
            yield return null;

        InitializeLevel();
    }

    public void InitializeLevel()
    {
        if (LevelProgressionManager.Instance == null)
        {
            Debug.LogWarning("LevelProgressionManager is missing from the scene.");
            return;
        }

        string overrideLevelId = (objectiveStateSource as IRoomEntryLevelOverride)
            ?.GetLevelIdOnEntry();
        string enteringLevelId = string.IsNullOrWhiteSpace(overrideLevelId)
            ? levelId : overrideLevelId;
        LevelProgressionManager.Instance.SetCurrentLocation(
            roomId, enteringLevelId);

        if (playerTransform != null && playerSpawnPoint != null)
        {
            playerTransform.position = playerSpawnPoint.position;
        }

        if (JournalManager.Instance != null)
        {
            string currentObjective = objectiveStateSource is ILevelObjectiveState state
                ? state.GetObjectiveOnEntry() : initialObjective;
            JournalManager.Instance.SetObjective(currentObjective);
        }

        Debug.Log($"Initialized level: {enteringLevelId}");
        Debug.Log($"Initial objective: {initialObjective}");
    }

    public void ResetLevel()
    {
        if (LevelProgressionManager.Instance != null)
        {
            LevelProgressionManager.Instance.RestartLevel(levelId);
        }
    }

    public string GetRoomId()
    {
        return roomId;
    }

    public string GetLevelId()
    {
        return levelId;
    }

    public string GetInitialObjective()
    {
        return initialObjective;
    }

    public void ConfigureStartInitialization(bool shouldInitialize)
    {
        initializeOnStart = shouldInitialize;
    }
}
