using NUnit.Framework;
using UnityEngine;

public sealed class Room4JarCarryTests
{
    private GameObject bay;
    private ReactionSetupDefinition definition;

    [TearDown]
    public void TearDown()
    {
        if (bay != null) Object.DestroyImmediate(bay);
        if (definition != null) Object.DestroyImmediate(definition);
    }

    [Test]
    public void GuidedTrialStartsWithAcidButNoAlcohol()
    {
        ReactionSetupController controller = Create(true);
        Assert.That(controller.Configuration.startingMaterialId,
            Is.EqualTo("benzoic_acid"));
        Assert.That(controller.Configuration.secondReactantId, Is.Empty);
    }

    [Test]
    public void SelectingAnotherJarReturnsTheFirstAndCancelReturnsBoth()
    {
        ReactionSetupController controller = Create(true);
        ReactionSetupJarCarry2D carry = CreateCarry(controller);
        ReactionSetupReagent ethanol = Source("Ethanol", "ethanol",
            ReactionSetupReagentKind.SecondReactant);
        ReactionSetupReagent methanol = Source("Methanol", "methanol",
            ReactionSetupReagentKind.SecondReactant);

        Assert.That(carry.TryPickUp(ethanol, out _), Is.True);
        Assert.That(ethanol.gameObject.activeSelf, Is.False);
        Assert.That(controller.Configuration.secondReactantId, Is.Empty,
            "Picking up a candidate must not add it to the batch.");
        Assert.That(carry.TryPickUp(methanol, out _), Is.True);
        Assert.That(ethanol.gameObject.activeSelf, Is.True);
        Assert.That(methanol.gameObject.activeSelf, Is.False);
        carry.Cancel();
        Assert.That(methanol.gameObject.activeSelf, Is.True);
        Assert.That(carry.HeldSource, Is.Null);
    }

    [Test]
    public void JarLeavingBayReturnsToShelfWithoutChangingBatch()
    {
        ReactionSetupController controller = Create(true);
        ReactionSetupJarCarry2D carry = CreateCarry(controller);
        ReactionSetupReagent source = Source("Ethanol", "ethanol",
            ReactionSetupReagentKind.SecondReactant);
        Assert.That(carry.TryPickUp(source, out _), Is.True);
        carry.CancelIfOutside(new Vector2(100f, 100f));
        Assert.That(source.gameObject.activeSelf, Is.True);
        Assert.That(carry.HeldSource, Is.Null);
        Assert.That(controller.Configuration.secondReactantId, Is.Empty);
    }

    [Test]
    public void VesselPromptTracksPickupAndCancellationImmediately()
    {
        ReactionSetupController controller = Create(true);
        ReactionSetupJarCarry2D carry = CreateCarry(controller);
        ReactionSetupReagent ethanol = Source("Ethanol", "ethanol",
            ReactionSetupReagentKind.SecondReactant);
        ReactionSetupVessel2D vessel = bay.AddComponent<ReactionSetupVessel2D>();
        vessel.Configure(controller);
        vessel.BindJarCarry(carry, null, null);
        Assert.That(vessel.PromptText, Does.Contain("inspect"));
        Assert.That(carry.TryPickUp(ethanol, out _), Is.True);
        Assert.That(vessel.PromptText, Does.Contain("add Ethanol"));
        carry.Cancel();
        Assert.That(vessel.PromptText, Does.Contain("inspect"));
    }

    [Test]
    public void VesselFillChangesWhenCatalystIsDosed()
    {
        ReactionSetupController controller = Create(true);
        controller.SetHeaterDocked(true);
        ReactionSetupJarCarry2D carry = CreateCarry(controller);
        SpriteRenderer contents = new GameObject("Vessel contents")
            .AddComponent<SpriteRenderer>();
        contents.transform.SetParent(bay.transform);
        ReactionSetupVessel2D vessel = bay.AddComponent<ReactionSetupVessel2D>();
        vessel.Configure(controller);
        vessel.BindJarCarry(carry, contents, null);
        Color before = contents.color;
        Assert.That(controller.SelectCatalystSource("sulfuric_acid"), Is.True);
        Assert.That(controller.TryChargeCatalystDropper(out _), Is.True);
        Assert.That(controller.TryDoseCatalystDrop(out _), Is.True);
        Assert.That(contents.enabled, Is.True);
        Assert.That(contents.color, Is.Not.EqualTo(before));
    }

    [Test]
    public void VesselNeedsSeatingAndDoesNotSilentlyReplaceAnAddedReagent()
    {
        ReactionSetupController controller = Create(false);
        ReactionSetupJarCarry2D carry = CreateCarry(controller);
        ReactionSetupReagent salicylic = Source("Salicylic", "salicylic_acid",
            ReactionSetupReagentKind.StartingMaterial);
        ReactionSetupReagent benzoic = Source("Benzoic", "benzoic_acid",
            ReactionSetupReagentKind.StartingMaterial);
        Assert.That(carry.TryPickUp(salicylic, out _), Is.True);
        Assert.That(carry.TryAddAtVessel(out _), Is.False);
        Assert.That(carry.HeldSource, Is.SameAs(salicylic));
        controller.SetBathPlaced(true);
        controller.SetVesselPrepared(true);
        Assert.That(carry.TryAddAtVessel(out _), Is.False,
            "A seated vessel still needs its heater locked beneath the bath.");
        Assert.That(carry.HeldSource, Is.SameAs(salicylic));
        controller.SetHeaterDocked(true);
        Assert.That(carry.TryAddAtVessel(out _), Is.True);
        Assert.That(controller.Configuration.startingMaterialId,
            Is.EqualTo("salicylic_acid"));
        Assert.That(salicylic.gameObject.activeSelf, Is.False);
        Assert.That(carry.TryPickUp(benzoic, out _), Is.False);
        Assert.That(controller.Configuration.startingMaterialId,
            Is.EqualTo("salicylic_acid"));
        controller.ResetAttempt();
        Assert.That(salicylic.gameObject.activeSelf, Is.True);
        Assert.That(controller.Configuration.startingMaterialId, Is.Empty);
    }

    [Test]
    public void WrongAvailableIngredientsCanEnterVesselAndProduceWrongResult()
    {
        ReactionSetupController controller = Create(true);
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryAddMainReagent("methanol",
            ReactionSetupReagentKind.SecondReactant, out _), Is.True);
        Assert.That(controller.TryAddMainReagent("ethanol",
            ReactionSetupReagentKind.SecondReactant, out _), Is.False);
        controller.SetCatalyst("sulfuric_acid");
        controller.TryChargeCatalystDropper(out _);
        controller.TryDoseCatalystDrop(out _);
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out ReactionSetupOutcome outcome, out _);
        Assert.That(outcome.targetMatched, Is.False);
        Assert.That(outcome.productName, Is.EqualTo("Methyl benzoate"));
    }

    private ReactionSetupController Create(bool guided)
    {
        bay = new GameObject("Room 4 bay");
        ReactionSetupController controller =
            new GameObject("Controller").AddComponent<ReactionSetupController>();
        controller.transform.SetParent(bay.transform);
        definition = ScriptableObject.CreateInstance<ReactionSetupDefinition>();
        definition.levelId = guided ? "room4_level1" : "room4_level2";
        definition.taskMode = guided ? ReactionSetupTaskMode.GuidedEsterSynthesis :
            ReactionSetupTaskMode.AspirinSynthesis;
        definition.targetStartingMaterialId = guided ? "benzoic_acid" : "salicylic_acid";
        definition.targetSecondReactantId = guided ? "ethanol" : "ethanoic_anhydride";
        definition.startingMaterialOptions = guided ? new[] { "benzoic_acid" } :
            new[] { "salicylic_acid", "benzoic_acid" };
        definition.secondReactantOptions = guided ? new[] { "ethanol", "methanol" } :
            new[] { "ethanoic_anhydride", "ethanoic_acid" };
        definition.acceptedCatalystIds = guided ? new[] { "sulfuric_acid" } :
            new[] { "phosphoric_acid" };
        definition.catalystSourceIds = guided ? new[] { "sulfuric_acid", "water" } :
            new[] { "phosphoric_acid", "water" };
        definition.initialStartingMaterialId = guided ? "benzoic_acid" : "";
        definition.startingMaterialLocked = guided;
        definition.initialSecondReactantId = "";
        definition.initialBathPlaced = guided;
        definition.initialVesselPrepared = guided;
        definition.runDurationSeconds = 6f;
        controller.Configure(definition);
        return controller;
    }

    private ReactionSetupJarCarry2D CreateCarry(ReactionSetupController controller)
    {
        ReactionSetupJarCarry2D carry = bay.AddComponent<ReactionSetupJarCarry2D>();
        BoxCollider2D bounds = bay.AddComponent<BoxCollider2D>();
        bounds.isTrigger = true;
        bounds.size = new Vector2(20f, 20f);
        carry.Configure(controller, bounds, null);
        return carry;
    }

    private ReactionSetupReagent Source(string label, string id,
        ReactionSetupReagentKind kind)
    {
        GameObject source = new GameObject(label);
        source.transform.SetParent(bay.transform);
        var reagent = source.AddComponent<ReactionSetupReagent>();
        reagent.Configure(id, label, kind);
        return reagent;
    }
}
