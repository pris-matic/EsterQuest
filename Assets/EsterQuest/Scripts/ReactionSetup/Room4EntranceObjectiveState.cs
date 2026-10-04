using UnityEngine;

public sealed class Room4EntranceObjectiveState : MonoBehaviour,
    ILevelObjectiveState, IRoomEntryLevelOverride
{
    private const string RoomId = "room4";
    private const string ArrivalLevelId = "room4_level0";
    private const string FirstLevelId = "room4_level1";
    private const string SecondLevelId = "room4_level2";

    [SerializeField] private MonoBehaviour firstStationObjectiveSource;
    [SerializeField] private MonoBehaviour secondStationObjectiveSource;

    [Header("Fallback objectives")]
    [TextArea(2, 4)]
    [SerializeField] private string arrivalObjective =
        "Explore the Reaction Setup Wing.";
    [TextArea(2, 4)]
    [SerializeField] private string firstStationObjective =
        "Compare butyl ethanoate formation with and without water collection.";
    [TextArea(2, 4)]
    [SerializeField] private string secondStationObjective =
        "Set up the reaction for benzyl butanoate and collect its water.";
    [TextArea(2, 4)]
    [SerializeField] private string completedWingObjective =
        "Proceed to the Purification Lab.";

    public void Configure(
        MonoBehaviour firstStation, MonoBehaviour secondStation)
    {
        firstStationObjectiveSource = firstStation;
        secondStationObjectiveSource = secondStation;
    }

    public string GetLevelIdOnEntry()
    {
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (progress == null)
            return ArrivalLevelId;

        if (progress.IsLevelCleared(FirstLevelId) ||
            progress.IsLevelCleared(SecondLevelId))
            return SecondLevelId;

        ProgressionState state = progress.State;
        if (state != null && state.currentRoomId == RoomId)
        {
            if (state.currentLevelId == SecondLevelId)
                return SecondLevelId;
            if (state.currentLevelId == FirstLevelId)
                return FirstLevelId;
        }

        return ArrivalLevelId;
    }

    public string GetObjectiveOnEntry()
    {
        string effectiveLevelId = GetLevelIdOnEntry();
        if (effectiveLevelId == SecondLevelId)
        {
            bool isComplete = LevelProgressionManager.Instance != null &&
                LevelProgressionManager.Instance.IsLevelCleared(SecondLevelId);
            return ObjectiveFrom(secondStationObjectiveSource,
                isComplete ? completedWingObjective : secondStationObjective);
        }

        if (effectiveLevelId == FirstLevelId)
            return ObjectiveFrom(firstStationObjectiveSource,
                firstStationObjective);

        return arrivalObjective;
    }

    private static string ObjectiveFrom(
        MonoBehaviour source, string fallback)
    {
        string objective = (source as ILevelObjectiveState)
            ?.GetObjectiveOnEntry();
        return string.IsNullOrWhiteSpace(objective) ? fallback : objective;
    }
}
