using System;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinTrialLateHandoffTests
{
    private GameObject root;
    private AspirinTrialController2D owner;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Late handoff fixture");
        var progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        progress.SetCurrentLocation("room6", "room6_level1");
        var trial = new GameObject("Trial");
        trial.transform.SetParent(root.transform);
        owner = trial.AddComponent<AspirinTrialController2D>();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
    }

    [Test]
    public void ReactionVialTravelsBeforeIsolationCanUseItAndResetInvalidatesIt()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(Enum.TryParse("ReactionToIsolation",
            out AspirinTrialHandoffBeltKind kind), Is.True);

        AspirinTrialHandoffBelt2D belt = MakeBelt(kind);
        Assert.That(belt.Dispatch(state.RunVersion, "TRIAL VIAL", Color.cyan), Is.True);
        Assert.That(belt.HasArrived(state.RunVersion), Is.False);
        Arrive(belt);
        Assert.That(state.FedReaction, Is.SameAs(state.CurrentReaction));
        Assert.That(belt.HasArrived(state.RunVersion), Is.False,
            "Arrival consumes the belt token and seats the vial once.");

        state.ResetRig();
        Assert.That(state.FedReaction, Is.Null,
            "An upstream reset cannot leave a valid vial at Station 4.");
    }

    [Test]
    public void ReactionShelfDispatchesVialInsteadOfPuttingItInHand()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(Enum.TryParse("ReactionToIsolation",
            out AspirinTrialHandoffBeltKind kind), Is.True);
        AspirinTrialHandoffBelt2D belt = MakeBelt(kind);
        var shelfObject = new GameObject("Vial shelf");
        shelfObject.transform.SetParent(root.transform);
        AspirinTrialSample2D shelf = shelfObject.AddComponent<AspirinTrialSample2D>();
        shelf.Configure(owner, true, null, null);
        MethodInfo bind = typeof(AspirinTrialSample2D).GetMethod(
            "ConfigureHandoffs", BindingFlags.Public | BindingFlags.Instance);
        Assert.That(bind, Is.Not.Null,
            "The source shelf needs a current-artifact belt connection.");
        bind.Invoke(shelf, new object[] { belt, null });

        shelf.Interact(null);
        Assert.That(belt.IsInTransit, Is.True);
        Assert.That(state.HeldReaction, Is.Null,
            "The vial must travel before the next station can use it.");
    }

    [Test]
    public void IsolationFeedSeatsTheArrivedVialWithoutASecondInteraction()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(Enum.TryParse("ReactionToIsolation",
            out AspirinTrialHandoffBeltKind kind), Is.True);
        AspirinTrialHandoffBelt2D belt = MakeBelt(kind);
        Assert.That(state.FedReaction, Is.Null);

        Assert.That(belt.Dispatch(state.RunVersion, "VIAL", Color.cyan), Is.True);
        Assert.That(state.FedReaction, Is.Null);
        Arrive(belt);
        Assert.That(state.FedReaction, Is.SameAs(state.CurrentReaction));
        Assert.That(belt.HasArrived(state.RunVersion), Is.False);
        Assert.That(owner.ReceiveReactionAtIsolation(state.RunVersion), Is.False,
            "A duplicate arrival cannot feed the same vial twice.");
    }

    [Test]
    public void IceWaterMustBeTakenAndPlacedForTheCurrentVial()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryReceiveReactionFromBelt(state.RunVersion, out _),
            Is.True);
        var sourceObject = new GameObject("Ice-water source");
        sourceObject.transform.SetParent(root.transform);
        var source = sourceObject.AddComponent<AspirinTrialIceWater2D>();
        source.Configure(owner, true, null, null, null);
        var receiverObject = new GameObject("Quench receiver");
        receiverObject.transform.SetParent(root.transform);
        var receiver = receiverObject.AddComponent<AspirinTrialIceWater2D>();
        receiver.Configure(owner, false, source, null, null);

        receiver.Interact(null);
        Assert.That(state.IsWaterAdded, Is.False);
        source.Interact(null);
        Assert.That(source.HasCurrentContainer, Is.True);
        receiver.Interact(null);
        Assert.That(state.IsWaterAdded, Is.True);
        Assert.That(source.HasCurrentContainer, Is.False);

        state.ResetRig();
        Assert.That(state.IsWaterAdded, Is.False);
        receiver.Interact(null);
        Assert.That(state.IsWaterAdded, Is.False,
            "An old container cannot quench a later run.");
    }

    [Test]
    public void ANoSolidJarCannotEnterPolishingAndCanBeCarried()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.CurrentJar.HasRetainedCrystals, Is.False);
        Assert.That(Enum.TryParse("JarToPolishing",
            out AspirinTrialHandoffBeltKind polishKind), Is.True);
        AspirinTrialHandoffBelt2D polish = MakeBelt(polishKind);
        Assert.That(polish.Dispatch(state.SendVersion, "JAR", Color.cyan), Is.False);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.HeldResult, Is.SameAs(state.CurrentJar));
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        Assert.That(state.HeldResult, Is.Null);
    }

    [Test]
    public void FirstPassShelfColdRinsesThenSendsJarToPolishing()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.CurrentJar.HasRetainedCrystals, Is.True);
        Assert.That(state.CurrentJar.FirstRinse, Is.EqualTo(AspirinTrialRinse.Unset));

        AspirinTrialHandoffBelt2D polish = MakeBelt(
            AspirinTrialHandoffBeltKind.JarToPolishing);
        var shelfObject = new GameObject("Result shelf");
        shelfObject.transform.SetParent(root.transform);
        AspirinTrialSample2D shelf = shelfObject.AddComponent<AspirinTrialSample2D>();
        shelf.Configure(owner, false, null, null);
        shelf.ConfigureHandoffs(polish, null);
        shelf.Interact(null);

        Assert.That(state.CurrentJar.FirstRinse, Is.EqualTo(AspirinTrialRinse.Cold));
        Assert.That(state.HeldResult, Is.Null);
        Assert.That(polish.IsInTransit, Is.True);
        Assert.That(owner.LastNotice, Does.Contain("cold rinse").IgnoreCase,
            "Collecting the crude solid should reveal its automatic rinse before the belt carries it away.");
    }

    [Test]
    public void NoSolidShelfLetsPlayerCarryDiagnosticJarWithoutCreatingAWorkupJar()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out _), Is.True);

        AspirinTrialHandoffBelt2D polish = MakeBelt(
            AspirinTrialHandoffBeltKind.JarToPolishing);
        AspirinTrialHandoffBelt2D legacyDiagnostic = MakeBelt(
            AspirinTrialHandoffBeltKind.DiagnosticToMentor);
        var shelfObject = new GameObject("Diagnostic shelf");
        shelfObject.transform.SetParent(root.transform);
        AspirinTrialSample2D shelf = shelfObject.AddComponent<AspirinTrialSample2D>();
        shelf.Configure(owner, false, null, null);
        shelf.ConfigureHandoffs(polish, legacyDiagnostic);
        shelf.Interact(null);

        Assert.That(polish.IsInTransit, Is.False);
        Assert.That(legacyDiagnostic.IsInTransit, Is.False);
        Assert.That(state.HeldResult, Is.SameAs(state.CurrentJar));
        Assert.That(state.CurrentJar.FirstRinse, Is.EqualTo(AspirinTrialRinse.Unset));
    }

    [Test]
    public void MentorWaitsForThePlayerToCarryTheDiagnosticJar()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out _), Is.True);

        var tableObject = new GameObject("Manual Mentor table");
        tableObject.transform.SetParent(root.transform);
        AspirinTrialNarrative2D narrative = tableObject.AddComponent<AspirinTrialNarrative2D>();
        narrative.Configure(owner, null);
        AspirinTrialReviewTable2D table = tableObject.AddComponent<AspirinTrialReviewTable2D>();
        table.Configure(narrative, null);
        table.ConfigureManualHandoff(owner);

        table.Interact(null);
        Assert.That(narrative.LastDialogueKnot, Is.Null,
            "Mentor must wait until the player actually carries the jar.");
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        table.Interact(null);
        Assert.That(narrative.LastDialogueKnot,
            Is.EqualTo("mentor_room6_distillation"));
    }

    [Test]
    public void AcceptedSampleCanBePresentedAgainAfterDialogueInterruption()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _),
            Is.True);
        Assert.That(state.TryDry(out _), Is.True);

        var tableObject = new GameObject("Mentor table");
        tableObject.transform.SetParent(root.transform);
        AspirinTrialNarrative2D narrative = tableObject.AddComponent<AspirinTrialNarrative2D>();
        narrative.Configure(owner, null);
        AspirinTrialReviewTable2D table = tableObject.AddComponent<AspirinTrialReviewTable2D>();
        table.Configure(narrative, null);
        table.ConfigureManualHandoff(owner);

        table.Interact(null);
        Assert.That(narrative.LastDialogueKnot, Is.Null);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        table.Interact(null);
        Assert.That(narrative.LastDialogueKnot, Is.EqualTo("mentor_room6_success"));
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room6_level1"),
            Is.True);

        // Closing a success dialogue early must still leave a world action
        // that reopens the current carried result review.
        table.Interact(null);
        Assert.That(narrative.LastDialogueKnot, Is.EqualTo("mentor_room6_success"));
    }

    [Test]
    public void ObjectiveAdvancesToIsolationOnlyWhenTheVialArrives()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        AspirinTrialHandoffBelt2D belt = MakeBelt(
            AspirinTrialHandoffBeltKind.ReactionToIsolation);
        MethodInfo configure = typeof(AspirinTrialController2D).GetMethod(
            "ConfigureHandoffs", BindingFlags.Instance | BindingFlags.Public);
        Assert.That(configure, Is.Not.Null);
        configure.Invoke(owner, new object[] { null, null, belt, null, null, null });

        Assert.That(owner.GetObjectiveOnEntry(), Does.StartWith("Station 3"));
        Assert.That(belt.Dispatch(state.RunVersion, "VIAL", Color.cyan), Is.True);
        Assert.That(owner.GetObjectiveOnEntry(), Does.StartWith("Station 3"));
        Arrive(belt);
        Assert.That(owner.GetObjectiveOnEntry(), Does.StartWith("Station 4"));
    }

    [Test]
    public void CoolingBeforeDissolutionKeepsOriginalGrainsVisible()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.True);

        var visualObject = new GameObject("Workup visual");
        visualObject.transform.SetParent(root.transform);
        var visual = visualObject.AddComponent<AspirinTrialWorkupVisual2D>();
        var specimen = new GameObject("Specimen").AddComponent<SpriteRenderer>();
        var grains = new GameObject("Original grains").AddComponent<SpriteRenderer>();
        var crystals = new GameObject("Reformed crystals").AddComponent<SpriteRenderer>();
        specimen.transform.SetParent(visualObject.transform);
        grains.transform.SetParent(visualObject.transform);
        crystals.transform.SetParent(visualObject.transform);
        visual.Configure(owner, specimen, grains, crystals, null, null,
            Vector2.zero, Vector2.right, Vector2.right * 2f, Vector2.right * 3f);

        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.AddWarmEthanolPortion,
            out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        state.TickWorkupCooling(3f);
        visual.Refresh();
        Assert.That(grains.enabled, Is.True);
        Assert.That(crystals.enabled, Is.False);
        Assert.That(visual.CurrentCue, Does.Contain("UNDISSOLVED"));

        Assert.That(state.TryRestartWorkup(out _), Is.True);
        for (int portion = 0; portion < 2; portion++)
            Assert.That(state.TryWorkup(AspirinTrialWorkupAction.AddWarmEthanolPortion,
                out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        state.TickWorkupCooling(3f);
        visual.Refresh();
        Assert.That(grains.enabled, Is.False);
        Assert.That(crystals.enabled, Is.True);
        Assert.That(visual.CurrentCue, Does.Contain("RE-FORMED"));
    }

    [Test]
    public void EmptyCrudeCollectorCannotDispatchOrThrow()
    {
        AspirinTrialHandoffBelt2D polish = MakeBelt(
            AspirinTrialHandoffBeltKind.JarToPolishing);
        var shelfObject = new GameObject("Empty result shelf");
        shelfObject.transform.SetParent(root.transform);
        AspirinTrialSample2D shelf = shelfObject.AddComponent<AspirinTrialSample2D>();
        shelf.Configure(owner, false, null, null);
        shelf.ConfigureHandoffs(polish, null);

        Assert.DoesNotThrow(() => shelf.Interact(null));
        Assert.That(polish.IsInTransit, Is.False);
        Assert.That(owner.LastNotice, Does.Contain("No result"));
    }

    [Test]
    public void WetFilteredSolidStaysAtStationFiveUntilItIsWashedAndDry()
    {
        AspirinTrialState state = owner.State;
        PrepareReaction(state);
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);

        AspirinTrialHandoffBelt2D legacyFinal = MakeBelt(
            AspirinTrialHandoffBeltKind.PolishedToMentor);
        var shelfObject = new GameObject("Polished output shelf");
        shelfObject.transform.SetParent(root.transform);
        AspirinTrialSample2D shelf = shelfObject.AddComponent<AspirinTrialSample2D>();
        shelf.ConfigurePolished(owner, null, null);
        shelf.ConfigureHandoffs(legacyFinal, null);
        shelf.Interact(null);
        Assert.That(state.HeldPolishedSample, Is.Null);

        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _),
            Is.True);
        Assert.That(state.TryDry(out _), Is.True);
        shelf.Refresh();
        shelf.Interact(null);
        Assert.That(state.HeldPolishedSample, Is.SameAs(state.CurrentPolishedSample));
        Assert.That(legacyFinal.IsInTransit, Is.False);
    }

    private AspirinTrialHandoffBelt2D MakeBelt(AspirinTrialHandoffBeltKind kind)
    {
        var item = new GameObject(kind.ToString());
        item.transform.SetParent(root.transform);
        var input = new GameObject("IN");
        input.transform.SetParent(item.transform);
        var output = new GameObject("OUT");
        output.transform.SetParent(item.transform);
        output.transform.position = new Vector2(3f, 0f);
        var belt = item.AddComponent<AspirinTrialHandoffBelt2D>();
        belt.Configure(owner, kind, input.transform, output.transform,
            null, null, 0.1f);
        return belt;
    }

    private static void Arrive(AspirinTrialHandoffBelt2D belt)
    {
        typeof(AspirinTrialHandoffBelt2D).GetField("elapsed",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(belt, 0.1f);
        typeof(AspirinTrialHandoffBelt2D).GetMethod("Update",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(belt, null);
    }

    private static void PrepareReaction(AspirinTrialState state)
    {
        Assert.That(state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _), Is.True);
        Assert.That(state.TryReceiveStarterAtPreparation(out _), Is.True);
        Assert.That(state.TryTarePreparationBalance(out _), Is.True);
        Assert.That(state.TryAdjustChargeMass(1f, out _), Is.True);
        Assert.That(state.TrySealPreparedCharge(out _), Is.True);
        Assert.That(state.TryHoldPreparedCharge(out _), Is.True);
        Assert.That(state.TryLoadSynthesis(out _), Is.True);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(state.TryMeasurePartnerVolume(2f, out _), Is.True);
        Assert.That(state.TryPourPartner(out _), Is.True);
        state.SetCatalyst(AspirinTrialCatalyst.PhosphoricAcid);
        for (int i = 0; i < 5; i++)
            Assert.That(state.TryAddCatalystDrop(out _), Is.True);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
    }
}

public sealed class AspirinTrialLateHandoffSceneTests
{
    private Scene scene;

    [TearDown]
    public void Close()
    {
        if (scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void StationSixReceivesThePlayerCarriedResultWithoutConveyorTracks()
    {
        scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity",
            OpenSceneMode.Additive);
        Transform room = scene.GetRootGameObjects().Single(item =>
            item.name == "Room6-AspirinApplicationChamber").transform;
        AspirinTrialRoomBuilder2D.Rebuild(room);
        Transform trial = room.Find("Room6_ConnectedTrial");

        Assert.That(trial.Find("CrudeDiagnosticBelt"), Is.Null);
        Assert.That(trial.Find("PolishedToMentorBelt"), Is.Null);
    }

    [Test]
    public void FourInterstationBeltsHaveOrthogonalTracks()
    {
        scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity",
            OpenSceneMode.Additive);
        Transform room = scene.GetRootGameObjects().Single(item =>
            item.name == "Room6-AspirinApplicationChamber").transform;
        AspirinTrialRoomBuilder2D.Rebuild(room);
        Transform trial = room.Find("Room6_ConnectedTrial");
        AspirinTrialHandoffBelt2D[] belts =
            trial.GetComponentsInChildren<AspirinTrialHandoffBelt2D>(true);
        foreach (AspirinTrialHandoffBeltKind kind in new[] {
            AspirinTrialHandoffBeltKind.StarterToPreparation,
            AspirinTrialHandoffBeltKind.PreparedChargeToSynthesis,
            AspirinTrialHandoffBeltKind.ReactionToIsolation,
            AspirinTrialHandoffBeltKind.JarToPolishing })
        {
            AspirinTrialHandoffBelt2D belt = belts.SingleOrDefault(item =>
                item.Kind == kind);
            Assert.That(belt, Is.Not.Null, kind.ToString());
            Assert.That(belt.Waypoints, Is.Not.Null.And.Length.GreaterThanOrEqualTo(2),
                kind.ToString());
            for (int index = 1; index < belt.Waypoints.Length; index++)
            {
                Vector2 before = belt.Waypoints[index - 1];
                Vector2 after = belt.Waypoints[index];
                Assert.That(Mathf.Abs(before.x - after.x) < 0.001f ||
                    Mathf.Abs(before.y - after.y) < 0.001f, Is.True,
                    kind + " has a diagonal segment.");
            }
        }
        Assert.That(belts.Length, Is.EqualTo(4),
            "The final sample and no-solid diagnostic jar are carried to Mentor.");
    }

    [Test]
    public void StationFourProcessIsSolidButItsResultHasAWestWalkingAlcove()
    {
        scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity",
            OpenSceneMode.Additive);
        Transform room = scene.GetRootGameObjects().Single(item =>
            item.name == "Room6-AspirinApplicationChamber").transform;
        AspirinTrialRoomBuilder2D.Rebuild(room);
        Transform trial = room.Find("Room6_ConnectedTrial");
        BoxCollider2D guard = trial.Find("Station4ProcessGuard")
            ?.GetComponent<BoxCollider2D>();
        Assert.That(guard, Is.Not.Null);
        Assert.That(guard.isTrigger, Is.False);
        Physics2D.SyncTransforms();
        Assert.That(Physics2D.CircleCastAll(new Vector2(23f, -23f), 0.5f,
            Vector2.up, 17f).Any(hit => hit.collider == guard), Is.True,
            "The player and labmate must go around the process footprint.");
        Vector2 jar = trial.Find("ResultJarShelf").position;
        Assert.That(guard.bounds.min.x - jar.x, Is.GreaterThanOrEqualTo(1.5f));
        Assert.That(jar.x - trial.Find("Station5Area")
            .GetComponent<SpriteRenderer>().bounds.max.x,
            Is.GreaterThanOrEqualTo(3f));
        Assert.That(guard.OverlapPoint(new Vector2(jar.x, jar.y)), Is.False,
            "The E trigger remains in the result alcove, outside the machinery.");
    }
}
