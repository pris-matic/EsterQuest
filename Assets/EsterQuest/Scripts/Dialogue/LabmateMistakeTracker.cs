using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct LabmateMistakeSnapshot
{
    public LabmateMistakeSnapshot(
        int count,
        string mostRecentMistakeKey)
    {
        Count = count;
        MostRecentMistakeKey = mostRecentMistakeKey ?? string.Empty;
    }

    public int Count { get; }
    public string MostRecentMistakeKey { get; }
}

public class LabmateMistakeTracker : MonoBehaviour
{
    private sealed class MistakeState
    {
        public int Count;
        public string MostRecentMistakeKey = string.Empty;
        public readonly Dictionary<string, int> CountsByKey = new Dictionary<string, int>();
    }

    public static LabmateMistakeTracker Instance { get; private set; }

    public event Action<string, LabmateMistakeSnapshot> MistakeRecorded;

    private readonly Dictionary<string, MistakeState> mistakesByLevel =
        new Dictionary<string, MistakeState>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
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

    public bool RecordMistake(string levelId, string mistakeKey)
    {
        if (string.IsNullOrWhiteSpace(levelId) ||
            string.IsNullOrWhiteSpace(mistakeKey))
        {
            return false;
        }

        string stableLevelId = levelId.Trim();
        string stableMistakeKey = mistakeKey.Trim();

        if (!mistakesByLevel.TryGetValue(
                stableLevelId,
                out MistakeState state))
        {
            state = new MistakeState();
            mistakesByLevel.Add(stableLevelId, state);
        }

        state.Count++;
        state.MostRecentMistakeKey = stableMistakeKey;
        state.CountsByKey.TryGetValue(stableMistakeKey, out int repeatCount);
        state.CountsByKey[stableMistakeKey] = repeatCount + 1;

        MistakeRecorded?.Invoke(
            stableLevelId,
            CreateSnapshot(state));
        return true;
    }

    public LabmateMistakeSnapshot GetSnapshot(string levelId)
    {
        if (string.IsNullOrWhiteSpace(levelId) ||
            !mistakesByLevel.TryGetValue(
                levelId.Trim(),
                out MistakeState state))
        {
            return new LabmateMistakeSnapshot(0, string.Empty);
        }

        return CreateSnapshot(state);
    }

    public int GetMistakeCount(string levelId, string mistakeKey)
    {
        if (string.IsNullOrWhiteSpace(levelId) || string.IsNullOrWhiteSpace(mistakeKey) ||
            !mistakesByLevel.TryGetValue(levelId.Trim(), out MistakeState state)) return 0;
        return state.CountsByKey.TryGetValue(mistakeKey.Trim(), out int count) ? count : 0;
    }

    private static LabmateMistakeSnapshot CreateSnapshot(
        MistakeState state)
    {
        return new LabmateMistakeSnapshot(
            state.Count,
            state.MostRecentMistakeKey);
    }
}
