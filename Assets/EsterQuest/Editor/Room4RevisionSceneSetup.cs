using UnityEditor;

public static class Room4RevisionSceneSetup
{
    [MenuItem("Tools/EsterQuest/Room 4/Apply Revised Design And Camera Zones")]
    public static void ApplyFromCommandLine()
    {
        ReactionSetupWingSceneSetup.ApplyFromCommandLine();
        RoomCameraZoneSceneSetup.ApplyFromCommandLine();
    }
}
