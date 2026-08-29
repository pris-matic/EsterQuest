using UnityEngine;

public class LevelManager : MonoBehaviour
{
    [Header("Level Identity")]
    [SerializeField] private string roomId;
    [SerializeField] private string levelId;

    [Header("Level Setup")]
    [TextArea(2, 4)]
    [SerializeField] private string initialObjective = "Inspect the laboratory table.";

    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform playerTransform;

    private void Start()
    {
        InitializeLevel();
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
}