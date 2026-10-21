using NUnit.Framework;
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
        controller.SetCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(product.IsCurrent && coproduct.IsCurrent, Is.True);
        Assert.That(controller.GetObjectiveOnEntry(), Does.Contain("ester jar"));
        Assert.That(coproduct.CloseViewText, Does.Contain("may show"));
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
    public void MatchedEsterRunUnlocksAfterProductWithoutRequiringWater()
    {
        Create(false);
        Assert.That(controller.SetSecondReactant("ethanol"), Is.True);
        controller.SetCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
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
        controller.SetCatalyst("sulfuric_acid");
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);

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
        controller.SetCatalyst("phosphoric_acid");
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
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
        controller.SetCatalyst("phosphoric_acid");
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);

        Assert.That(product.IsCurrent && coproduct.IsCurrent, Is.True);
        Assert.That(coproduct.CloseViewText, Does.Contain("may show"));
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
        definition.initialSecondReactantId = aspirin ? "" : "methanol";
        definition.initialBathPlaced = !aspirin;
        definition.initialVesselPrepared = !aspirin;
        definition.runDurationSeconds = 6f;
        controller.Configure(definition);

        product = CreateJar("ProductJar");
        coproduct = CreateJar("CoproductJar");
        var shelfObject = new GameObject("OutputShelf");
        shelfObject.transform.SetParent(root.transform);
        shelf = shelfObject.AddComponent<Room4OutcomeShelf2D>();
        shelf.Configure(controller, product, coproduct);
    }

    private Room4OutcomeSample2D CreateJar(string name)
    {
        var jar = new GameObject(name);
        jar.transform.SetParent(root.transform);
        jar.AddComponent<BoxCollider2D>();
        return jar.AddComponent<Room4OutcomeSample2D>();
    }
}
