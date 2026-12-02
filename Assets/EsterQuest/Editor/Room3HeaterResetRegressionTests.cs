using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room3HeaterResetRegressionTests
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";

    private static readonly MethodInfo DockEnter =
        typeof(ReactionInputDock2D).GetMethod("OnTriggerEnter2D",
            BindingFlags.Instance | BindingFlags.NonPublic);

    [TestCase("Level3-1_ReactantProductSort")]
    [TestCase("Level3-2_EsterModel")]
    [TestCase("Level3-3_SalicylateBridge")]
    public void OneResetAfterProductionLetsTheSamePairRunAgain(
        string chamberName)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath,
            OpenSceneMode.Additive);
        try
        {
            Transform chamber = Find(scene, chamberName);
            ReactionPuzzleController controller = chamber
                .Find("ReactionModel").GetComponent<ReactionPuzzleController>();
            Transform inputZone = chamber.Find("ReactionInputZone");
            ReactionCombinationZone zone =
                inputZone.GetComponent<ReactionCombinationZone>();
            ReactionInputDock2D acidDock = inputZone.Find("AcidDock")
                .GetComponent<ReactionInputDock2D>();
            ReactionInputDock2D alcoholDock = inputZone.Find("AlcoholDock")
                .GetComponent<ReactionInputDock2D>();
            ReactionTransformationDefinition recipe =
                controller.Definition.TargetRecipe;
            ReactionPushToken[] tokens =
                chamber.GetComponentsInChildren<ReactionPushToken>(true);
            ReactionPushToken acid = Array.Find(tokens,
                token => token.ComponentId == recipe.reactantComponentIds[0]);
            ReactionPushToken alcohol = Array.Find(tokens,
                token => token.ComponentId == recipe.reactantComponentIds[1]);
            Assert.That(acid, Is.Not.Null, chamberName + " acid block");
            Assert.That(alcohol, Is.Not.Null, chamberName + " alcohol block");

            // EditMode does not run the physics loop, so deliver the dock
            // callback that moving each real block onto its real dock emits.
            Dock(acidDock, acid);
            Dock(alcoholDock, alcohol);
            Assemble(controller, recipe);
            Assert.That(controller.RunModel().Status,
                Is.EqualTo(ReactionEvaluationStatus.Produced));
            Assert.That(acid.gameObject.activeSelf, Is.False);
            Assert.That(alcohol.gameObject.activeSelf, Is.False);

            controller.ResetAttempt();
            Assert.That(controller.IsHeaterOn, Is.False);
            Assert.That(acid.gameObject.activeSelf, Is.True);
            Assert.That(alcohol.gameObject.activeSelf, Is.True);

            Dock(acidDock, acid);
            Dock(alcoholDock, alcohol);
            Assert.That(zone.IsReactionReady, Is.True,
                chamberName + " must accept the pair after one reset");
            Assemble(controller, recipe);
            Assert.That(controller.RunModel().Status,
                Is.EqualTo(ReactionEvaluationStatus.Produced));
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [TestCase("Level3-1_ReactantProductSort")]
    [TestCase("Level3-2_EsterModel")]
    [TestCase("Level3-3_SalicylateBridge")]
    public void CompleteWrongConnectivityRunsAsIncorrectAndCanBeCorrected(
        string chamberName)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath,
            OpenSceneMode.Additive);
        try
        {
            Transform chamber = Find(scene, chamberName);
            ReactionPuzzleController controller = chamber.Find("ReactionModel")
                .GetComponent<ReactionPuzzleController>();
            ReactionTransformationDefinition recipe = controller.Definition.TargetRecipe;
            ReactionPushToken[] tokens =
                chamber.GetComponentsInChildren<ReactionPushToken>(true);
            ReactionInputDock2D acidDock = chamber.Find("ReactionInputZone/AcidDock")
                .GetComponent<ReactionInputDock2D>();
            ReactionInputDock2D alcoholDock = chamber.Find("ReactionInputZone/AlcoholDock")
                .GetComponent<ReactionInputDock2D>();
            Dock(acidDock, Array.Find(tokens,
                token => token.ComponentId == recipe.reactantComponentIds[0]));
            Dock(alcoholDock, Array.Find(tokens,
                token => token.ComponentId == recipe.reactantComponentIds[1]));
            ReactionStructureAssembly model = controller.StructureBench.Model;
            Assert.That(model.LoadPair(recipe.reactantComponentIds[0],
                recipe.reactantComponentIds[1]), Is.True);
            for (int index = 0; index < model.Pieces.Count; index++)
            {
                if (model.IsPlaced(index)) continue;
                Assert.That(model.SelectPiece(index), Is.True);
                ReactionStructureSocket socket = ReactionStructureAssemblyTests.SocketFor(model.Pieces[index].Role);
                if (socket == ReactionStructureSocket.ProductAcidSide)
                    socket = ReactionStructureSocket.ProductAlcoholSide;
                else if (socket == ReactionStructureSocket.ProductAlcoholSide)
                    socket = ReactionStructureSocket.ProductAcidSide;
                Assert.That(model.UseSocket(socket), Is.True);
            }
            Assert.That(model.PlacedCount, Is.EqualTo(model.Pieces.Count));
            ReactionEvaluationResult result = controller.RunModel();
            Assert.That(result.Status, Is.EqualTo(ReactionEvaluationStatus.Incorrect));
            Assert.That(result.MistakeKey,
                Is.EqualTo(controller.Definition.levelId + ":invalid_structure"));
            Assert.That(controller.CurrentRecipe, Is.Null);
            Assert.That(result.Message, Does.Contain("connect"));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void JournalContainsTheFailedConnectionObservation()
    {
        JournalEntryData journal = AssetDatabase.LoadAssetAtPath<JournalEntryData>(
            "Assets/EsterQuest/Data/JournalEntryData.asset");
        Assert.That(journal, Is.Not.Null);
        JournalEntryDefinition note = journal.GetEntry("disc_room3_invalid_structure");
        Assert.That(note, Is.Not.Null);
        Assert.That(note.body, Does.Contain("connections"));
    }

    private static void Assemble(ReactionPuzzleController controller,
        ReactionTransformationDefinition recipe)
    {
        ReactionStructureAssembly model = controller.StructureBench.Model;
        Assert.That(model.LoadPair(recipe.reactantComponentIds[0],
            recipe.reactantComponentIds[1]), Is.True);
        ReactionStructureAssemblyTests.PlaceAllCorrectly(model);
        Assert.That(model.CanRun(out _), Is.True);
    }

    private static void Dock(ReactionInputDock2D dock,
        ReactionPushToken token)
    {
        var pad = dock.GetComponent<BoxCollider2D>();
        var wheels = token.GetComponent<BoxCollider2D>();
        Physics2D.SyncTransforms();
        token.transform.position += pad.bounds.center - wheels.bounds.center;
        Physics2D.SyncTransforms();
        DockEnter.Invoke(dock, new object[] { wheels });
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
