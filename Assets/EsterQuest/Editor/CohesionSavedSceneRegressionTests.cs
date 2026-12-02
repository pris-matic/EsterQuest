using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CohesionSavedSceneRegressionTests
{
    [Test]
    public void RoomTwoChemistAStartsInwardFromTheEastWall()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity",
            OpenSceneMode.Additive);
        try
        {
            Transform chemist = Find(scene, "SeniorChemist_A_Room2_Placeholder");
            Transform approach = Find(scene, "First_Approach");
            Collider2D eastWall = Find(scene, "Wall_East_Upper")
                .GetComponent<Collider2D>();
            Assert.That(chemist.position.x, Is.LessThan(eastWall.bounds.min.x - 7f));
            Assert.That(approach.position.x,
                Is.EqualTo(chemist.position.x).Within(0.01f));
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void RoomFourKeepsAnalyzerAndResultsTogetherAwayFromChemistTable()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity",
            OpenSceneMode.Additive);
        try
        {
            foreach (string bayName in new[] { "Room4_Level1", "Room4_Level2" })
            {
                Transform bay = Find(scene, bayName);
                Transform analyzer = bay.Find("ReactionRig/SetupDisplay/AnalyzerArtSlots");
                Transform shelf = bay.Find("OutputShelf");
                Transform chemistTable = bay.Find("InspectionTable");
                Assert.That(analyzer && shelf && chemistTable, Is.True, bayName);
                Assert.That(Vector2.Distance(analyzer.position, shelf.position),
                    Is.LessThan(11f), bayName + " output bench should sit beside analyzer");
                Assert.That(Vector2.Distance(chemistTable.position, shelf.position),
                    Is.GreaterThan(12f), bayName + " inspection table should be separate");
            }
            Transform iceBath = Find(scene, "LooseIceBath");
            Transform secondShelf = Find(scene, "Room4_Level2").Find("OutputShelf");
            Assert.That(Mathf.Abs(iceBath.position.y - secondShelf.position.y),
                Is.GreaterThan(8f), "The loose ice bath cannot overlap the result bench.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void RoomFiveShowsTwoBenchesAndHandsOffToKnownFinalLevel()
    {
        Scene lab = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity",
            OpenSceneMode.Additive);
        Scene final = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity",
            OpenSceneMode.Additive);
        try
        {
            foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
            {
                Transform bay = Find(lab, bayName);
                Transform bench = bay.Find("BenchArtSlot");
                Transform inspect = bay.Find("ChemistDInspectionTable");
                Transform result = bay.Find(bayName == "Room5_Level1"
                    ? "ProductCollectionSlot" : "WorkupResultShelf");
                Assert.That(bench && inspect && result, Is.True, bayName);
                Assert.That(bay.GetComponent<PurificationBenchController2D>(), Is.Not.Null);
                Assert.That(Vector2.Distance(result.position, inspect.position),
                    Is.GreaterThan(2.5f), bayName + " needs a deliberate jar handoff");
            }
            LevelManager finalManager = Find(final,
                "Room6-AspirinApplicationChamber").GetComponent<LevelManager>();
            Assert.That(finalManager.GetLevelId(), Is.EqualTo("room6_level1"));
            SceneTransitionTrigger exit = Find(lab,
                "ExitToAspirinApplicationChamber")
                .GetComponent<SceneTransitionTrigger>();
            Assert.That(exit, Is.Not.Null);
            var serialized = new SerializedObject(exit);
            Assert.That(serialized.FindProperty("targetSceneName").stringValue,
                Is.EqualTo(final.name));
            Assert.That(serialized.FindProperty("requiredLevelId").stringValue,
                Is.EqualTo("room5_level2"));
            Assert.That(Find(final, "Room6-AspirinApplicationChamber")
                .Find("ArrivalTrigger")?.GetComponent<LevelEntryTrigger>(),
                Is.Not.Null);
        }
        finally
        {
            EditorSceneManager.CloseScene(final, true);
            EditorSceneManager.CloseScene(lab, true);
        }
    }

    [Test]
    public void RoomFiveCameraZonesAndLabmateRoutesReachBothBenchAreas()
    {
        Scene lab = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity",
            OpenSceneMode.Additive);
        try
        {
            Transform first = Find(lab, "Room5_Level1");
            Transform second = Find(lab, "Room5_Level2");
            RoomCameraZone2D firstZone = Find(lab, "CameraZone_room5_1")
                .GetComponent<RoomCameraZone2D>();
            RoomCameraZone2D secondZone = Find(lab, "CameraZone_room5_2")
                .GetComponent<RoomCameraZone2D>();
            Assert.That(firstZone.Contains(first.Find("BenchArtSlot").position), Is.True);
            Assert.That(firstZone.Contains(second.Find("BenchArtSlot").position), Is.False);
            Assert.That(secondZone.Contains(second.Find("BenchArtSlot").position), Is.True);
            Assert.That(secondZone.Contains(first.Find("BenchArtSlot").position), Is.False);
            Assert.That(firstZone.VisibleWallBounds, Is.Not.Null);
            Assert.That(secondZone.VisibleWallBounds, Is.Not.Null);

            Transform routes = Find(lab, "Room5_FellowLabmate_Routes");
            AssertApproach(routes, "room5_level1", first, new Vector2(15f, -10f));
            AssertApproach(routes, "room5_level2", second, new Vector2(44f, -10f));
        }
        finally
        {
            EditorSceneManager.CloseScene(lab, true);
        }
    }

    private static void AssertApproach(Transform routes, string levelId, Transform bay,
        Vector2 exitApproach)
    {
        FellowLabmateRoute2D route = routes.Find("Route_" + levelId)
            .GetComponent<FellowLabmateRoute2D>();
        Assert.That(route.Validate(out string issue), Is.True, issue);
        Assert.That(route.Contains(bay.Find("BenchArtSlot").position), Is.True);
        Assert.That(route.Contains(bay.Find("ChemistDInspectionTable").position), Is.True);
        Vector2 hintApproach = bay.Find("ConceptHintBoard").position +
            Vector3.down * 1.6f;
        Assert.That(route.Contains(hintApproach), Is.True,
            "Labmate must reach a point just below the wall hint.");
        Assert.That(route.Contains(exitApproach), Is.True,
            "Labmate must approach the bay exit.");
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item;
        Assert.Fail("Missing " + name + " in " + scene.name);
        return null;
    }
}
