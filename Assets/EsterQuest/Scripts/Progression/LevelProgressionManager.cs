using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelProgressionManager : MonoBehaviour
{
    public static LevelProgressionManager Instance { get; private set; }

    [Header("Game Data")]
    [SerializeField] private GameProgressionData gameProgressionData;

    public ProgressionState State { get; private set; } = new ProgressionState();

    public event Action<string> OnLevelCleared;
    public event Action<string> OnRoomEntered;
    public event Action OnProgressionUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetCurrentLocation(string roomId, string levelId)
    {
        State.SetCurrentLocation(roomId, levelId);

        OnRoomEntered?.Invoke(roomId);
        OnProgressionUpdated?.Invoke();

        Debug.Log($"Current location set to: {roomId} / {levelId}");
    }

    public void CompleteLevel(string levelId)
    {
        if (string.IsNullOrWhiteSpace(levelId))
        {
            Debug.LogWarning("Cannot complete a level with an empty level ID.");
            return;
        }

        if (State.IsCleared(levelId))
        {
            Debug.Log($"Level already cleared: {levelId}");
            return;
        }

        State.MarkCleared(levelId);

        Debug.Log($"Level cleared: {levelId}");

        OnLevelCleared?.Invoke(levelId);
        OnProgressionUpdated?.Invoke();
    }

    public bool IsLevelCleared(string levelId)
    {
        return State != null && State.IsCleared(levelId);
    }

    public void RecordCheckedEster(string journalId, EsterCheckResult result)
    {
        if (!result.IsValid || result.IsByproduct || string.IsNullOrWhiteSpace(journalId)) return;
        var observations = State.checkedEsters ??= new List<CheckedEsterObservation>();
        CheckedEsterObservation prior = observations.Find(item => item.journalId == journalId);
        if (prior == null)
        {
            observations.Add(new CheckedEsterObservation
            {
                journalId = journalId,
                productName = result.ProductName,
                accepted = result.IsAccepted
            });
        }
        else if (prior.accepted || !result.IsAccepted) return;
        else
        {
            prior.accepted = true;
            observations.Remove(prior);
            observations.Add(prior);
        }
        OnProgressionUpdated?.Invoke();
    }

    public void SetRoom4CrudeState(Room4CrudeState state)
    {
        if (State.room4CrudeState == state) return;
        State.room4CrudeState = state;
        OnProgressionUpdated?.Invoke();
    }

    public GameProgressionData GetGameProgressionData()
    {
        return gameProgressionData;
    }

    public bool IsLevelAccessible(string levelId)
    {
        if (gameProgressionData == null || gameProgressionData.rooms == null)
        {
            return false;
        }

        List<string> orderedLevelIds = new List<string>();

        foreach (RoomDefinition room in gameProgressionData.rooms)
        {
            if (room.levels == null)
            {
                continue;
            }

            foreach (LevelDefinition level in room.levels)
            {
                orderedLevelIds.Add(level.levelId);
            }
        }

        int levelIndex = orderedLevelIds.IndexOf(levelId);

        if (levelIndex == -1)
        {
            return false;
        }

        if (levelIndex == 0)
        {
            return true;
        }

        string previousLevelId = orderedLevelIds[levelIndex - 1];
        return IsLevelCleared(previousLevelId);
    }

    public string GetRoomStatus(string roomId)
    {
        if (gameProgressionData == null)
        {
            return "Unknown";
        }

        RoomDefinition room = gameProgressionData.GetRoom(roomId);

        if (room == null)
        {
            return "Unknown";
        }

        if (room.levels == null || room.levels.Length == 0)
        {
            return "Locked";
        }

        bool allLevelsCleared = true;

        foreach (LevelDefinition level in room.levels)
        {
            if (!IsLevelCleared(level.levelId))
            {
                allLevelsCleared = false;
                break;
            }
        }

        if (allLevelsCleared)
        {
            return "Cleared";
        }

        if (State.currentRoomId == roomId)
        {
            return "Current";
        }

        return IsLevelAccessible(room.levels[0].levelId) ? "Available" : "Locked";
    }

    public void RestartLevel(string levelId)
    {
        Debug.Log($"Restarting level: {levelId}");

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }

    public void ReturnToHub()
    {
        Debug.Log("ReturnToHub is a temporary Week 3 stub.");

        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }
}
