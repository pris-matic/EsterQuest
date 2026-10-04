using System;

public enum ReactionSlotRole
{
    Reactant,
    EsterPrediction,
    CoProductPrediction
}

[Serializable]
public sealed class ReactionSlotDefinition
{
    public string slotId;
    public string label;
    public string[] acceptedComponentIds;
    public bool isPushInput;
    public ReactionSlotRole role;

    public bool Accepts(string componentId)
    {
        string requested = componentId?.Trim();
        if (string.IsNullOrEmpty(requested) ||
            acceptedComponentIds == null)
        {
            return false;
        }

        foreach (string accepted in acceptedComponentIds)
        {
            if (string.Equals(
                accepted?.Trim(), requested, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
