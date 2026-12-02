using System;
using System.Collections.Generic;

[Serializable]
public enum Room4CrudeState { NotProduced, ReadyForPickup, Carried, Delivered }

[Serializable]
public class CheckedEsterObservation
{
    public string journalId;
    public string productName;
    public bool accepted;
}

[Serializable]
public class ProgressionState
{
    public List<string> clearedLevelIds = new List<string>();

    public string currentRoomId;
    public string currentLevelId;
    public Room4CrudeState room4CrudeState;
    public List<CheckedEsterObservation> checkedEsters = new List<CheckedEsterObservation>();

    public void MarkCleared(string levelId)
    {
        if (string.IsNullOrWhiteSpace(levelId))
        {
            return;
        }

        if (!clearedLevelIds.Contains(levelId))
        {
            clearedLevelIds.Add(levelId);
        }
    }

    public bool IsCleared(string levelId)
    {
        return clearedLevelIds.Contains(levelId);
    }

    public int GetClearedCount()
    {
        return clearedLevelIds.Count;
    }

    public void SetCurrentLocation(string roomId, string levelId)
    {
        currentRoomId = roomId;
        currentLevelId = levelId;
    }

    public void Reset()
    {
        clearedLevelIds.Clear();
        currentRoomId = string.Empty;
        currentLevelId = string.Empty;
        room4CrudeState = Room4CrudeState.NotProduced;
        checkedEsters?.Clear();
    }
}
