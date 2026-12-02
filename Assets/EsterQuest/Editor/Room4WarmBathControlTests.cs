using NUnit.Framework;
using System.Reflection;
using UnityEngine;

public sealed class Room4WarmBathControlTests
{
    private GameObject root;
    private ReactionSetupDefinition definition;
    private ReactionSetupController controller;
    private LevelProgressionManager progression;
    private LabmateMistakeTracker mistakes;
    private Room4OutcomeShelf2D shelf;
    private Room4OutcomeSample2D product;
    private Room4OutcomeSample2D coproduct;
    private int completedRuns;

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        if (definition != null) Object.DestroyImmediate(definition);
    }

    [Test]
    public void IncompleteRunLeavesBathIdleAndShelfEmpty()
    {
        Create(false);
        Assert.That(controller.TryRun().canRun, Is.False);
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(controller.LatestOutcome, Is.Null);
        Assert.That(product.IsCurrent, Is.False);
        Assert.That(completedRuns, Is.Zero);
    }

    [Test]
    public void ReachingReadyDoesNotProduceAVialUntilPlayerStopsWarmth()
    {
        Create(false);
        PrepareAndRun(false);
        controller.TickHeat(6f);
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
        Assert.That(controller.LatestOutcome, Is.Null);
        Assert.That(product.IsCurrent, Is.False);
        Assert.That(completedRuns, Is.Zero);
        Assert.That(controller.TryRun().canRun, Is.False);
    }

    [TestCase(5.99f, ModeledWarmExposure.Short, false, "short_warm")]
    [TestCase(6f, ModeledWarmExposure.Controlled, true, "")]
    [TestCase(17.99f, ModeledWarmExposure.Controlled, true, "")]
    [TestCase(18f, ModeledWarmExposure.Prolonged, false, "prolonged_warm")]
    public void VesselLiftImmediatelyProducesOneEsterTrial(float seconds,
        ModeledWarmExposure exposure, bool accepted, string mistake)
    {
        Create(false);
        PrepareAndRun(false);
        controller.TickHeat(seconds);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out ReactionSetupOutcome outcome, out string reason), Is.True, reason);
        Assert.That(outcome, Is.SameAs(controller.LatestOutcome));
        Assert.That(outcome.exposure, Is.EqualTo(exposure));
        Assert.That(outcome.productName, Is.EqualTo("Ethyl benzoate"));
        Assert.That(outcome.targetMatched, Is.EqualTo(accepted));
        Assert.That(outcome.mistakeKey, Is.EqualTo(mistake));
        Assert.That(product.IsCurrent, Is.True);
        Assert.That(completedRuns, Is.EqualTo(1));
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out _, out _), Is.False);
        Assert.That(completedRuns, Is.EqualTo(1));
    }

    [Test]
    public void ProlongedEsterNeedsControlledRepeatAfterProductInspection()
    {
        Create(false);
        PrepareAndRun(false);
        controller.TickHeat(18f);
        controller.TryStopWarm(ModeledWarmStopMethod.VesselLift, out var outcome, out _);
        Assert.That(outcome.targetMatched, Is.False);
        Assert.That(outcome.feedbackMessage, Does.Contain("repeat").IgnoreCase);
        Assert.That(mistakes.GetMistakeCount("room4_level1",
            "room4_level1:prolonged_warm"), Is.EqualTo(1));
        Assert.That(product.InspectionKnot,
            Is.EqualTo("senior_chemist_c_room4_prolonged_ester"));
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.False);
        Assert.That(shelf.RecordInspection(coproduct), Is.True);
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.False);
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(controller.IsOutcomeInspectionComplete, Is.True);
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.False);
        Assert.That(controller.TryRun().canRun, Is.True);
        controller.TickHeat(6f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out var repeat, out _), Is.True);
        Assert.That(repeat.targetMatched, Is.True);
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(progression.IsLevelCleared("room4_level1"), Is.True);
    }

    [TestCase(5f, 1f, ModeledWarmExposure.Controlled)]
    [TestCase(17f, 1f, ModeledWarmExposure.Prolonged)]
    public void HeaterRemovalKeepsResidualWarmthUntilCoolingFinishes(float beforePark,
        float firstCoolingStep, ModeledWarmExposure finalExposure)
    {
        Create(false);
        PrepareAndRun(false);
        controller.TickHeat(beforePark);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.HeaterRemoved,
            out var pending, out var reason), Is.True, reason);
        Assert.That(pending, Is.Null);
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Cooling));
        controller.TickHeat(firstCoolingStep);
        Assert.That(controller.LatestOutcome, Is.Null);
        Assert.That(product.IsCurrent, Is.False);
        controller.TickHeat(1f);
        Assert.That(controller.LatestOutcome.exposure, Is.EqualTo(finalExposure));
        Assert.That(product.IsCurrent, Is.True);
        Assert.That(completedRuns, Is.EqualTo(1));
        controller.TickHeat(10f);
        Assert.That(completedRuns, Is.EqualTo(1));
    }

    [Test]
    public void LiftingDuringCoolingStopsImmediatelyWithoutSecondVial()
    {
        Create(false);
        PrepareAndRun(false);
        controller.TickHeat(5f);
        controller.TryStopWarm(ModeledWarmStopMethod.HeaterRemoved,
            out _, out _);
        controller.TickHeat(0.5f);
        Assert.That(controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
            out var outcome, out _), Is.True);
        Assert.That(outcome.exposure, Is.EqualTo(ModeledWarmExposure.Short));
        controller.TickHeat(3f);
        Assert.That(completedRuns, Is.EqualTo(1));
    }

    [Test]
    public void ResetDuringWarmthCancelsCycleAndRestoresAuthoredSetup()
    {
        Create(false);
        PrepareAndRun(false);
        controller.TickHeat(4f);
        controller.ResetAttempt();
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(controller.Configuration.heaterDocked, Is.False);
        Assert.That(controller.Configuration.secondReactantId, Is.Empty);
        controller.TickHeat(30f);
        Assert.That(controller.LatestOutcome, Is.Null);
        Assert.That(completedRuns, Is.Zero);
    }

    [Test]
    public void ReagentEditWhileWarmingIsRefusedWithoutChangingSetup()
    {
        Create(false);
        PrepareAndRun(false);
        Assert.That(controller.SetSecondReactant("methanol"), Is.False);
        Assert.That(controller.Configuration.secondReactantId, Is.EqualTo("ethanol"));
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Warming));
    }

    [Test]
    public void DialoguePausesWarmClock()
    {
        Create(false);
        PrepareAndRun(false);
        var dialogueObject = new GameObject("Dialogue");
        dialogueObject.SetActive(false);
        dialogueObject.transform.SetParent(root.transform);
        var dialogue = dialogueObject.AddComponent<DialogueBoxUI>();
        var instance = typeof(DialogueBoxUI).GetProperty("Instance",
            BindingFlags.Static | BindingFlags.Public);
        var open = typeof(DialogueBoxUI).GetProperty("IsOpen",
            BindingFlags.Instance | BindingFlags.Public);
        DialogueBoxUI previous = DialogueBoxUI.Instance;
        try
        {
            // EditMode does not run Awake on this inactive fixture. Install the
            // singleton explicitly, since TickHeat reads Instance rather than
            // searching for a DialogueBoxUI component.
            instance.SetValue(null, dialogue);
            open.SetValue(dialogue, true);
            Assert.That(DialogueBoxUI.Instance, Is.SameAs(dialogue));
            controller.TickHeat(6f);
            Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Warming));
            Assert.That(controller.HeatingElapsedSeconds, Is.Zero);
            open.SetValue(dialogue, false);
            controller.TickHeat(6f);
            Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
        }
        finally { instance.SetValue(null, previous); }
    }

    [Test]
    public void MovementLockingOverviewPausesWarmClock()
    {
        Create(false);
        PrepareAndRun(false);
        var playerObject = new GameObject("Player");
        playerObject.transform.SetParent(root.transform);
        playerObject.AddComponent<Rigidbody2D>();
        var player = playerObject.AddComponent<PlayerController>();
        player.SetMovementLocked(root, true);
        controller.TickHeat(6f);
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Warming));
        Assert.That(controller.HeatingElapsedSeconds, Is.Zero);
        player.SetMovementLocked(root, false);
        controller.TickHeat(6f);
        Assert.That(controller.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
    }

    [TestCase(ModeledWarmExposure.Short, "short_warm")]
    [TestCase(ModeledWarmExposure.Prolonged, "prolonged_warm")]
    public void ShortAndProlongedAspirinTrialsStayInspectableButNeedRepeat(
        ModeledWarmExposure exposure, string key)
    {
        Create(true);
        PrepareAndRun(true);
        controller.TickHeat(exposure == ModeledWarmExposure.Short ? 5f : 18f);
        controller.TryStopWarm(ModeledWarmStopMethod.VesselLift, out var outcome, out _);
        Assert.That(outcome.productName, Is.EqualTo("Aspirin"));
        Assert.That(outcome.targetMatched, Is.False);
        Assert.That(outcome.mistakeKey, Is.EqualTo(key));
        Assert.That(product.IsCurrent, Is.True);
        Assert.That(product.InspectionKnot, Is.EqualTo(exposure == ModeledWarmExposure.Short
            ? "senior_chemist_c_room4_short_warm"
            : "senior_chemist_c_room4_prolonged_aspirin"));
        Assert.That(shelf.RecordInspection(product), Is.True);
        Assert.That(progression.State.room4CrudeState,
            Is.EqualTo(Room4CrudeState.NotProduced));
    }

    [TestCase(false, 5f, "wrong_second_reactant", "Methyl benzoate")]
    [TestCase(false, 18f, "wrong_second_reactant", "Methyl benzoate")]
    [TestCase(true, 5f, "wrong_starting_material", "")]
    [TestCase(true, 18f, "wrong_starting_material", "")]
    public void WrongReagentStaysWrongRegardlessOfWarmExposure(bool aspirin,
        float seconds, string key, string productName)
    {
        Create(aspirin);
        PrepareAndRun(aspirin, wrongReagent: true);
        controller.TickHeat(seconds);
        controller.TryStopWarm(ModeledWarmStopMethod.VesselLift, out var outcome, out _);
        Assert.That(outcome.productName, Is.EqualTo(productName));
        Assert.That(outcome.targetMatched, Is.False);
        Assert.That(outcome.mistakeKey, Is.EqualTo(key));
        Assert.That(product.IsCurrent, Is.True);
        Assert.That(mistakes.GetMistakeCount(aspirin ? "room4_level2" : "room4_level1",
            (aspirin ? "room4_level2:" : "room4_level1:") +
            (seconds < 6f ? "short_warm" : "prolonged_warm")), Is.EqualTo(1),
            "The heat-control mistake should remain recorded alongside the reagent error.");
    }

    private void Create(bool aspirin)
    {
        completedRuns = 0;
        root = new GameObject("Room 4 warm bath fixture");
        progression = root.AddComponent<LevelProgressionManager>();
        mistakes = root.AddComponent<LabmateMistakeTracker>();
        controller = root.AddComponent<ReactionSetupController>();
        controller.BindServices(progression, mistakes);
        definition = ScriptableObject.CreateInstance<ReactionSetupDefinition>();
        definition.levelId = aspirin ? "room4_level2" : "room4_level1";
        definition.taskMode = aspirin
            ? ReactionSetupTaskMode.AspirinSynthesis
            : ReactionSetupTaskMode.GuidedEsterSynthesis;
        definition.targetStartingMaterialId = aspirin ? "salicylic_acid" : "benzoic_acid";
        definition.targetSecondReactantId = aspirin ? "ethanoic_anhydride" : "ethanol";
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
        controller.RunCompleted += _ => completedRuns++;
        product = CreateJar("ProductJar");
        coproduct = CreateJar("CoproductJar");
        shelf = new GameObject("OutputShelf").AddComponent<Room4OutcomeShelf2D>();
        shelf.transform.SetParent(root.transform);
        shelf.Configure(controller, product, coproduct);
    }

    private Room4OutcomeSample2D CreateJar(string name)
    {
        var jar = new GameObject(name);
        jar.transform.SetParent(root.transform);
        jar.AddComponent<BoxCollider2D>();
        return jar.AddComponent<Room4OutcomeSample2D>();
    }

    private void PrepareAndRun(bool aspirin, bool wrongReagent = false)
    {
        if (aspirin)
        {
            controller.SetStartingMaterial(wrongReagent ? "benzoic_acid" : "salicylic_acid");
            controller.SetSecondReactant("ethanoic_anhydride");
            DoseCatalyst("phosphoric_acid");
            controller.SetBathPlaced(true);
            controller.SetVesselPrepared(true);
        }
        else
        {
            controller.SetSecondReactant(wrongReagent ? "methanol" : "ethanol");
            DoseCatalyst("sulfuric_acid");
        }
        controller.SetHeaterDocked(true);
        Assert.That(controller.TryRun().canRun, Is.True);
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
}
