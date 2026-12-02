using UnityEditor;

// Narrow authoring pass for the approved vessel-loading update. It avoids
// rebuilding the other rooms when run from a saved project or a QA copy.
public static class Room4Room6CarryApply
{
    [MenuItem("Tools/EsterQuest/Apply Room 4 Vessel and Room 6 Carry")]
    public static void ApplyFromCommandLine()
    {
        CohesionSceneApply.CompileDialogueOnly();
        ReactionSetupWingSceneSetup.ApplyFromCommandLine();
        AspirinApplicationChamberSceneSetup.ApplyFromCommandLine();
        AssetDatabase.SaveAssets();
    }
}
