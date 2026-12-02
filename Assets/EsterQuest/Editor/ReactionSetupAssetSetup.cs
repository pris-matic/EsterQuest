using System;
using UnityEditor;
using UnityEngine;

internal static class ReactionSetupAssetSetup
{
    private const string Folder = "Assets/EsterQuest/Data/ReactionSetup";
    [MenuItem("Tools/EsterQuest/Room 4/Apply Reaction Setup Assets")]
    public static void ApplyFromCommandLine()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/EsterQuest/Data", "ReactionSetup");
        Configure(GetAsset("Room4Level1"), false);
        Configure(GetAsset("Room4Level2"), true);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
    }
    private static void Configure(ReactionSetupDefinition asset, bool aspirin)
    {
        asset.levelId = aspirin ? "room4_level2" : "room4_level1";
        asset.taskMode = aspirin ? ReactionSetupTaskMode.AspirinSynthesis : ReactionSetupTaskMode.GuidedEsterSynthesis;
        asset.objective = aspirin
            ? "Compare the materials with the aspirin target, complete the setup, and run the model."
            : "Test the proposed ester setup against the ethyl benzoate target.";
        asset.completionObjective = aspirin
            ? "Collect the crude aspirin sample from the output shelf."
            : "Proceed to the aspirin synthesis station.";
        asset.targetStartingMaterialId = aspirin ? "salicylic_acid" : "benzoic_acid";
        asset.targetSecondReactantId = aspirin ? "ethanoic_anhydride" : "ethanol";
        asset.targetCatalystId = aspirin ? "phosphoric_acid" : "sulfuric_acid";
        asset.acceptedCatalystIds = aspirin ? new[] { "phosphoric_acid" } : new[] { "sulfuric_acid" };
        asset.catalystSourceIds = aspirin ? new[] { "phosphoric_acid", "water" } :
            new[] { "sulfuric_acid", "water" };
        asset.startingMaterialOptions = aspirin ? new[] { "salicylic_acid", "benzoic_acid" } : new[] { "benzoic_acid" };
        asset.secondReactantOptions = aspirin ? new[] { "ethanoic_anhydride", "ethanoic_acid" } : new[] { "ethanol", "methanol" };
        asset.initialStartingMaterialId = aspirin ? "" : "benzoic_acid";
        asset.startingMaterialLocked = !aspirin;
        asset.initialSecondReactantId = "";
        asset.initialBathPlaced = !aspirin;
        asset.initialVesselPrepared = !aspirin;
        asset.runDurationSeconds = 6f;
        if (!ReactionSetupEvaluator.Evaluate(asset, new ReactionSetupConfiguration {
            startingMaterialId = asset.targetStartingMaterialId,
            secondReactantId = asset.targetSecondReactantId,
            catalystId = asset.targetCatalystId,
            bathPlaced = true, vesselPrepared = true, heaterDocked = true }).canRun)
            throw new InvalidOperationException("Room 4 route is invalid: " + asset.levelId);
        EditorUtility.SetDirty(asset);
    }
    private static ReactionSetupDefinition GetAsset(string name)
    {
        string path = Folder + "/" + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<ReactionSetupDefinition>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<ReactionSetupDefinition>();
        AssetDatabase.CreateAsset(asset, path); return asset;
    }
}
