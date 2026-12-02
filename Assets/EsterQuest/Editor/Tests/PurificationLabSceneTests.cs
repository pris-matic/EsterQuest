using NUnit.Framework;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PurificationLabSceneTests
{
    private Scene lab;

    [SetUp]
    public void Open()
    {
        lab = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity", OpenSceneMode.Additive);
    }

    [TearDown]
    public void Close()
    {
        if (lab.IsValid() && lab.isLoaded) EditorSceneManager.CloseScene(lab, true);
    }

    [Test]
    public void SavedSceneHasTwoChainBenchesAndNoWalkingLanes()
    {
        foreach (string name in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(name)?.transform;
            Assert.That(bay, Is.Not.Null, name);
            Assert.That(bay.GetComponent<PurificationBenchController2D>(), Is.Not.Null, name);
            Assert.That(bay.Find("BenchArtSlot"), Is.Not.Null, name);
            Assert.That(bay.Find("BenchPanel"), Is.Null, name);
            Assert.That(bay.Find("SampleArtSlot"), Is.Not.Null, name);
            Assert.That(bay.Find("ChemistDInspectionTable")
                ?.GetComponent<Room5InspectionTable2D>(), Is.Not.Null, name);
            Assert.That(bay.Find("InspectResult"), Is.Null, name);
            Assert.That(bay.Find("ConceptHintBoard")?.GetComponent<PurificationHintBoard2D>(), Is.Not.Null, name);
            Assert.That(bay.Find("ResetTrial")?.GetComponent<PurificationResetControl2D>(), Is.Not.Null, name);
            Assert.That(bay.Find("ControlTrack"), Is.Null, name);
            Assert.That(bay.Find("TransparentSampleChannel"), Is.Null, name);
            Assert.That(bay.Find("SampleViewingWindow/WindowFrame"), Is.Null, name);
            Assert.That(bay.Find("ConceptHintBoard").position.y, Is.GreaterThan(10f));
        }
        Assert.That(Find("Room5_Level1").transform.Find("ProductCollectionSlot")
            ?.GetComponent<PurificationResultSample2D>(), Is.Not.Null);
        Transform second = Find("Room5_Level2").transform;
        Assert.That(second.Find("WorkupResultShelf")
            ?.GetComponent<PurificationResultSample2D>(), Is.Not.Null);
        Assert.That(second.Find("WorkupPreFilter"), Is.Not.Null);
        Assert.That(second.Find("WorkupFunnel"), Is.Not.Null);
        Assert.That(second.Find("WorkupDryer"), Is.Not.Null);
        Assert.That(second.Find("WorkupDistillation"), Is.Not.Null);
        Assert.That(Find("SeniorChemistD")?.GetComponent<Room5ChemistDDirector2D>(), Is.Not.Null);
        Assert.That(Find("CameraZone_room5_1")?.GetComponent<RoomCameraZone2D>(), Is.Not.Null);
        Assert.That(Find("CameraZone_room5_2")?.GetComponent<RoomCameraZone2D>(), Is.Not.Null);
    }

    [Test]
    public void PhysicalSourceAndInspectionHaveDeliberatelySeparateInteractionPositions()
    {
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(bayName).transform;
            Transform bench = bay.Find("SourceStation");
            Transform inspect = bay.Find("ChemistDInspectionTable");
            Assert.That(Vector2.Distance(bench.position, inspect.position), Is.GreaterThan(2.5f));
            Assert.That(bench.Find("FeedSelector") != null || bayName == "Room5_Level2", Is.True);
            Assert.That(bay.Find("BenchArtSlot")
                .GetComponent<PurificationBenchInteractable2D>(), Is.Null);
            Assert.That(inspect.GetComponent<BoxCollider2D>().isTrigger, Is.True);
        }
        Transform first = Find("Room5_Level1").transform;
        Assert.That(Vector2.Distance(first.Find("BenchArtSlot").position,
            first.Find("ProductCollectionSlot").position), Is.GreaterThan(2.5f));
        Transform routes = Find("Room5_FellowLabmate_Routes").transform;
        foreach (string level in new[] { "room5_level1", "room5_level2" })
            Assert.That(routes.Find("Route_" + level + "/RoamingBounds")
                .GetComponent<BoxCollider2D>().size.y, Is.GreaterThan(15f));
    }

    [Test]
    public void PhysicalResultJarAndCheckingTableReplaceMonitorAndModalCanvas()
    {
        foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
        {
            Transform bay = Find(bayName).transform;
            Assert.That(bay.Find("BenchPanel"), Is.Null);
            Transform result = bay.Find(bayName == "Room5_Level1"
                ? "ProductCollectionSlot" : "WorkupResultShelf");
            Assert.That(result.GetComponent<PurificationResultSample2D>(), Is.Not.Null);
            Assert.That(result.GetComponent<BoxCollider2D>().isTrigger, Is.True);
            Assert.That(bay.Find("ChemistDInspectionTable")
                ?.GetComponent<Room5InspectionTable2D>(), Is.Not.Null);
            Assert.That(bay.Find("InspectResult"), Is.Null);
            Assert.That(bay.Find("ObservationCaption")?.GetComponent<TextMeshPro>(),
                Is.Not.Null);
        }
    }

    [Test]
    public void ProgressionRetainsItsTwoDoorsAndFinalArrival()
    {
        var divider = Find("GateToLevel2").GetComponent<LevelGate>();
        var finalDoor = Find("ExitDoorToFinalChamber").GetComponent<LevelGate>();
        var transition = Find("ExitToAspirinApplicationChamber")
            .GetComponent<SceneTransitionTrigger>();
        Assert.That(new SerializedObject(divider).FindProperty("requiredLevelId").stringValue,
            Is.EqualTo("room5_level1"));
        Assert.That(new SerializedObject(finalDoor).FindProperty("requiredLevelId").stringValue,
            Is.EqualTo("room5_level2"));
        Assert.That(new SerializedObject(transition).FindProperty("requiredLevelId").stringValue,
            Is.EqualTo("room5_level2"));
        Assert.That(new SerializedObject(transition).FindProperty("targetSceneName").stringValue,
            Is.EqualTo("AspirinApplicationChamber"));
        var first = Find("Room5_Level1").GetComponent<PurificationBenchController2D>();
        var second = Find("Room5_Level2").GetComponent<PurificationBenchController2D>();
        Assert.That(new SerializedObject(Find("Room5-Purification_Lab").GetComponent<LevelManager>())
            .FindProperty("objectiveStateSource").objectReferenceValue, Is.EqualTo(first));
        Assert.That(new SerializedObject(Find("EntryTrigger_room5_level2")
            .GetComponent<LevelEntryTrigger>()).FindProperty("objectiveStateSource")
            .objectReferenceValue, Is.EqualTo(second));
    }

    [Test]
    public void ChemistDWalksAtThreeQuartersOfThePreviousSpeed()
    {
        var director = Find("SeniorChemistD").GetComponent<Room5ChemistDDirector2D>();
        FieldInfo speed = typeof(Room5ChemistDDirector2D).GetField("speed",
            BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo start = typeof(Room5ChemistDDirector2D).GetMethod("Start",
            BindingFlags.Instance | BindingFlags.NonPublic);
        speed.SetValue(director, 7f);
        start.Invoke(director, null);
        Assert.That((float)speed.GetValue(director), Is.EqualTo(5.25f).Within(0.001f));
    }

    [Test]
    public void FinalChamberHasAValidArrivalForTheRoom5Exit()
    {
        Scene final = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity", OpenSceneMode.Additive);
        try
        {
            Transform spawn = null;
            LevelManager manager = null;
            LevelEntryTrigger arrival = null;
            foreach (GameObject root in final.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.CompareTag("PlayerSpawn")) spawn = child;
                manager ??= root.GetComponent<LevelManager>();
                arrival ??= root.GetComponentInChildren<LevelEntryTrigger>(true);
            }
            Assert.That(spawn, Is.Not.Null);
            Assert.That(manager?.GetLevelId(), Is.EqualTo("room6_level1"));
            Assert.That(new SerializedObject(arrival).FindProperty("levelId").stringValue,
                Is.EqualTo("room6_level1"));
        }
        finally { EditorSceneManager.CloseScene(final, true); }
    }

    private GameObject Find(string name)
    {
        foreach (GameObject root in lab.GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child.gameObject;
        return null;
    }
}
