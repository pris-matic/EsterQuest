using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FunctionalGroupHallLevel3SceneSetup
{
    private const string HallPath =
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity";
    private const string FinalLevelName = "Level2-3_Mastery ";
    private const string Objective =
        "Identify the arene, hydroxyl, and carboxylic acid features " +
        "in salicylic acid.";
    private const string ResearchHint =
        "Salicylic acid contains an arene ring, a hydroxyl group, " +
        "and a carboxylic acid group. Its -OH is attached directly " +
        "to the arene, so the hydroxyl is phenolic.";

    [MenuItem(
        "Tools/EsterQuest/Room 2/Apply Level 3 Functional Groups")]
    public static void Apply()
    {
        Scene previousActive = SceneManager.GetActiveScene();
        bool openedScene = false;
        Scene hall = SceneManager.GetSceneByPath(HallPath);

        try
        {
            if (!hall.IsValid() || !hall.isLoaded)
            {
                hall = EditorSceneManager.OpenScene(
                    HallPath,
                    OpenSceneMode.Additive);
                openedScene = true;
            }

            if (hall.isDirty)
            {
                throw new InvalidOperationException(
                    "Functional Group Hall has unsaved changes. Save or " +
                    "revert them before applying the Level 3 setup.");
            }

            GameObject finalLevel = Find(hall, FinalLevelName);
            if (finalLevel == null)
            {
                throw new InvalidOperationException(
                    $"Functional Group Hall is missing '{FinalLevelName}'.");
            }

            ConfigureObjective(finalLevel);
            ConfigureResearchHint(finalLevel);
            ConfigureChallenge(finalLevel);

            EditorSceneManager.MarkSceneDirty(hall);
            EditorSceneManager.SaveScene(hall);
            Debug.Log(
                "Functional Group Hall Level 3 now tests arene, " +
                "hydroxyl, and carboxylic acid recognition with three " +
                "submission tables and six reference samples.");
        }
        finally
        {
            if (openedScene && hall.IsValid() && hall.isLoaded)
            {
                EditorSceneManager.CloseScene(hall, true);
            }

            if (previousActive.IsValid() && previousActive.isLoaded)
            {
                SceneManager.SetActiveScene(previousActive);
            }
        }
    }

    private static void ConfigureObjective(GameObject finalLevel)
    {
        LevelManager manager =
            finalLevel.GetComponentInChildren<LevelManager>(true);
        if (manager == null || manager.GetLevelId() != "room2_level3")
        {
            throw new InvalidOperationException(
                "Level2-3_Mastery requires its room2_level3 " +
                "LevelManager.");
        }

        SetString(manager, "initialObjective", Objective);
    }

    private static void ConfigureResearchHint(GameObject finalLevel)
    {
        GameObject hintObject = Find(
            finalLevel,
            "ResearchNote_SalicylicAcid");
        InteractableObject hint = hintObject != null
            ? hintObject.GetComponent<InteractableObject>()
            : null;
        if (hint == null)
        {
            throw new InvalidOperationException(
                "Level2-3_Mastery requires ResearchNote_SalicylicAcid.");
        }

        SetString(hint, "interactionMessage", ResearchHint);
    }

    private static void ConfigureChallenge(GameObject finalLevel)
    {
        GameObject analyzers = Find(finalLevel, "Analyzers");
        GameObject samples = Find(finalLevel, "Samples");
        if (analyzers == null || samples == null)
        {
            throw new InvalidOperationException(
                "Level2-3_Mastery requires Analyzers and Samples roots.");
        }

        SampleSubmissionSlot arene = GetOrRenameTable(
            analyzers,
            "AreneSubmissionTable",
            "PhenolSubmissionTable");
        SampleSubmissionSlot acid = GetRequiredTable(
            analyzers,
            "CarboxylicAcidSubmissionTable");
        SampleSubmissionSlot hydroxyl = GetOrCloneTable(
            analyzers,
            "HydroxylSubmissionTable",
            arene);

        ConfigureTable(
            arene,
            "Arene Reference Input",
            new Vector3(-10.15f, -0.05f, 0f));
        ConfigureTable(
            hydroxyl,
            "Hydroxyl Reference Input",
            new Vector3(-5.15f, -0.05f, 0f));
        ConfigureTable(
            acid,
            "Carboxylic Acid Reference Input",
            new Vector3(0.05f, -0.05f, 0f));

        CombinedSampleAnalyzer analyzer =
            analyzers.GetComponentInChildren<CombinedSampleAnalyzer>(true);
        if (analyzer == null)
        {
            throw new InvalidOperationException(
                "Level2-3_Mastery requires its combined analyzer.");
        }

        ConfigureAnalyzer(analyzer, arene, hydroxyl, acid);
        ConfigureSamples(samples);
        ValidateChallenge(analyzers, samples, analyzer);
    }

    private static SampleSubmissionSlot GetOrRenameTable(
        GameObject root,
        string targetName,
        string legacyName)
    {
        GameObject target = Find(root, targetName);
        if (target == null)
        {
            target = Find(root, legacyName);
            if (target != null)
            {
                target.name = targetName;
            }
        }

        SampleSubmissionSlot slot = target != null
            ? target.GetComponent<SampleSubmissionSlot>()
            : null;
        if (slot == null)
        {
            throw new InvalidOperationException(
                $"Level 3 requires '{targetName}' or '{legacyName}'.");
        }

        return slot;
    }

    private static SampleSubmissionSlot GetRequiredTable(
        GameObject root,
        string name)
    {
        GameObject target = Find(root, name);
        SampleSubmissionSlot slot = target != null
            ? target.GetComponent<SampleSubmissionSlot>()
            : null;
        if (slot == null)
        {
            throw new InvalidOperationException(
                $"Level 3 requires submission table '{name}'.");
        }

        return slot;
    }

    private static SampleSubmissionSlot GetOrCloneTable(
        GameObject root,
        string name,
        SampleSubmissionSlot template)
    {
        GameObject existing = Find(root, name);
        if (existing != null)
        {
            SampleSubmissionSlot existingSlot =
                existing.GetComponent<SampleSubmissionSlot>();
            if (existingSlot == null)
            {
                throw new InvalidOperationException(
                    $"'{name}' exists without SampleSubmissionSlot.");
            }

            return existingSlot;
        }

        GameObject clone = UnityEngine.Object.Instantiate(
            template.gameObject,
            root.transform);
        clone.name = name;
        Undo.RegisterCreatedObjectUndo(clone, $"Create {name}");
        return clone.GetComponent<SampleSubmissionSlot>();
    }

    private static void ConfigureTable(
        SampleSubmissionSlot table,
        string displayName,
        Vector3 localPosition)
    {
        table.transform.localPosition = localPosition;
        table.transform.localRotation = Quaternion.identity;
        table.transform.localScale = new Vector3(3f, 1f, 1f);
        SetString(table, "stationDisplayName", displayName);
        SetString(table, "interactionMessage", displayName);
        EditorUtility.SetDirty(table.gameObject);
    }

    private static void ConfigureAnalyzer(
        CombinedSampleAnalyzer analyzer,
        SampleSubmissionSlot arene,
        SampleSubmissionSlot hydroxyl,
        SampleSubmissionSlot acid)
    {
        SerializedObject serialized = new SerializedObject(analyzer);
        serialized.Update();
        serialized.FindProperty("areneSubmissionSlot")
            .objectReferenceValue = arene;
        serialized.FindProperty("hydroxylSubmissionSlot")
            .objectReferenceValue = hydroxyl;
        serialized.FindProperty("carboxylicAcidSubmissionSlot")
            .objectReferenceValue = acid;
        serialized.FindProperty("correctAreneSampleId").stringValue =
            "methylbenzene";
        serialized.FindProperty("correctHydroxylSampleId").stringValue =
            "isopropanol";
        serialized.FindProperty("correctCarboxylicAcidSampleId")
            .stringValue = "ethanoic_acid";
        serialized.FindProperty("noSamplesMessage").stringValue =
            "Analysis cannot begin.\n\nSubmit one reference sample " +
            "to each of the three tables.";
        serialized.FindProperty("missingAreneMessage").stringValue =
            "Analysis incomplete.\n\nThe arene reference table is empty.";
        serialized.FindProperty("missingHydroxylMessage").stringValue =
            "Analysis incomplete.\n\nThe hydroxyl reference table is empty.";
        serialized.FindProperty("missingCarboxylicAcidMessage")
            .stringValue =
            "Analysis incomplete.\n\nThe carboxylic acid reference " +
            "table is empty.";
        serialized.FindProperty("incorrectAreneMessage").stringValue =
            "Arene pattern mismatch.\n\nA carbon ring alone is not " +
            "enough. Compare its bonding pattern with the aromatic ring " +
            "in salicylic acid.";
        serialized.FindProperty("incorrectHydroxylMessage").stringValue =
            "Hydroxyl pattern mismatch.\n\nFind a reference containing " +
            "-OH, then compare where that group is attached in salicylic " +
            "acid.";
        serialized.FindProperty("incorrectCarboxylicAcidMessage")
            .stringValue =
            "Carboxylic acid pattern mismatch.\n\nLook for C=O and -OH " +
            "attached to the same carbon.";
        serialized.FindProperty("successMessage").stringValue =
            "Analysis complete.\n\nSalicylic acid contains an arene " +
            "ring, a hydroxyl group, and a carboxylic acid group. Its -OH " +
            "is bonded directly to the arene, so that hydroxyl is " +
            "phenolic rather than an alcohol group.";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(analyzer);
    }

    private static void ConfigureSamples(GameObject samplesRoot)
    {
        MoleculeSample methylbenzene = GetOrRenameSample(
            samplesRoot,
            "Sample_Methylbenzene",
            "Sample_Phenol");
        MoleculeSample ethanoicAcid = GetOrRenameSample(
            samplesRoot,
            "Sample_EthanoicAcid",
            "Sample_BenzoicAcid",
            "Sample_PropanoicAcid");
        MoleculeSample isopropanol = GetRequiredSample(
            samplesRoot,
            "Sample_Isopropanol");
        MoleculeSample ethylAcetate = GetRequiredSample(
            samplesRoot,
            "Sample_EthylAcetate");
        MoleculeSample propanone = GetRequiredSample(
            samplesRoot,
            "Sample_Propanone");
        MoleculeSample cyclohexane = GetOrCloneSample(
            samplesRoot,
            "Sample_Cyclohexane",
            propanone);

        ConfigureSample(
            methylbenzene,
            "methylbenzene",
            "Methylbenzene",
            "Methylbenzene\nC6H5-CH3",
            new Vector3(-17.02f, 21.75f, 0f));
        ConfigureSample(
            isopropanol,
            "isopropanol",
            "Isopropanol",
            "Isopropanol\nCH3-CH(OH)-CH3",
            new Vector3(-20f, 18f, 0f));
        ConfigureSample(
            ethanoicAcid,
            "ethanoic_acid",
            "Ethanoic Acid",
            "Ethanoic Acid\nCH3-COOH",
            new Vector3(-14f, 18f, 0f));
        ConfigureSample(
            cyclohexane,
            "cyclohexane",
            "Cyclohexane",
            "Cyclohexane\nC6H12",
            new Vector3(-8f, 18f, 0f));
        ConfigureSample(
            ethylAcetate,
            "ethyl_acetate",
            "Ethyl Acetate",
            "Ethyl Acetate\nCH3-CO-O-CH2-CH3",
            new Vector3(-23.78f, 21.75f, 0f));
        ConfigureSample(
            propanone,
            "propanone",
            "Propanone",
            "Propanone\nCH3-C(=O)-CH3",
            new Vector3(-10.64f, 21.75f, 0f));

        var keep = new HashSet<MoleculeSample>
        {
            methylbenzene,
            isopropanol,
            ethanoicAcid,
            cyclohexane,
            ethylAcetate,
            propanone
        };
        foreach (MoleculeSample sample in
            samplesRoot.GetComponentsInChildren<MoleculeSample>(true))
        {
            if (!keep.Contains(sample))
            {
                Undo.DestroyObjectImmediate(sample.gameObject);
            }
        }
    }

    private static MoleculeSample GetOrRenameSample(
        GameObject root,
        string targetName,
        params string[] legacyNames)
    {
        GameObject target = Find(root, targetName);
        if (target == null)
        {
            foreach (string legacyName in legacyNames)
            {
                target = Find(root, legacyName);
                if (target != null)
                {
                    target.name = targetName;
                    break;
                }
            }
        }

        MoleculeSample sample = target != null
            ? target.GetComponent<MoleculeSample>()
            : null;
        if (sample == null)
        {
            throw new InvalidOperationException(
                $"Level 3 requires '{targetName}' or a known legacy sample.");
        }

        return sample;
    }

    private static MoleculeSample GetRequiredSample(
        GameObject root,
        string name)
    {
        GameObject target = Find(root, name);
        MoleculeSample sample = target != null
            ? target.GetComponent<MoleculeSample>()
            : null;
        if (sample == null)
        {
            throw new InvalidOperationException(
                $"Level 3 requires sample '{name}'.");
        }

        return sample;
    }

    private static MoleculeSample GetOrCloneSample(
        GameObject root,
        string name,
        MoleculeSample template)
    {
        GameObject existing = Find(root, name);
        if (existing != null)
        {
            MoleculeSample existingSample =
                existing.GetComponent<MoleculeSample>();
            if (existingSample == null)
            {
                throw new InvalidOperationException(
                    $"'{name}' exists without MoleculeSample.");
            }

            return existingSample;
        }

        GameObject clone = UnityEngine.Object.Instantiate(
            template.gameObject,
            root.transform);
        clone.name = name;
        Undo.RegisterCreatedObjectUndo(clone, $"Create {name}");
        return clone.GetComponent<MoleculeSample>();
    }

    private static void ConfigureSample(
        MoleculeSample sample,
        string id,
        string displayName,
        string label,
        Vector3 localPosition)
    {
        sample.transform.localPosition = localPosition;
        sample.transform.localRotation = Quaternion.identity;
        sample.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

        SerializedObject serialized = new SerializedObject(sample);
        serialized.Update();
        serialized.FindProperty("sampleId").stringValue = id;
        serialized.FindProperty("sampleDisplayName").stringValue =
            displayName;
        serialized.FindProperty("promptText").stringValue =
            "Press E to select";
        serialized.FindProperty("interactionMessage").stringValue =
            $"{displayName} reference sample.";
        serialized.FindProperty("journalEntryId").stringValue = string.Empty;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        TMP_Text[] labels = sample.GetComponentsInChildren<TMP_Text>(true);
        if (labels.Length == 0)
        {
            throw new InvalidOperationException(
                $"Sample '{sample.name}' has no text label.");
        }

        foreach (TMP_Text text in labels)
        {
            text.text = label;
            EditorUtility.SetDirty(text);
        }

        EditorUtility.SetDirty(sample.gameObject);
        EditorUtility.SetDirty(sample);
    }

    private static void ValidateChallenge(
        GameObject analyzers,
        GameObject samples,
        CombinedSampleAnalyzer analyzer)
    {
        SampleSubmissionSlot[] tables =
            analyzers.GetComponentsInChildren<SampleSubmissionSlot>(true);
        MoleculeSample[] moleculeSamples =
            samples.GetComponentsInChildren<MoleculeSample>(true);
        CombinedSampleAnalyzer[] combined =
            analyzers.GetComponentsInChildren<CombinedSampleAnalyzer>(true);

        if (tables.Length != 3 || moleculeSamples.Length != 6 ||
            combined.Length != 1 || combined[0] != analyzer)
        {
            throw new InvalidOperationException(
                "Level 3 setup validation failed: expected three tables, " +
                "six samples, and one combined analyzer.");
        }
    }

    private static void SetString(
        UnityEngine.Object target,
        string propertyName,
        string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.Update();
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException(
                $"{target.name} is missing serialized field " +
                $"'{propertyName}'.");
        }

        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            GameObject match = Find(root, name);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static GameObject Find(GameObject root, string name)
    {
        foreach (Transform child in
            root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name)
            {
                return child.gameObject;
            }
        }

        return null;
    }
}
