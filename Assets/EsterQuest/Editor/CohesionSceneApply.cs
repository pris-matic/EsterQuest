using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

// Builds the saved room layouts and characters after the scripts and Ink JSON
// have been imported. Useful for a reproducible authoring pass.
public static class CohesionSceneApply
{
    [MenuItem("Tools/EsterQuest/Apply Room 2, 4 and 5 Cohesion")]
    public static void ApplyFromCommandLine()
    {
        CompileDialogueOnly();
        Stage1NpcSceneSetup.ApplyNpcPlaceholderSetup();
        ReactionSetupWingSceneSetup.ApplyFromCommandLine();
        PurificationLabSceneSetup.ApplyFromCommandLine();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/EsterQuest/Compile Dialogue Only")]
    public static void CompileDialogueOnly()
    {
        const string sourcePath =
            "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.ink";
        const string outputPath =
            "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";
        var errors = new List<string>();
        var compiler = new Ink.Compiler(File.ReadAllText(sourcePath),
            new Ink.Compiler.Options {
                sourceFilename = sourcePath,
                errorHandler = (message, kind) => {
                    if (kind == Ink.ErrorType.Error) errors.Add(message);
                }
            });
        Ink.Runtime.Story story = compiler.Compile();
        if (story == null || errors.Count != 0)
            throw new InvalidOperationException(
                "Ink dialogue failed to compile: " +
                string.Join("; ", errors));
        File.WriteAllText(outputPath, story.ToJson());
        AssetDatabase.ImportAsset(outputPath,
            ImportAssetOptions.ForceUpdate);
    }
}
