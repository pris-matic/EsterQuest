using NUnit.Framework;
using UnityEngine;

public sealed class Room4CatalystDropperTests
{
    private GameObject root;
    private ReactionSetupDefinition definition;

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        if (definition != null) Object.DestroyImmediate(definition);
    }

    [Test]
    public void SelectingCatalystBottleDoesNotDoseTheVessel()
    {
        var controller = Create(false);
        Assert.That(controller.SetCatalyst("sulfuric_acid"), Is.True);
        Assert.That(controller.Configuration.catalystId, Is.Empty,
            "Selecting a bottle should leave the vessel undosed until the dropper is used.");
    }

    [TestCase(false, "sulfuric_acid", "Ethyl benzoate")]
    [TestCase(true, "phosphoric_acid", "Aspirin")]
    public void AcidDoseMatchesEachReaction(bool aspirin, string acid, string product)
    {
        var controller = Create(aspirin);
        PrepareOtherInputs(controller, aspirin);
        Assert.That(controller.SelectCatalystSource(acid), Is.True);
        Assert.That(controller.TryRun().canRun, Is.False,
            "A selected bottle must not count as a dose.");
        Assert.That(controller.TryChargeCatalystDropper(out string chargeReason),
            Is.True, chargeReason);
        Assert.That(controller.TryDoseCatalystDrop(out string doseReason),
            Is.True, doseReason);
        Assert.That(controller.CatalystDropCount, Is.EqualTo(1));
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out ReactionSetupOutcome outcome, out string stopReason), Is.True, stopReason);
        Assert.That(outcome.targetMatched, Is.True);
        Assert.That(outcome.productName, Is.EqualTo(product));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void WaterDoseRunsButCRejects(bool aspirin)
    {
        var controller = Create(aspirin);
        PrepareOtherInputs(controller, aspirin);
        Assert.That(controller.SelectCatalystSource("water"), Is.True);
        Assert.That(controller.TryChargeCatalystDropper(out _), Is.True);
        Assert.That(controller.TryDoseCatalystDrop(out _), Is.True);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out ReactionSetupOutcome outcome, out _);
        Assert.That(outcome.targetMatched, Is.False);
        Assert.That(outcome.mistakeKey, Is.EqualTo("water_instead_of_acid"));
        Assert.That(outcome.feedbackMessage, Does.Contain("Water supplied no acid catalyst"));
    }

    [Test]
    public void SourceSwitchRequiresResetAfterFirstDose()
    {
        var controller = Create(false);
        controller.SetHeaterDocked(true);
        Assert.That(controller.SelectCatalystSource("sulfuric_acid"), Is.True);
        Assert.That(controller.TryChargeCatalystDropper(out _), Is.True);
        Assert.That(controller.TryDoseCatalystDrop(out _), Is.True);
        Assert.That(controller.SelectCatalystSource("water"), Is.False);
        Assert.That(controller.SelectedCatalystSourceId, Is.EqualTo("sulfuric_acid"));
        Assert.That(controller.ChargedCatalystId, Is.EqualTo("sulfuric_acid"));
        Assert.That(controller.CatalystDropCount, Is.EqualTo(1));
        Assert.That(controller.Configuration.catalystId, Is.EqualTo("sulfuric_acid"));
        controller.ResetAttempt();
        Assert.That(controller.SelectedCatalystSourceId, Is.Empty);
        Assert.That(controller.ChargedCatalystId, Is.Empty);
        Assert.That(controller.CatalystDropCount, Is.Zero);
        Assert.That(controller.SelectCatalystSource("water"), Is.True);
    }

    [Test]
    public void ChargingDropperBeforeAssemblyDoesNotPutACatalystInTheVessel()
    {
        var controller = Create(true);
        Assert.That(controller.SelectCatalystSource("phosphoric_acid"), Is.True);
        Assert.That(controller.TryChargeCatalystDropper(out _), Is.True);
        Assert.That(controller.TryDoseCatalystDrop(out string reason), Is.False);
        Assert.That(reason, Does.Contain("Seat"));
        Assert.That(controller.CatalystDropCount, Is.Zero);
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        Assert.That(controller.TryDoseCatalystDrop(out reason), Is.False);
        Assert.That(reason, Does.Contain("heater"));
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryDoseCatalystDrop(out _), Is.True);
    }

    private static void PrepareOtherInputs(ReactionSetupController controller,
        bool aspirin)
    {
        if (aspirin)
        {
            controller.SetStartingMaterial("salicylic_acid");
            controller.SetSecondReactant("ethanoic_anhydride");
            controller.SetBathPlaced(true);
            controller.SetVesselPrepared(true);
        }
        else controller.SetSecondReactant("ethanol");
        controller.SetHeaterDocked(true);
    }

    private ReactionSetupController Create(bool aspirin)
    {
        root = new GameObject("Room 4 catalyst fixture");
        var controller = root.AddComponent<ReactionSetupController>();
        definition = ScriptableObject.CreateInstance<ReactionSetupDefinition>();
        definition.levelId = aspirin ? "room4_level2" : "room4_level1";
        definition.taskMode = aspirin ? ReactionSetupTaskMode.AspirinSynthesis :
            ReactionSetupTaskMode.GuidedEsterSynthesis;
        definition.targetStartingMaterialId = aspirin ? "salicylic_acid" : "benzoic_acid";
        definition.targetSecondReactantId = aspirin ? "ethanoic_anhydride" : "ethanol";
        definition.acceptedCatalystIds = aspirin ? new[] { "phosphoric_acid" } : new[] { "sulfuric_acid" };
        definition.catalystSourceIds = aspirin ? new[] { "phosphoric_acid", "water" } :
            new[] { "sulfuric_acid", "water" };
        definition.startingMaterialOptions = aspirin ? new[] { "salicylic_acid", "benzoic_acid" } :
            new[] { "benzoic_acid" };
        definition.secondReactantOptions = aspirin ? new[] { "ethanoic_anhydride", "ethanoic_acid" } :
            new[] { "ethanol", "methanol" };
        definition.initialStartingMaterialId = "benzoic_acid";
        definition.initialSecondReactantId = "";
        definition.initialBathPlaced = !aspirin;
        definition.initialVesselPrepared = !aspirin;
        definition.runDurationSeconds = 6f;
        controller.Configure(definition);
        return controller;
    }
}
