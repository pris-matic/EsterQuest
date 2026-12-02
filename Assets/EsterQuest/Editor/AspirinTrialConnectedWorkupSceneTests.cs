using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinTrialConnectedWorkupSceneTests
{
    private Scene scene;
    private Transform room;
    private Transform trial;

    [SetUp]
    public void Open()
    {
        scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity",
            OpenSceneMode.Additive);
        room = scene.GetRootGameObjects().Single(item =>
            item.name == "Room6-AspirinApplicationChamber").transform;
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
    }

    [TearDown]
    public void Close()
    {
        if (scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void ConnectedBenchShowsOneSpecimenAndThreeSpacedApparatusZones()
    {
        string[] names = { "WorkupWarmEthanol", "WorkupCooling", "WorkupFilter",
            "WorkupColdRinseWater", "WorkupHotRinseWater" };
        foreach (string name in names)
            Assert.That(trial.Find(name), Is.Not.Null, name);
        Assert.That(trial.Find("WorkupSpecimenVisual")?.GetComponents<MonoBehaviour>()
            .Any(component => component.GetType().Name == "AspirinTrialWorkupVisual2D"),
            Is.True);
        Assert.That(trial.Find("WorkupModestSolvent"), Is.Null);
        Assert.That(trial.Find("WorkupExcessSolvent"), Is.Null);
        Assert.That(trial.Find("WorkupFinalColdWash"), Is.Null);
        Assert.That(trial.Find("WorkupFinalHotWash"), Is.Null);
        Assert.That(trial.Find("WorkupDry"), Is.Null,
            "Filter, wash, and dry use one specimen unit, not stacked buttons.");

        float feedX = trial.Find("PolishFeed").position.x;
        float warmX = trial.Find("WorkupWarmEthanol").position.x;
        float coolX = trial.Find("WorkupCooling").position.x;
        float filterX = trial.Find("WorkupFilter").position.x;
        Assert.That(feedX, Is.GreaterThan(warmX));
        Assert.That(warmX, Is.GreaterThan(coolX));
        Assert.That(coolX, Is.GreaterThan(filterX));
        Transform[] controls = names.Select(name => trial.Find(name)).ToArray();
        for (int i = 0; i < controls.Length; i++)
            for (int j = i + 1; j < controls.Length; j++)
                Assert.That(Vector2.Distance(controls[i].position, controls[j].position),
                    Is.GreaterThanOrEqualTo(3f), controls[i].name + " / " + controls[j].name);
        Assert.That(trial.Find("PolishedSampleShelf"), Is.Not.Null);
    }

    [Test]
    public void ConnectedBenchRebuildsWithoutDuplicateSpecimensOrWaterSources()
    {
        AspirinTrialRoomBuilder2D.Rebuild(room);
        trial = room.Find("Room6_ConnectedTrial");
        Assert.That(trial.GetComponentsInChildren<MonoBehaviour>(true)
            .Count(component => component.GetType().Name == "AspirinTrialWorkupVisual2D"),
            Is.EqualTo(1));
        Assert.That(trial.GetComponentsInChildren<AspirinTrialWorkupStation2D>(true)
            .Count(item => item.name == "WorkupColdRinseWater" ||
                item.name == "WorkupHotRinseWater"), Is.EqualTo(2));
    }
}
