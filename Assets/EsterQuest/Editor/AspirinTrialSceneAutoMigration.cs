using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// The project is often open in Unity while the source is edited. Apply this
// one-time scene migration after Unity imports the new scripts, without
// requiring a second editor instance or leaving the old cards in the scene.
[InitializeOnLoad]
internal static class AspirinTrialSceneAutoMigration
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private static bool attempted;

    static AspirinTrialSceneAutoMigration()
    {
        EditorApplication.delayCall += ApplyWhenReady;
    }

    private static void ApplyWhenReady()
    {
        if (attempted) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += ApplyWhenReady;
            return;
        }
        attempted = true;
        try
        {
            if (!File.Exists(ScenePath)) return;
            string savedScene = File.ReadAllText(ScenePath);
            if (savedScene.Contains("m_Name: Room6GuideWall") &&
                !savedScene.Contains("m_Name: Room6LowerRowSightline") &&
                savedScene.Contains("m_Name: StarterToPreparationBelt") &&
                savedScene.Contains("m_Name: PreparedFlaskBelt") &&
                savedScene.Contains("m_Name: ReactionToIsolationBelt") &&
                savedScene.Contains("m_Name: CrudeToWorkupBelt") &&
                !savedScene.Contains("m_Name: CrudeDiagnosticBelt") &&
                !savedScene.Contains("m_Name: PolishedToMentorBelt") &&
                savedScene.Contains("m_Name: Station4ProcessGuard") &&
                savedScene.Contains("m_Name: Push_WarmBath") &&
                savedScene.Contains("m_Name: Push_ReactionVessel") &&
                savedScene.Contains("m_Name: Station4PaperFeedLever") &&
                savedScene.Contains("m_Name: Station4VacuumCoupler") &&
                savedScene.Contains("m_Name: Station4MatchingPaperFeedRail") &&
                savedScene.Contains("m_Name: Station4SmallPaperFeedRail") &&
                savedScene.Contains("m_Name: Station4ReceivingFlask") &&
                savedScene.Contains("m_Name: Station4EarlyReceivingFlask") &&
                savedScene.Contains("m_Name: Station4EarlyFittedPaper") &&
                savedScene.Contains("m_Name: Station4EarlyVacuumHose") &&
                savedScene.Contains("m_Name: Station4FilterFeedRouteV4") &&
                savedScene.Contains("m_Name: CatalystPhosphoricBottle") &&
                savedScene.Contains("m_Name: CatalystWaterBottle") &&
                savedScene.Contains("m_Name: CatalystChargeTray") &&
                savedScene.Contains("m_Name: WorkupWarmEthanol") &&
                savedScene.Contains("m_Name: WorkupSpecimenVisual") &&
                savedScene.Contains("m_Name: WorkupColdRinseWater") &&
                savedScene.Contains("m_Name: WorkupHotRinseWater") &&
                savedScene.Contains("m_Name: Station4VialReceiver") &&
                savedScene.Contains("m_Name: Station4IceWaterSource") &&
                savedScene.Contains("m_Name: Station4QuenchReceiver") &&
                savedScene.Contains("m_Name: Station4EastWestLayoutV2") &&
                !savedScene.Contains("m_Name: CrudeColdRinse") &&
                !savedScene.Contains("m_Name: WorkupFinalColdWash") &&
                !savedScene.Contains("m_Name: QualityCheck") &&
                !savedScene.Contains("m_Name: StructureAnalyzer")) return;
            if (savedScene.Contains("Room6_ConnectedTrial"))
                AspirinApplicationChamberSceneSetup.RebuildFromCommandLine();
            else
                AspirinApplicationChamberSceneSetup.ApplyFromCommandLine();
            Debug.Log("Connected Room 6 trial scene migration completed.");
        }
        catch (Exception error)
        {
            Debug.LogError("Connected Room 6 scene migration failed: " + error);
        }
    }
}
