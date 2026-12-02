using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room4WarmBathSceneTests
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity";

    [Test]
    public void BothBaysHaveVisibleLiftAndParkControlsNearTheRig()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (string name in new[] { "Room4_Level1", "Room4_Level2" })
            {
                Transform bay = Find(scene, name);
                Assert.That(bay, Is.Not.Null, name);
                Transform vessel = bay.Find("ReactionRig/SupportedVessel");
                Transform heater = bay.Find("ReactionRig/HeaterCarriage");
                Transform parked = bay.Find("ReactionRig/ParkedStop");
                Transform dock = bay.Find("ReactionRig/UnderVesselStop");
                Transform rail = bay.Find("ReactionRig/HeaterRail");
                Transform run = bay.Find("ReactionRig/Run");
                Transform shelf = bay.Find("OutputShelf");
                Assert.That(vessel && heater && parked && dock && rail && run && shelf,
                    Is.True, name);
                Assert.That(vessel.GetComponent<ReactionSetupVessel2D>(), Is.Not.Null);
                Assert.That(vessel.GetComponent<Collider2D>().enabled, Is.True);
                Assert.That(heater.GetComponent<ReactionSetupHeaterCarriage2D>(),
                    Is.Not.Null);
                Assert.That(Vector2.Distance(vessel.position, run.position),
                    Is.LessThan(17f), name + " vessel lift should be reachable from RUN");
                Assert.That(Vector2.Distance(dock.position, parked.position),
                    Is.LessThan(6f), name + " heater return should be short");
                Assert.That(rail.GetComponent<BoxCollider2D>().bounds.Contains(
                    parked.position), Is.True, name + " PARKED must be on the rail");
                Assert.That(vessel.GetComponent<Collider2D>().bounds.Intersects(
                    run.GetComponent<Collider2D>().bounds), Is.False);
                Assert.That(vessel.GetComponent<Collider2D>().bounds.Intersects(
                    shelf.Find("ProductJar").GetComponent<Collider2D>().bounds), Is.False);
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void BothBaysExplainTheTwoStopActionsBesideTheBath()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (string name in new[] { "Room4_Level1", "Room4_Level2" })
            {
                Transform bay = Find(scene, name);
                Transform guide = bay.Find("ReactionRig/SetupDisplay/Result");
                Assert.That(guide, Is.Not.Null, name + " needs a warming stop cue");
                bay.Find("ReactionRig/SetupDisplay").GetComponent<ReactionSetupResultPresenter>()
                    .SetHeatState(true, 0.5f);
                TMP_Text text = guide.GetComponent<TMP_Text>();
                Assert.That(text, Is.Not.Null);
                Assert.That(text.text, Does.Contain("LIFT"));
                Assert.That(text.text, Does.Contain("PARK HEATER"));
                Assert.That(guide.gameObject.activeInHierarchy, Is.True);
                Assert.That(Vector2.Distance(guide.position,
                    bay.Find("ReactionRig/SupportedVessel").position),
                    Is.LessThan(5.5f));
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void BothBaysShowStatusAndHaveNoRestStand()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (string name in new[] { "Room4_Level1", "Room4_Level2" })
            {
                Transform bay = Find(scene, name);
                TMP_Text status = bay.Find("ReactionRig/SetupDisplay/Status")
                    .GetComponent<TMP_Text>();
                Assert.That(status, Is.Not.Null);
                Assert.That(status.gameObject.activeInHierarchy, Is.True);
                Assert.That(status.GetComponent<Renderer>().enabled, Is.True);
                foreach (Transform item in bay.GetComponentsInChildren<Transform>(true))
                    Assert.That(item.name.ToUpperInvariant(), Does.Not.Contain("REST"));
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void SavedBathsBlockActorsAndKeepLiftHandleOutsideTheirFootprint()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (string name in new[] { "Room4_Level1", "Room4_Level2" })
            {
                Transform bay = Find(scene, name);
                BoxCollider2D bath = bay.Find("ReactionRig/ApparatusSupport")
                    .GetComponent<BoxCollider2D>();
                BoxCollider2D lift = bay.Find("ReactionRig/SupportedVessel/LiftReach")
                    ?.GetComponent<BoxCollider2D>();
                Assert.That(bath.isTrigger, Is.False, name);
                Assert.That(lift, Is.Not.Null, name);
                Assert.That(lift.isTrigger, Is.True, name);
                Assert.That(lift.bounds.max.y, Is.LessThan(bath.bounds.min.y), name);
                if (name == "Room4_Level2")
                    foreach (string piece in new[] { "LooseWarmBath", "LooseReactionVessel" })
                    {
                        Collider2D movable = bay.Find("LooseApparatus/" + piece)
                            .GetComponent<Collider2D>();
                        var apparatus = movable.GetComponent<ReactionSetupPushApparatus2D>();
                        typeof(ReactionSetupPushApparatus2D).GetMethod("Awake",
                            System.Reflection.BindingFlags.Instance |
                            System.Reflection.BindingFlags.NonPublic)
                            .Invoke(apparatus, null);
                        Assert.That(Physics2D.GetIgnoreCollision(bath, movable), Is.True,
                            piece + " must restore its docking exception at runtime startup");
                    }
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform found = root.transform.Find(name);
            if (found != null) return found;
        }
        return null;
    }
}
