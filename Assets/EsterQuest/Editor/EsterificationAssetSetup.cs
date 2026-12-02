using System;
using UnityEditor;
using UnityEngine;

internal static class EsterificationAssetSetup
{
    private const string Folder =
        "Assets/EsterQuest/Data/Esterification";

    [MenuItem("Tools/EsterQuest/Room 3/Apply Reaction Assets")]
    public static void ApplyFromCommandLine()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
        {
            AssetDatabase.CreateFolder(
                "Assets/EsterQuest/Data", "Esterification");
        }

        ApplyLevel1();
        ApplyLevel2();
        ApplyLevel3();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Room 3 reaction assets authored and validated.");
    }

    private static void ApplyLevel1()
    {
        ReactionPuzzleDefinition asset = GetAsset("Room3Level1");
        asset.levelId = "room3_level1";
        asset.mode = ReactionPuzzleMode.PushToCombine;
        asset.objective = "Create ethyl ethanoate.";
        asset.completionObjective = "Proceed to the next room.";
        asset.successMessage = "The model produced an ester and water. Present the ester to Chemist B.";
        asset.components = new[]
        {
            Component("ethanoic_acid", "Ethanoic acid", "CH3COOH",
                "Carboxylic acid reactant."),
            Component("ethanol", "Ethanol", "CH3CH2OH",
                "Alcohol reactant."),
            Component("methanol", "Methanol", "CH3OH",
                "Alternate alcohol reactant."),
            Component("ethyl_ethanoate", "Ethyl ethanoate",
                "CH3COOCH2CH3", "Ester product."),
            Component("methyl_ethanoate", "Methyl ethanoate",
                "CH3COOCH3", "Alternate ester product."),
            Component("water", "Water", "H2O", "Co-product.")
        };
        asset.slots = new[]
        {
            Slot("acid", "Acid input", ReactionSlotRole.Reactant, true,
                "ethanoic_acid"),
            Slot("alcohol", "Alcohol input", ReactionSlotRole.Reactant, true,
                "ethanol", "methanol")
        };
        asset.transformations = new[]
        {
            Transform("ethanoic_acid", "ethanol", "ethyl_ethanoate", true,
                "fruity or solvent-like", "disc_ethyl_ethanoate"),
            Transform("ethanoic_acid", "methanol", "methyl_ethanoate", false,
                "fruity", "disc_methyl_ethanoate")
        };
        asset.feedbackRules = Array.Empty<ReactionFeedbackRule>();
        Save(asset);
    }

    private static void ApplyLevel2()
    {
        ReactionPuzzleDefinition asset = GetAsset("Room3Level2");
        asset.levelId = "room3_level2";
        asset.mode = ReactionPuzzleMode.PushToCombine;
        asset.objective = "Create propyl ethanoate.";
        asset.completionObjective = "Proceed to the next room.";
        asset.successMessage = "The model produced an ester and water. Present the ester to Chemist B.";
        asset.components = new[]
        {
            Component("ethanoic_acid", "Ethanoic acid", "CH3COOH",
                "Carboxylic acid reactant."),
            Component("propanoic_acid", "Propanoic acid", "CH3CH2COOH",
                "Alternate carboxylic acid reactant."),
            Component("ethanol", "Ethanol", "CH3CH2OH",
                "Alternate alcohol reactant."),
            Component("propan_1_ol", "Propan-1-ol", "CH3CH2CH2OH",
                "Alcohol reactant."),
            Component("propyl_ethanoate", "Propyl ethanoate",
                "C5H10O2", "Expected ester."),
            Component("water", "Water", "H2O", "Expected co-product."),
            Component("ethyl_propanoate", "Ethyl propanoate",
                "C5H10O2", "Alternate ester product."),
            Component("ethyl_ethanoate", "Ethyl ethanoate",
                "CH3COOCH2CH3", "Alternate ester product."),
            Component("propyl_propanoate", "Propyl propanoate",
                "C6H12O2", "Alternate ester product.")
        };
        asset.slots = new[]
        {
            Slot("acid", "Acid input", ReactionSlotRole.Reactant, true,
                "ethanoic_acid", "propanoic_acid"),
            Slot("alcohol", "Alcohol input", ReactionSlotRole.Reactant, true,
                "ethanol", "propan_1_ol")
        };
        asset.transformations = new[]
        {
            Transform("ethanoic_acid", "propan_1_ol", "propyl_ethanoate", true,
                "fruity, pear-like", "disc_propyl_ethanoate"),
            Transform("propanoic_acid", "ethanol", "ethyl_propanoate", false,
                "fruity/pineapple-like", "disc_ethyl_propanoate"),
            Transform("ethanoic_acid", "ethanol", "ethyl_ethanoate", false,
                "fruity or solvent-like", "disc_ethyl_ethanoate"),
            Transform("propanoic_acid", "propan_1_ol", "propyl_propanoate", false,
                "fruity", "disc_propyl_propanoate")
        };
        asset.feedbackRules = Array.Empty<ReactionFeedbackRule>();
        Save(asset);
    }

    private static void ApplyLevel3()
    {
        ReactionPuzzleDefinition asset = GetAsset("Room3Level3");
        asset.levelId = "room3_level3";
        asset.mode = ReactionPuzzleMode.PushToCombine;
        asset.objective = "Create methyl salicylate.";
        asset.completionObjective = "Proceed to the Reaction Setup Wing.";
        asset.successMessage = "The model produced an ester and water. Present the ester to Chemist B.";
        asset.components = new[]
        {
            Component("salicylic_acid", "Salicylic acid", "C6H4(OH)COOH",
                "Carboxylic acid with an adjacent phenolic hydroxyl."),
            Component("benzoic_acid", "Benzoic acid", "C6H5COOH",
                "Ringed carboxylic acid without a phenolic hydroxyl."),
            Component("methanol", "Methanol", "CH3OH", "Alcohol reactant."),
            Component("ethanol", "Ethanol", "CH3CH2OH", "Alternate alcohol reactant."),
            Component("benzyl_alcohol", "Benzyl alcohol", "C6H5CH2OH",
                "Ring with an alcohol hydroxyl on the CH2 side chain."),
            Component("methyl_salicylate", "Methyl salicylate", "C8H8O3",
                "Salicylate ester product."),
            Component("ethyl_salicylate", "Ethyl salicylate", "C9H10O3",
                "Alternate salicylate ester product."),
            Component("benzyl_salicylate", "Benzyl salicylate", "C14H12O3",
                "Alternate salicylate ester product."),
            Component("methyl_benzoate", "Methyl benzoate",
                "C8H8O2", "Alternate benzoate ester product."),
            Component("ethyl_benzoate", "Ethyl benzoate",
                "C9H10O2", "Alternate benzoate ester product."),
            Component("benzyl_benzoate", "Benzyl benzoate",
                "C14H12O2", "Alternate benzoate ester product."),
            Component("water", "Water", "H2O", "Co-product.")
        };
        asset.slots = new[]
        {
            Slot("acid", "Acid input", ReactionSlotRole.Reactant, true,
                "salicylic_acid", "benzoic_acid"),
            Slot("alcohol", "Alcohol input", ReactionSlotRole.Reactant, true,
                "methanol", "ethanol", "benzyl_alcohol")
        };
        asset.transformations = new[]
        {
            Transform("salicylic_acid", "methanol", "methyl_salicylate", true,
                "wintergreen-like", "disc_methyl_salicylate"),
            Transform("salicylic_acid", "ethanol", "ethyl_salicylate", false,
                "spicy, anisic, wintergreen-like", "disc_ethyl_salicylate"),
            Transform("salicylic_acid", "benzyl_alcohol", "benzyl_salicylate", false,
                "faint, sweet, floral", "disc_benzyl_salicylate"),
            Transform("benzoic_acid", "methanol", "methyl_benzoate", false,
                "heavy floral with fruity undertones", "disc_methyl_benzoate"),
            Transform("benzoic_acid", "ethanol", "ethyl_benzoate", false,
                "warm, heavy, floral-fruity", "disc_ethyl_benzoate"),
            Transform("benzoic_acid", "benzyl_alcohol", "benzyl_benzoate", false,
                "faint, sweet, balsamic", "disc_benzyl_benzoate")
        };
        asset.feedbackRules = Array.Empty<ReactionFeedbackRule>();
        Save(asset);
    }

    private static ReactionPuzzleDefinition GetAsset(string name)
    {
        string path = $"{Folder}/{name}.asset";
        ReactionPuzzleDefinition asset = AssetDatabase.LoadAssetAtPath<
            ReactionPuzzleDefinition>(path);
        if (asset != null)
        {
            return asset;
        }

        asset = ScriptableObject.CreateInstance<ReactionPuzzleDefinition>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void Save(ReactionPuzzleDefinition asset)
    {
        if (!asset.TryValidate(out string error))
        {
            throw new InvalidOperationException(
                $"Invalid {asset.levelId}: {error}");
        }

        EditorUtility.SetDirty(asset);
    }

    private static ReactionComponentDefinition Component(
        string id, string displayName, string formula, string description)
    {
        return new ReactionComponentDefinition
        {
            componentId = id,
            displayName = displayName,
            formula = formula,
            description = description
        };
    }

    private static ReactionSlotDefinition Slot(
        string id, string label, ReactionSlotRole role, bool isPushInput,
        params string[] accepted)
    {
        return new ReactionSlotDefinition
        {
            slotId = id,
            label = label,
            role = role,
            isPushInput = isPushInput,
            acceptedComponentIds = accepted
        };
    }

    private static ReactionTransformationDefinition Transform(
        string acid, string alcohol, string ester, bool target,
        string scent, string journal)
    {
        return new ReactionTransformationDefinition
        {
            reactantComponentIds = new[] { acid, alcohol },
            productComponentIds = new[] { ester, "water" },
            representationNote = "Simplified reversible model: " +
                acid.Replace('_', ' ') + " + " + DisplayAlcohol(alcohol) +
                " <-> " + ester.Replace('_', ' ') +
                " + water. Some reactants may remain; contact alone does not react.",
            acidDerivedFragment = AcidFragment(acid),
            alcoholDerivedFragment = AlcoholFragment(alcohol),
            retainedGroupNote = acid == "salicylic_acid"
                ? "Phenolic -OH unchanged" : string.Empty,
            isTarget = target,
            scentDescription = scent,
            journalEntryId = journal
        };
    }

    private static string DisplayAlcohol(string alcohol)
    {
        return alcohol == "propan_1_ol"
            ? "propan-1-ol" : alcohol.Replace('_', ' ');
    }

    private static string AcidFragment(string acid)
    {
        switch (acid)
        {
            case "ethanoic_acid": return "CH3-C(=O)-";
            case "propanoic_acid": return "CH3CH2-C(=O)-";
            case "salicylic_acid": return "HO-C6H4-C(=O)-";
            case "benzoic_acid": return "C6H5-C(=O)-";
            default: throw new ArgumentOutOfRangeException(nameof(acid), acid,
                "Unknown acid fragment.");
        }
    }

    private static string AlcoholFragment(string alcohol)
    {
        switch (alcohol)
        {
            case "methanol": return "-O-CH3";
            case "ethanol": return "-O-CH2CH3";
            case "propan_1_ol": return "-O-CH2CH2CH3";
            case "benzyl_alcohol": return "-O-CH2-C6H5";
            default: throw new ArgumentOutOfRangeException(nameof(alcohol), alcohol,
                "Unknown alcohol fragment.");
        }
    }

}
