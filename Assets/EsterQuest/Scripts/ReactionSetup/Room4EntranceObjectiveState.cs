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
        "Test the proposed ester setup against the ethyl benzoate target.";
    [TextArea(2, 4)]
    [SerializeField] private string secondStationObjective =
        "Compare the materials with the aspirin target, complete the setup, and run the model.";
    [TextArea(2, 4)]
    [SerializeField] private string completedWingObjective =
        "Take the collected crude sample to the Purification Lab.";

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
            LevelProgressionManager progress = LevelProgressionManager.Instance;
            bool isComplete = progress != null && progress.IsLevelCleared(SecondLevelId);
            string fallback = isComplete
                ? progress.State.room4CrudeState == Room4CrudeState.Carried
                    ? completedWingObjective
                    : progress.State.room4CrudeState == Room4CrudeState.Delivered
                        ? "Crude sample delivered to the Purification Lab."
                        : "Proceed to the Purification Lab."
                : progress != null && progress.State.room4CrudeState == Room4CrudeState.ReadyForPickup
                    ? "Collect the crude aspirin sample from the output shelf."
                    : secondStationObjective;
            return ObjectiveFrom(secondStationObjectiveSource,
                fallback);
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
