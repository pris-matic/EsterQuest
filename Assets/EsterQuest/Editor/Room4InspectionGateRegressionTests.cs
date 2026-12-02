using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

public sealed class Room4InspectionGateRegressionTests
{
    private GameObject root;
    private ReactionSetupDefinition definition;
    private ReactionSetupController controller;
    private LevelProgressionManager progression;
    private Room4OutcomeShelf2D shelf;
    private Room4OutcomeSample2D product;
    private Room4OutcomeSample2D coproduct;

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        if (definition != null) Object.DestroyImmediate(definition);
    }

    [Test]
    public void WrongEsterRunNeedsProductInspectionBeforeRevising()
    {
        Create(false);
        Assert.That(controller.TryAddMainReagent("methanol",
            ReactionSetupReagentKind.SecondReactant, out _), Is.True);
        DoseCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.True);
        Assert.That(product.IsCurrent && coproduct.IsCurrent, Is.True);
        Assert.That(controller.GetObjectiveOnEntry(), Does.Contain("ester jar"));
        Assert.That(coproduct.CloseViewText, Does.Contain("can show"));
        Assert.That(controller.SetSecondReactant("ethanol"), Is.False);
        controller.ResetAttempt();
        Assert.That(controller.AwaitingOutcomeInspection, Is.True);
        Assert.That(shelf.RecordInspection(coproduct), Is.True);
        Assert.That(controller.SetSecondReactant("ethanol"), Is.False,
            "Showing water must not replace the ester check.");
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(controller.IsOutcomeInspectionComplete, Is.True);
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.False);
        Assert.That(controller.SetSecondReactant("ethanol"), Is.True);
        Assert.That(product.IsCurrent || coproduct.IsCurrent, Is.False);
    }

    [Test]
    public void ResetControlNamesTheRequiredInspectionBeforeItCanReset()
    {
        Create(false);
        Assert.That(controller.TryAddMainReagent("methanol",
            ReactionSetupReagentKind.SecondReactant, out _), Is.True);
        DoseCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.True);

        var control = root.AddComponent<ReactionSetupControl>();
        control.Configure(controller, ReactionSetupControlAction.Reset);
        var ui = root.AddComponent<InteractionUI>();
        var panel = new GameObject("Message panel");
        panel.transform.SetParent(root.transform);
        var text = new GameObject("Message text").AddComponent<TextMeshPro>();
        text.transform.SetParent(panel.transform);
        typeof(InteractionUI).GetField("messagePanel",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, panel);
        typeof(InteractionUI).GetField("messageText",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(ui, text);

        control.Interact(ui);
        Assert.That(controller.AwaitingOutcomeInspection, Is.True);
        Assert.That(text.text, Does.Contain("Senior Chemist C")
            .And.Not.Contain("returned to its initial setup"));

        Assert.That(shelf.RecordInspection(product), Is.True);
        control.Interact(ui);
        Assert.That(controller.AwaitingOutcomeInspection, Is.False);
        Assert.That(text.text, Does.Contain("returned to its initial setup"));
    }

    [Test]
    public void MatchedEsterRunUnlocksAfterProductWithoutRequiringWater()
    {
        Create(false);
        Assert.That(controller.SetSecondReactant("ethanol"), Is.True);
        DoseCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.True);
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.False);
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.True);
        Assert.That(shelf.RecordInspection(coproduct), Is.True,
            "Water can still be discussed after the ester has been checked.");
    }

    [Test]
    public void WrongEsterProductAloneAllowsRevisionWhileWaterRemainsAvailable()
    {
        Create(false);
        Assert.That(controller.TryAddMainReagent("methanol",
            ReactionSetupReagentKind.SecondReactant, out _), Is.True);
        DoseCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.True);

        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(controller.IsOutcomeInspectionComplete, Is.True);
        Assert.That(coproduct.IsCurrent, Is.True);
        Assert.That(controller.SetSecondReactant("ethanol"), Is.True);
    }

    [Test]
    public void FailedAspirinRunMustInspectItsSingleMixtureJar()
    {
        Create(true);
        controller.SetStartingMaterial("benzoic_acid");
        controller.SetSecondReactant("ethanoic_anhydride");
        DoseCatalyst("phosphoric_acid");
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.True);
        Assert.That(product.IsCurrent, Is.True);
        Assert.That(coproduct.IsCurrent, Is.False);
        Assert.That(controller.SetStartingMaterial("salicylic_acid"), Is.False);
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(controller.IsOutcomeInspectionComplete, Is.True);
        Assert.That(progression.State.room4CrudeState,
            Is.EqualTo(Room4CrudeState.NotProduced));
        Assert.That(controller.SetStartingMaterial("salicylic_acid"), Is.True);
    }

    [Test]
    public void MatchedAspirinRunNeedsOnlyProductInspectionBeforePickup()
    {
        Create(true);
        controller.SetStartingMaterial("salicylic_acid");
        controller.SetSecondReactant("ethanoic_anhydride");
        DoseCatalyst("phosphoric_acid");
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.True);

        Assert.That(product.IsCurrent && coproduct.IsCurrent, Is.True);
        Assert.That(coproduct.CloseViewText, Does.Contain("can show"));
        Assert.That(progression.State.room4CrudeState,
            Is.EqualTo(Room4CrudeState.NotProduced));
        Assert.That(shelf.RecordInspection(coproduct), Is.True);
        Assert.That(progression.State.room4CrudeState,
            Is.EqualTo(Room4CrudeState.NotProduced),
            "Showing only the by-product must not count as the product check.");
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(progression.State.room4CrudeState,
            Is.EqualTo(Room4CrudeState.ReadyForPickup));
        Assert.That(coproduct.IsCurrent, Is.True,
            "The ethanoic acid jar remains available for optional discussion.");
        Assert.That(shelf.RecordInspection(coproduct), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FreshOutputJarsSettleInOrderWhileTheirReachStaysInPlace(bool useCooling)
    {
        Create(false);
        SpriteRenderer productArt = AddJarArt(product);
        SpriteRenderer coproductArt = AddJarArt(coproduct);
        Vector3 productSeat = productArt.transform.localPosition;
        Vector3 coproductSeat = coproductArt.transform.localPosition;
        Vector3 productReach = product.transform.position;
        Assert.That(controller.SetSecondReactant("methanol"), Is.True);
        DoseCatalyst("sulfuric_acid");
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(useCooling ? ModeledWarmStopMethod.HeaterRemoved
            : ModeledWarmStopMethod.VesselLift, out _, out _), Is.True);
        if (useCooling) controller.TickHeat(2f);

        Assert.That(product.IsCurrent && coproduct.IsCurrent, Is.True);
        Assert.That(productArt.transform.localPosition.y, Is.GreaterThan(productSeat.y + 0.5f));
        AdvanceArrival(product, 0.12f);
        AdvanceArrival(coproduct, 0.12f);
        Assert.That(productArt.color.a, Is.GreaterThan(coproductArt.color.a));
        AdvanceArrival(product, 1f);
        AdvanceArrival(coproduct, 1f);
        Assert.That(productArt.transform.localPosition, Is.EqualTo(productSeat));
        Assert.That(coproductArt.transform.localPosition, Is.EqualTo(coproductSeat));
        Assert.That(product.transform.position, Is.EqualTo(productReach));
        Assert.That(productArt.color, Is.EqualTo(Color.white));
        Assert.That(shelf.RecordInspection(product), Is.True);
    }

    [Test]
    public void SavedOutcomeJarsRestoreAlreadySeated()
    {
        Create(false);
        SpriteRenderer productArt = AddJarArt(product);
        SpriteRenderer coproductArt = AddJarArt(coproduct);
        Vector3 productSeat = productArt.transform.localPosition;
        Vector3 coproductSeat = coproductArt.transform.localPosition;
        progression.CompleteLevel("room4_level1");
        typeof(LevelProgressionManager).GetProperty(nameof(LevelProgressionManager.Instance))
            .SetValue(null, progression);
        try
        {
            typeof(Room4OutcomeShelf2D).GetMethod("Start",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shelf, null);
            Assert.That(product.IsCurrent && coproduct.IsCurrent, Is.True);
            Assert.That(productArt.transform.localPosition, Is.EqualTo(productSeat));
            Assert.That(coproductArt.transform.localPosition, Is.EqualTo(coproductSeat));
            Assert.That(productArt.color, Is.EqualTo(Color.white));
            Assert.That(coproductArt.color, Is.EqualTo(Color.white));
        }
        finally
        {
            typeof(LevelProgressionManager).GetProperty(nameof(LevelProgressionManager.Instance))
                .SetValue(null, null);
        }
    }

    private static SpriteRenderer AddJarArt(Room4OutcomeSample2D sample)
    {
        var renderer = new GameObject("JarArtSlot").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(sample.transform, false);
        renderer.transform.localPosition = new Vector3(0.15f, 0.1f);
        var serialized = new SerializedObject(sample);
        SerializedProperty property = serialized.FindProperty("jarArt");
        if (property != null)
        {
            property.objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        return renderer;
    }

    private static void AdvanceArrival(Room4OutcomeSample2D sample, float elapsed) =>
        typeof(Room4OutcomeSample2D).GetMethod("AdvanceArrival",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sample, new object[] { elapsed });

    private void Create(bool aspirin)
    {
        root = new GameObject("Room 4 result gate fixture");
        progression = root.AddComponent<LevelProgressionManager>();
        controller = root.AddComponent<ReactionSetupController>();
        controller.BindServices(progression, null);
        definition = ScriptableObject.CreateInstance<ReactionSetupDefinition>();
        definition.levelId = aspirin ? "room4_level2" : "room4_level1";
        definition.taskMode = aspirin
            ? ReactionSetupTaskMode.AspirinSynthesis
            : ReactionSetupTaskMode.GuidedEsterSynthesis;
        definition.targetStartingMaterialId = aspirin
            ? "salicylic_acid" : "benzoic_acid";
        definition.targetSecondReactantId = aspirin
            ? "ethanoic_anhydride" : "ethanol";
        definition.acceptedCatalystIds = aspirin
            ? new[] { "phosphoric_acid", "sulfuric_acid" }
            : new[] { "sulfuric_acid" };
        definition.startingMaterialOptions = aspirin
            ? new[] { "salicylic_acid", "benzoic_acid" }
            : new[] { "benzoic_acid" };
        definition.secondReactantOptions = aspirin
            ? new[] { "ethanoic_anhydride", "ethanoic_acid" }
            : new[] { "ethanol", "methanol" };
        definition.initialStartingMaterialId = "benzoic_acid";
        definition.startingMaterialLocked = !aspirin;
        definition.initialSecondReactantId = "";
        definition.initialBathPlaced = !aspirin;
        definition.initialVesselPrepared = !aspirin;
        definition.runDurationSeconds = 6f;
        controller.Configure(definition);
        if (!aspirin) controller.SetHeaterDocked(true);

        product = CreateJar("ProductJar");
        coproduct = CreateJar("CoproductJar");
        var shelfObject = new GameObject("OutputShelf");
        shelfObject.transform.SetParent(root.transform);
        shelf = shelfObject.AddComponent<Room4OutcomeShelf2D>();
        shelf.Configure(controller, product, coproduct);
    }

    private void DoseCatalyst(string id)
    {
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        controller.SetHeaterDocked(true);
        Assert.That(controller.SelectCatalystSource(id), Is.True);
        Assert.That(controller.TryChargeCatalystDropper(out _), Is.True);
        Assert.That(controller.TryDoseCatalystDrop(out _), Is.True);
    }

    private Room4OutcomeSample2D CreateJar(string name)
    {
        var jar = new GameObject(name);
        jar.transform.SetParent(root.transform);
        jar.AddComponent<BoxCollider2D>();
        return jar.AddComponent<Room4OutcomeSample2D>();
    }
}
