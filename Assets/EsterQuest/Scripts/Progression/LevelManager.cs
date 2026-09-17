using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Level Identity")]
    [SerializeField] private string roomId;
    [SerializeField] private string levelId;

    [Header("Level Setup")]
    [TextArea(2, 4)]
    [SerializeField] private string initialObjective = "";

    [Tooltip(
        "Only the room entrance LevelManager should initialize on scene load. " +
        "Later areas are activated by their LevelEntryTrigger.")]
    [SerializeField] private bool initializeOnStart = true;

    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform playerTransform;

    private void Start()
    {
        if (initializeOnStart)
        {
            InitializeLevel();
        }
    }

    public void InitializeLevel()
    {
        if (LevelProgressionManager.Instance == null)
        {
            Debug.LogWarning("LevelProgressionManager is missing from the scene.");
            return;
        }

        LevelProgressionManager.Instance.SetCurrentLocation(roomId, levelId);

        if (playerTransform != null && playerSpawnPoint != null)
        {
            playerTransform.position = playerSpawnPoint.position;
        }

        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.SetObjective(initialObjective);
        }

        Debug.Log($"Initialized level: {levelId}");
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
