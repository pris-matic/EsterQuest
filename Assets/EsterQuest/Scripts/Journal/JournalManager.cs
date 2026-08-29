using System;
using System.Collections.Generic;
using UnityEngine;

public class JournalManager : MonoBehaviour
{
    public static JournalManager Instance { get; private set; }

    [Header("Journal Data")]
    [SerializeField] private JournalEntryData journalEntryData;

    public string CurrentObjective { get; private set; }

    private readonly HashSet<string> unlockedEntryIds = new HashSet<string>();

    public event Action<string> OnObjectiveUpdated;
    public event Action<JournalEntryDefinition> OnEntryUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (LevelProgressionManager.Instance == null)
        {
            Debug.LogError("JournalManager could not find LevelProgressionManager.");
            return;
        }

        LevelProgressionManager.Instance.OnLevelCleared += HandleLevelCleared;
    }

    private void OnDestroy()
    {
        if (LevelProgressionManager.Instance != null)
        {
            LevelProgressionManager.Instance.OnLevelCleared -= HandleLevelCleared;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetObjective(string objectiveText)
    {
        CurrentObjective = objectiveText;
        OnObjectiveUpdated?.Invoke(CurrentObjective);

        Debug.Log($"Objective updated: {CurrentObjective}");
    }

    public void AddDiscovery(string entryId)
    {
        TryUnlockEntry(entryId, JournalUnlockType.ManualDiscovery);
    }

    public void AddHint(string entryId)
    {
        TryUnlockEntry(entryId, JournalUnlockType.FeedbackEvent);
    }

    public bool IsEntryUnlocked(string entryId)
    {
        return unlockedEntryIds.Contains(entryId);
    }

    public List<JournalEntryDefinition> GetEntriesBySection(JournalSection section)
    {
        List<JournalEntryDefinition> matchingEntries = new List<JournalEntryDefinition>();

        if (journalEntryData == null || journalEntryData.entries == null)
        {
            return matchingEntries;
        }

        foreach (JournalEntryDefinition entry in journalEntryData.entries)
        {
            if (entry.section == section && IsEntryUnlocked(entry.entryId))
            {
                matchingEntries.Add(entry);
            }
        }

        return matchingEntries;
    }

    public List<JournalEntryDefinition> GetAllUnlockedEntries()
    {
        List<JournalEntryDefinition> unlockedEntries = new List<JournalEntryDefinition>();

        if (journalEntryData == null || journalEntryData.entries == null)
        {
            return unlockedEntries;
        }

        foreach (JournalEntryDefinition entry in journalEntryData.entries)
        {
            if (IsEntryUnlocked(entry.entryId))
            {
                unlockedEntries.Add(entry);
            }
        }

        return unlockedEntries;
    }

    private void HandleLevelCleared(string levelId)
    {
        if (journalEntryData == null || journalEntryData.entries == null)
        {
            Debug.LogWarning("JournalEntryData has not been assigned.");
            return;
        }

        foreach (JournalEntryDefinition entry in journalEntryData.entries)
        {
            bool isMatchingLevelCompletion =
                entry.unlockType == JournalUnlockType.LevelCompleted &&
                entry.unlockId == levelId;

            if (isMatchingLevelCompletion)
            {
                TryUnlockEntry(entry.entryId, JournalUnlockType.LevelCompleted);
            }
        }

        if (levelId == "room1_level1")
        {
            SetObjective("Proceed through the unlocked exit.");
        }
    }

    private void TryUnlockEntry(string entryId, JournalUnlockType requiredUnlockType)
    {
        if (string.IsNullOrWhiteSpace(entryId))
        {
            return;
        }

        if (journalEntryData == null)
        {
            Debug.LogWarning("JournalEntryData has not been assigned.");
            return;
        }

        JournalEntryDefinition entry = journalEntryData.GetEntry(entryId);

        if (entry == null)
        {
            Debug.LogWarning($"Journal entry not found: {entryId}");
            return;
        }

        if (entry.unlockType != requiredUnlockType)
        {
            Debug.LogWarning(
                $"Journal entry '{entryId}' expects unlock type " +
                $"'{entry.unlockType}', but received '{requiredUnlockType}'."
            );
            return;
        }

        if (unlockedEntryIds.Contains(entryId))
        {
            return;
        }

        unlockedEntryIds.Add(entryId);

        Debug.Log($"Journal entry unlocked: {entry.title}");

        OnEntryUnlocked?.Invoke(entry);
    }
}