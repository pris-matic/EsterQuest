using UnityEngine;

public sealed class Room3EntranceObjectiveState : MonoBehaviour,
    ILevelObjectiveState
{
    [SerializeField] private string firstObjective;
    [SerializeField] private ReactionPuzzleDefinition[] chambers;

    public void Configure(string initial, ReactionPuzzleDefinition[] definitions)
    {
        firstObjective = initial;
        chambers = definitions;
    }

    public string GetObjectiveOnEntry()
    {
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (progress != null && chambers != null)
        {
            for (int index = chambers.Length - 1; index >= 0; index--)
            {
                ReactionPuzzleDefinition chamber = chambers[index];
                if (chamber != null &&
                    progress.IsLevelCleared(chamber.levelId) &&
                    !string.IsNullOrWhiteSpace(chamber.completionObjective))
                    return chamber.completionObjective;
            }
        }

        if (chambers != null && chambers.Length > 0 &&
            chambers[0] != null &&
            !string.IsNullOrWhiteSpace(chambers[0].objective))
            return chambers[0].objective;

        return firstObjective;
    }
}
