using System;
using UnityEngine;

public enum ReactionSetupHeaterMode
{
    Off,
    Electric,
    OpenFlame
}

public enum ReactionSetupRunKind
{
    Baseline,
    CollectWater
}

[Serializable]
public sealed class ReactionSetupProductRule
{
    public string acidId;
    public string alcoholId;
    public string esterName;
}

[CreateAssetMenu(menuName = "EsterQuest/Reaction Setup/Station Definition")]
public sealed class ReactionSetupDefinition : ScriptableObject
{
    public string levelId;
    [TextArea] public string objective;
    [TextArea] public string completionObjective;
    public string targetAcidId;
    public string targetAlcoholId;
    public string targetEsterName;
    public string carrierName;
    [TextArea] public string scentNote;
    public float runDurationSeconds = 6f;
    public ReactionSetupProductRule[] productRules;

    public bool TryGetProductName(string acidId, string alcoholId,
        out string esterName)
    {
        esterName = string.Empty;
        if (string.IsNullOrWhiteSpace(acidId) ||
            string.IsNullOrWhiteSpace(alcoholId) || productRules == null)
            return false;

        foreach (ReactionSetupProductRule rule in productRules)
        {
            if (rule == null ||
                !string.Equals(rule.acidId, acidId, StringComparison.Ordinal) ||
                !string.Equals(rule.alcoholId, alcoholId, StringComparison.Ordinal))
                continue;

            esterName = rule.esterName ?? string.Empty;
            return !string.IsNullOrWhiteSpace(esterName);
        }

        return false;
    }
}

[Serializable]
public struct ReactionSetupConfiguration
{
    public string acidId;
    public string alcoholId;
    public ReactionSetupHeaterMode heaterMode;
    public bool condenserOpen;
    [NonSerialized] public ReactionSetupRouteSnapshot route;
}
