using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "GameProgressionData",
    menuName = "EsterQuest/Progression/Game Progression Data"
)]
public class GameProgressionData : ScriptableObject
{
    [Header("Full Game Structure")]
    public RoomDefinition[] rooms;

    public RoomDefinition GetRoom(string roomId)
    {
        if (rooms == null)
        {
            return null;
        }

        foreach (RoomDefinition room in rooms)
        {
            if (room.roomId == roomId)
            {
                return room;
            }
        }

        return null;
    }

    public LevelDefinition GetLevel(string levelId)
    {
        if (rooms == null)
        {
            return null;
        }

        foreach (RoomDefinition room in rooms)
        {
            if (room.levels == null)
            {
                continue;
            }

            foreach (LevelDefinition level in room.levels)
            {
                if (level.levelId == levelId)
                {
                    return level;
                }
            }
        }

        return null;
    }
}

[Serializable]
public class RoomDefinition
{
    public string roomId;
    public string displayName;
    public LevelDefinition[] levels;
}

[Serializable]
public class LevelDefinition
{
    public string levelId;
    public string displayName;
}