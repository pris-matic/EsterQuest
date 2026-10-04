using System;
using UnityEditor;
using UnityEngine;

internal static class ReactionSetupAssetSetup
{
    private const string Folder = "Assets/EsterQuest/Data/ReactionSetup";

    [MenuItem("Tools/EsterQuest/Room 4/Apply Reaction Setup Assets")]
    public static void ApplyFromCommandLine()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/EsterQuest/Data", "ReactionSetup");

        ReactionSetupDefinition first = GetAsset("Room4Level1");
        first.levelId = "room4_level1";
        first.objective = "Compare butyl ethanoate formation with and without water collection.";
        first.completionObjective = "Proceed to the next station.";
        first.targetAcidId = "ethanoic_acid";
        first.targetAlcoholId = "butan_1_ol";
        first.targetEsterName = "Butyl ethanoate";
        first.carrierName = "Cyclohexane (preconfigured carrier)";
        first.scentNote = "fruity reference scent";
        first.runDurationSeconds = 6f;
        first.productRules = new[]
        {
            Rule("ethanoic_acid", "butan_1_ol", "Butyl ethanoate")
        };
        Validate(first);

        ReactionSetupDefinition second = GetAsset("Room4Level2");
        second.levelId = "room4_level2";
        second.objective = "Set up the reaction for benzyl butanoate and collect its water.";
        second.completionObjective = "Proceed to the Purification Lab.";
        second.targetAcidId = "butanoic_acid";
        second.targetAlcoholId = "benzyl_alcohol";
        second.targetEsterName = "Benzyl butanoate";
        second.carrierName = "Toluene (preconfigured carrier)";
        second.scentNote = "peach/plum-like reference scent";
        second.runDurationSeconds = 6f;
        second.productRules = new[]
        {
            Rule("butanoic_acid", "benzyl_alcohol", "Benzyl butanoate"),
            Rule("propanoic_acid", "benzyl_alcohol", "Benzyl propanoate"),
            Rule("butanoic_acid", "phenethyl_alcohol", "Phenethyl butanoate"),
            Rule("propanoic_acid", "phenethyl_alcohol", "Phenethyl propanoate")
        };
        Validate(second);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Room 4 reaction setup assets authored and validated.");
    }

    private static ReactionSetupDefinition GetAsset(string name)
    {
        string path = Folder + "/" + name + ".asset";
        ReactionSetupDefinition asset = AssetDatabase.LoadAssetAtPath<
            ReactionSetupDefinition>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<ReactionSetupDefinition>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static ReactionSetupProductRule Rule(
        string acid, string alcohol, string product)
    {
        return new ReactionSetupProductRule
        {
            acidId = acid,
            alcoholId = alcohol,
            esterName = product
        };
    }

    private static void Validate(ReactionSetupDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.levelId) ||
            definition.productRules == null || definition.productRules.Length == 0)
            throw new InvalidOperationException("Room 4 definition is incomplete.");
        EditorUtility.SetDirty(definition);
    }
}
