using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using TMPro;

public sealed class AspirinTrialWorldInteractionTests
{
    [Test]
    public void PreparationAndDosingUseTheSameDispatchedBatch()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        Assert.That(trial.ReceiveStarterAtPreparation(), Is.True);
        Assert.That(trial.TarePreparationBalance(), Is.True);
        Assert.That(trial.AdjustChargeMass(1f), Is.True);
        Assert.That(trial.SealPreparedCharge(), Is.True);
        Assert.That(trial.HoldPreparedCharge(), Is.True);
        Assert.That(trial.LoadSynthesis(), Is.True);

        Assert.That(trial.State.LoadedSynthesisCharge.SourceCarrier,
            Is.SameAs(trial.State.CurrentStarterCarrier));
        Assert.That(trial.State.LoadedSynthesisCharge.MassGrams,
            Is.EqualTo(1f).Within(0.01f));
        Assert.That(trial.SetPartner(AspirinTrialPartner.EthanoicAnhydride), Is.True);
        Assert.That(trial.MeasurePartnerVolume(2f), Is.True);
        Assert.That(trial.PourPartner(), Is.True);
        Assert.That(trial.SetCatalyst(AspirinTrialCatalyst.PhosphoricAcid), Is.True);
        for (int i = 0; i < 5; i++)
            Assert.That(trial.AddCatalystDrop(), Is.True);
        Assert.That(trial.State.PouredPartnerVolumeMl, Is.EqualTo(2f).Within(0.01f));
        Assert.That(trial.State.CatalystDropCount, Is.EqualTo(5));
    }

    [Test]
    public void FirstBalanceHoldTaresBeforeAddingAndResumesWithoutRetaring()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        Assert.That(trial.ReceiveStarterAtPreparation(), Is.True);
        AspirinTrialPreparationBench2D balance = Child("Balance hold")
            .AddComponent<AspirinTrialPreparationBench2D>();
        balance.Configure(trial, AspirinTrialPreparationAction.AddStarter,
            null, null, gramsPerSecond: 0.4f);
        balance.SetInteractionFocus(true);

        balance.Interact(null);
        Assert.That(balance.IsAdding, Is.True);
        AdvanceHold(balance, "AdvanceAdding", 0.2f, true);
        Assert.That(trial.PreparationBalanceTared, Is.False);
        Assert.That(trial.PreparationMassGrams, Is.Zero);

        AdvanceHold(balance, "AdvanceAdding", 0.2f, true);
        Assert.That(trial.PreparationBalanceTared, Is.True);
        AdvanceHold(balance, "AdvanceAdding", 1f, true);
        float firstMass = trial.PreparationMassGrams;
        Assert.That(firstMass, Is.GreaterThan(0f));

        AdvanceHold(balance, "AdvanceAdding", 0f, false);
        Assert.That(balance.IsAdding, Is.False);
        AdvanceHold(balance, "AdvanceAdding", 1f, true);
        Assert.That(trial.PreparationMassGrams, Is.EqualTo(firstMass).Within(0.001f));

        balance.Interact(null);
        AdvanceHold(balance, "AdvanceAdding", 0.5f, true);
        Assert.That(trial.PreparationMassGrams, Is.GreaterThan(firstMass));
        Assert.That(trial.PreparationBalanceTared, Is.True);
    }

    [Test]
    public void InterruptedBalanceTareLeavesNoMeasuredStarter()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        Assert.That(trial.ReceiveStarterAtPreparation(), Is.True);
        AspirinTrialPreparationBench2D balance = Child("Interrupted balance")
            .AddComponent<AspirinTrialPreparationBench2D>();
        balance.Configure(trial, AspirinTrialPreparationAction.AddStarter,
            null, null);
        balance.SetInteractionFocus(true);
        balance.Interact(null);
        AdvanceHold(balance, "AdvanceAdding", 0.2f, true);
        balance.SetInteractionFocus(false);

        Assert.That(balance.IsAdding, Is.False);
        Assert.That(trial.PreparationBalanceTared, Is.False);
        Assert.That(trial.PreparationMassGrams, Is.Zero);
    }

    [Test]
    public void SharedBalanceDisplayKeepsTaringUntilHoldFinishes()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        Assert.That(trial.ReceiveStarterAtPreparation(), Is.True);
        TMP_Text readout = Child("Shared balance readout").AddComponent<TextMeshPro>();
        AspirinTrialPreparationBench2D balance = Child("Balance control")
            .AddComponent<AspirinTrialPreparationBench2D>();
        balance.Configure(trial, AspirinTrialPreparationAction.AddStarter,
            null, null, balanceDisplay: readout);
        AspirinTrialPreparationBench2D intake = Child("Intake control")
            .AddComponent<AspirinTrialPreparationBench2D>();
        intake.Configure(trial, AspirinTrialPreparationAction.ReceiveStarter,
            null, null, balanceDisplay: readout);
        AspirinTrialPreparationBench2D correction = Child("Correction control")
            .AddComponent<AspirinTrialPreparationBench2D>();
        correction.Configure(trial, AspirinTrialPreparationAction.RemoveStarter,
            null, null, balanceDisplay: readout);
        balance.SetInteractionFocus(true);
        balance.Interact(null);
        AdvanceHold(balance, "AdvanceAdding", 0.2f, true);

        typeof(AspirinTrialPreparationBench2D).GetMethod("Refresh",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(intake, null);
        typeof(AspirinTrialPreparationBench2D).GetMethod("Refresh",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(correction, null);
        Assert.That(readout.text, Does.Contain("TARING"));
    }

    [Test]
    public void CatalystDropperTapAndHoldCommitOnlyCountedDrops()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        PrimePreparationAfterDispatch(trial.State);
        Assert.That(trial.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid), Is.True);
        AspirinTrialDosingStand2D dropper = Child("Catalyst dropper")
            .AddComponent<AspirinTrialDosingStand2D>();
        dropper.Configure(trial, AspirinTrialDosingAction.AddCatalystDrop,
            null, null);
        dropper.SetInteractionFocus(true);

        dropper.Interact(null);
        Assert.That(dropper.IsDropping, Is.True);
        Assert.That(trial.CatalystDropCount, Is.EqualTo(1));
        AdvanceHold(dropper, "AdvanceDropping", 0.54f, true);
        Assert.That(trial.CatalystDropCount, Is.EqualTo(1));
        AdvanceHold(dropper, "AdvanceDropping", 0.02f, true);
        Assert.That(trial.CatalystDropCount, Is.EqualTo(2));
        AdvanceHold(dropper, "AdvanceDropping", 1.7f, true);
        Assert.That(trial.CatalystDropCount, Is.EqualTo(3),
            "A slow frame must not commit multiple unseen drops.");
        AdvanceHold(dropper, "AdvanceDropping", 0.55f, true);
        AdvanceHold(dropper, "AdvanceDropping", 0.55f, true);
        Assert.That(trial.CatalystDropCount, Is.EqualTo(5));

        AdvanceHold(dropper, "AdvanceDropping", 0f, false);
        Assert.That(dropper.IsDropping, Is.False);
        AdvanceHold(dropper, "AdvanceDropping", 1f, true);
        Assert.That(trial.CatalystDropCount, Is.EqualTo(5));
    }

    [Test]
    public void CatalystHoldDoesNotCorrectWrongDropperOrOverFiveDrops()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        PrimePreparationAfterDispatch(trial.State);
        Assert.That(trial.SetCatalyst(AspirinTrialCatalyst.Water), Is.True);
        AspirinTrialDosingStand2D dropper = Child("Water dropper")
            .AddComponent<AspirinTrialDosingStand2D>();
        dropper.Configure(trial, AspirinTrialDosingAction.AddCatalystDrop,
            null, null);
        dropper.SetInteractionFocus(true);

        dropper.Interact(null);
        for (int i = 0; i < 6; i++)
            AdvanceHold(dropper, "AdvanceDropping", 0.55f, true);
        Assert.That(trial.State.Catalyst, Is.EqualTo(AspirinTrialCatalyst.Water));
        Assert.That(trial.CatalystDropCount, Is.EqualTo(5),
            "The held dropper stops at the posted five-drop reference.");
        dropper.SetInteractionFocus(false);
        Assert.That(dropper.IsDropping, Is.False);
    }

    [Test]
    public void PouredLiquidKeepsTheMatchingBottleInThePartnerDock()
    {
        AspirinTrialDock2D dock = Child("Partner dock")
            .AddComponent<AspirinTrialDock2D>();
        dock.Configure(trial, false, null);
        AspirinTrialModel2D first = Child("Ethanoic acid bottle")
            .AddComponent<AspirinTrialModel2D>();
        first.Configure(trial, AspirinTrialStarter.None,
            AspirinTrialPartner.EthanoicAcid, "CH3COOH", null, null);
        AspirinTrialModel2D replacement = Child("Anhydride bottle")
            .AddComponent<AspirinTrialModel2D>();
        replacement.Configure(trial, AspirinTrialStarter.None,
            AspirinTrialPartner.EthanoicAnhydride, "(CH3CO)2O", null, null);

        Assert.That(dock.TryAccept(first), Is.True);
        Assert.That(trial.State.Partner, Is.EqualTo(AspirinTrialPartner.EthanoicAcid));
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        PrimePreparationAfterDispatch(trial.State);
        Assert.That(trial.MeasurePartnerVolume(2f), Is.True);
        Assert.That(trial.PourPartner(), Is.True);

        Assert.That(dock.TryAccept(replacement), Is.False);
        Assert.That(dock.Occupant, Is.SameAs(first));
        Assert.That(trial.State.Partner, Is.EqualTo(AspirinTrialPartner.EthanoicAcid));
    }

    [Test]
    public void WorkupHoldCancelsOnReleaseAndCommitsOnlyOnce()
    {
        var hold = new AspirinTrialHoldProgress(1.2f);
        hold.Begin();
        Assert.That(hold.Advance(0.7f, true), Is.False);
        Assert.That(hold.Advance(0f, false), Is.False);
        Assert.That(hold.Fraction, Is.EqualTo(0f));
        hold.Begin();
        Assert.That(hold.Advance(0.7f, true), Is.False);
        Assert.That(hold.Advance(0.5f, true), Is.True);
        Assert.That(hold.Advance(1f, true), Is.False,
            "A single sustained hold may commit only one operation.");
    }
    private GameObject root;
    private LevelProgressionManager progress;
    private AspirinTrialController2D trial;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 trial fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        progress.SetCurrentLocation("room6", "room6_level1");
        trial = Child("Trial").AddComponent<AspirinTrialController2D>();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    [Test]
    public void RackInteractionPicksUpAndReturnsTheSameSample()
    {
        AspirinTrialStarterRackItem2D rack = Rack("Benzoic rack",
            AspirinTrialStarter.BenzoicAcid, out SpriteRenderer art,
            out TMP_Text label);

        Assert.That(rack.GetComponent<BoxCollider2D>().isTrigger, Is.True);
        Assert.That(rack.PromptText, Does.Contain("pick up benzoic acid"));
        rack.Interact(null);
        Assert.That(trial.State.HeldStarterCandidate,
            Is.EqualTo(AspirinTrialStarter.BenzoicAcid));
        Assert.That(trial.State.CurrentStarterCarrier, Is.Null);
        Assert.That(art.enabled, Is.False);
        Assert.That(label.text, Does.Contain("E RETURN"));
        Assert.That(rack.PromptText, Does.Contain("return benzoic acid"));

        rack.Interact(null);
        Assert.That(trial.State.HeldStarterCandidate,
            Is.EqualTo(AspirinTrialStarter.None));
        Assert.That(art.enabled, Is.True);
        Assert.That(label.text, Does.Contain("E PICK UP"));
    }

    [Test]
    public void FirstFilterPaperFeedSelectsVisibleConveyorBranch()
    {
        SpriteRenderer normalPaper = Child("normal filter paper art")
            .AddComponent<SpriteRenderer>();
        SpriteRenderer normalHose = Child("normal filter hose art")
            .AddComponent<SpriteRenderer>();
        SpriteRenderer earlyPaper = Child("early filter paper art")
            .AddComponent<SpriteRenderer>();
        SpriteRenderer earlyHose = Child("early filter hose art")
            .AddComponent<SpriteRenderer>();
        SpriteRenderer matchingArt = Child("matching feed art")
            .AddComponent<SpriteRenderer>();
        SpriteRenderer smallArt = Child("small feed art")
            .AddComponent<SpriteRenderer>();
        AspirinTrialRail2D matchingRail = Child("matching feed rail")
            .AddComponent<AspirinTrialRail2D>();
        matchingRail.Configure((AspirinTrialRailKind)System.Enum.Parse(
                typeof(AspirinTrialRailKind), "PaperFeedMatching"),
            new[] { new Vector2(0f, 0f), new Vector2(2f, 0f) },
            new[] { matchingArt });
        AspirinTrialRail2D smallRail = Child("small feed rail")
            .AddComponent<AspirinTrialRail2D>();
        smallRail.Configure((AspirinTrialRailKind)System.Enum.Parse(
                typeof(AspirinTrialRailKind), "PaperFeedSmall"),
            new[] { new Vector2(0f, -1f), new Vector2(2f, -1f) },
            new[] { smallArt });
        AspirinTrialFilterSetup2D feed = Child("paper feed lever")
            .AddComponent<AspirinTrialFilterSetup2D>();
        feed.Configure(trial, (AspirinTrialFilterSetupAction)System.Enum.Parse(
                typeof(AspirinTrialFilterSetupAction), "PaperFeedRoute"),
            null, null, normalPaper, normalHose, earlyPaper, earlyHose,
            matchingRail, smallRail);
        AspirinTrialFilterSetup2D hose = Child("Vacuum coupler")
            .AddComponent<AspirinTrialFilterSetup2D>();
        hose.Configure(trial, AspirinTrialFilterSetupAction.VacuumHose,
            null, null, normalPaper, normalHose, earlyPaper, earlyHose);

        Assert.That(feed.GetComponent<BoxCollider2D>().isTrigger, Is.False);
        Assert.That(trial.State.FilterPaper, Is.EqualTo(AspirinTrialFilterPaper.Unset));
        Assert.That(matchingArt.color.a, Is.LessThan(0.6f));
        Assert.That(smallArt.color.a, Is.LessThan(0.6f));
        feed.Interact(null);
        Assert.That(trial.State.FilterPaper, Is.EqualTo(AspirinTrialFilterPaper.Matching));
        Assert.That(matchingArt.color.a, Is.GreaterThan(0.8f));
        Assert.That(smallArt.color.a, Is.LessThan(0.6f));
        feed.Interact(null);
        Assert.That(trial.State.FilterPaper, Is.EqualTo(AspirinTrialFilterPaper.Undersized));
        Assert.That(normalPaper.transform.localScale.x, Is.LessThan(1f));
        Assert.That(matchingArt.color.a, Is.LessThan(0.6f));
        Assert.That(smallArt.color.a, Is.GreaterThan(0.8f));
        feed.Interact(null);
        Assert.That(trial.State.FilterPaper, Is.EqualTo(AspirinTrialFilterPaper.Matching));
        hose.Interact(null);
        Assert.That(trial.State.VacuumConnected, Is.True);
        Assert.That(normalPaper.enabled, Is.True);
        Assert.That(normalHose.enabled, Is.True);
        Assert.That(earlyPaper.enabled, Is.False);
        Assert.That(earlyHose.enabled, Is.False);
        trial.SetSeparation(AspirinTrialSeparation.FilterBeforeCooling);
        Assert.That(normalPaper.enabled, Is.False);
        Assert.That(normalHose.enabled, Is.False);
        Assert.That(earlyPaper.enabled, Is.True);
        Assert.That(earlyHose.enabled, Is.True);
        hose.Interact(null);
        Assert.That(trial.State.VacuumConnected, Is.False);
        Assert.That(earlyHose.enabled, Is.False);
        trial.ResetRoute();
        Assert.That(matchingArt.color.a, Is.LessThan(0.6f));
        Assert.That(smallArt.color.a, Is.LessThan(0.6f));
    }

    [Test]
    public void RackInteractionSwapsOneHeldSampleForAnother()
    {
        AspirinTrialStarterRackItem2D salicylic = Rack("Salicylic rack",
            AspirinTrialStarter.SalicylicAcid, out SpriteRenderer salicylicArt,
            out _);
        AspirinTrialStarterRackItem2D benzoic = Rack("Benzoic rack",
            AspirinTrialStarter.BenzoicAcid, out SpriteRenderer benzoicArt,
            out _);
        SpriteRenderer carryArt = Child("Carry art").AddComponent<SpriteRenderer>();
        TMP_Text carryLabel = Child("Carry label").AddComponent<TextMeshPro>();
        AspirinTrialCarryVisual2D carry = Child("Held sample")
            .AddComponent<AspirinTrialCarryVisual2D>();
        carry.Configure(trial, Child("Player").transform, carryArt, carryLabel);

        salicylic.Interact(null);
        carry.Refresh();
        Assert.That(carry.VisibleItem, Does.Contain("SALICYLIC"));
        Assert.That(carryArt.enabled, Is.True);

        benzoic.Interact(null);
        salicylic.Refresh();
        carry.Refresh();
        Assert.That(trial.State.HeldStarterCandidate,
            Is.EqualTo(AspirinTrialStarter.BenzoicAcid));
        Assert.That(salicylicArt.enabled, Is.True);
        Assert.That(benzoicArt.enabled, Is.False);
        Assert.That(carry.VisibleItem, Does.Contain("BENZOIC"));
        Assert.That(carryLabel.text, Is.EqualTo(carry.VisibleItem));
        Assert.That(carryArt.enabled, Is.True);
        carry.enabled = false;
        // EditMode does not dispatch MonoBehaviour lifecycle callbacks here.
        // Refresh still must respect the disabled component state.
        carry.Refresh();
        Assert.That(carryArt.enabled, Is.False);
        Assert.That(carryLabel.enabled, Is.False);
        carry.enabled = true;
        carry.Refresh();
        Assert.That(carryArt.enabled, Is.True);
        Assert.That(carryLabel.enabled, Is.True);
    }

    [Test]
    public void RackPickupPreservesDispatchedBatchUntilAnotherSampleIsSent()
    {
        AspirinTrialStarterRackItem2D salicylic = Rack("Salicylic rack",
            AspirinTrialStarter.SalicylicAcid, out _, out _);
        AspirinTrialStarterRackItem2D phenol = Rack("Phenol rack",
            AspirinTrialStarter.Phenol, out _, out _);
        AspirinTrialControl2D dispatch = Control("Dispatch pad",
            AspirinTrialControlKind.DispatchHeldStarter);
        salicylic.Interact(null);
        dispatch.Interact(null);
        AspirinTrialStarterCarrier carrier = trial.State.CurrentStarterCarrier;
        phenol.Interact(null);
        Assert.That(trial.State.CurrentStarterCarrier, Is.SameAs(carrier));
        Assert.That(trial.State.Starter,
            Is.EqualTo(AspirinTrialStarter.SalicylicAcid));
        Assert.That(trial.State.HeldStarterCandidate,
            Is.EqualTo(AspirinTrialStarter.Phenol));
    }

    [Test]
    public void DispatchPadRequiresHeldSampleAndConsumesItIntoMatchingCarrier()
    {
        AspirinTrialControl2D dispatch = Control("Dispatch pad",
            AspirinTrialControlKind.DispatchHeldStarter);
        AspirinTrialStarterRackItem2D rack = Rack("Methyl salicylate rack",
            AspirinTrialStarter.MethylSalicylate, out SpriteRenderer rackArt,
            out _);
        AspirinTrialCarryVisual2D carry = Child("Held sample")
            .AddComponent<AspirinTrialCarryVisual2D>();
        carry.Configure(trial, Child("Player").transform, null, null);
        int dispatched = 0;
        trial.StarterDispatched += _ => dispatched++;

        Assert.That(dispatch.GetComponent<BoxCollider2D>().isTrigger, Is.True);
        Assert.That(dispatch.PromptText, Does.Contain("NEED SAMPLE"));
        dispatch.Interact(null);
        Assert.That(trial.State.CurrentStarterCarrier, Is.Null);
        Assert.That(dispatched, Is.Zero);

        rack.Interact(null);
        carry.Refresh();
        Assert.That(carry.VisibleItem, Does.Contain("METHYL SALICYLATE"));
        Assert.That(dispatch.PromptText, Does.Contain("E DISPATCH"));
        dispatch.Interact(null);
        rack.Refresh();
        carry.Refresh();
        Assert.That(trial.State.Starter,
            Is.EqualTo(AspirinTrialStarter.MethylSalicylate));
        Assert.That(trial.State.CurrentStarterCarrier.Starter,
            Is.EqualTo(AspirinTrialStarter.MethylSalicylate));
        Assert.That(trial.State.HeldStarterCandidate,
            Is.EqualTo(AspirinTrialStarter.None));
        Assert.That(carry.VisibleItem, Is.Empty);
        Assert.That(rackArt.enabled, Is.True);
        Assert.That(dispatched, Is.EqualTo(1));
    }

    [Test]
    public void RackFocusHighlightsTheReachableSample()
    {
        AspirinTrialStarterRackItem2D rack = Rack("Phenol rack",
            AspirinTrialStarter.Phenol, out SpriteRenderer art, out _);
        Color idle = art.color;

        rack.SetInteractionFocus(true);
        Assert.That(art.color.r, Is.GreaterThan(idle.r));
        Assert.That(art.color.g, Is.GreaterThan(idle.g));
        rack.SetInteractionFocus(false);
        Assert.That(art.color, Is.EqualTo(idle));
    }

    [Test]
    public void StarterIntakeWaitsForItsCurrentBeltDelivery()
    {
        AspirinTrialHandoffBelt2D belt = Child("Starter belt")
            .AddComponent<AspirinTrialHandoffBelt2D>();
        belt.Configure(trial, AspirinTrialHandoffBeltKind.StarterToPreparation,
            Child("Starter belt input").transform,
            Child("Starter belt output").transform, null, null, 0.1f);
        AspirinTrialPreparationBench2D intake = Child("Preparation intake")
            .AddComponent<AspirinTrialPreparationBench2D>();
        intake.Configure(trial, AspirinTrialPreparationAction.ReceiveStarter,
            null, null, belt);

        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        Assert.That(belt.IsInTransit, Is.True);
        intake.Interact(null);
        Assert.That(trial.State.ReceivedPreparationCarrier, Is.Null);

        typeof(AspirinTrialHandoffBelt2D).GetField("elapsed",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(belt, 0.1f);
        typeof(AspirinTrialHandoffBelt2D).GetMethod("Update",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(belt, null);
        intake.Interact(null);
        Assert.That(trial.State.ReceivedPreparationCarrier,
            Is.SameAs(trial.State.CurrentStarterCarrier));
        Assert.That(belt.HasArrived(trial.State.SelectionVersion), Is.False);
    }

    [Test]
    public void LoadedFlaskRemainsOnBeltUntilTheSynthesisIntakeReceivesIt()
    {
        Assert.That(trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid), Is.True);
        Assert.That(trial.ReceiveStarterAtPreparation(), Is.True);
        Assert.That(trial.TarePreparationBalance(), Is.True);
        Assert.That(trial.AdjustChargeMass(1f), Is.True);

        AspirinTrialHandoffBelt2D belt = Child("Prepared flask belt")
            .AddComponent<AspirinTrialHandoffBelt2D>();
        belt.Configure(trial, AspirinTrialHandoffBeltKind.PreparedChargeToSynthesis,
            Child("Belt input").transform, Child("Belt output").transform,
            null, null, 0.1f);
        AspirinTrialPreparationBench2D seal = Child("Flask loading control")
            .AddComponent<AspirinTrialPreparationBench2D>();
        seal.Configure(trial, AspirinTrialPreparationAction.SealAndDispatch,
            null, null, null, belt);
        AspirinTrialPreparationBench2D intake = Child("Synthesis intake")
            .AddComponent<AspirinTrialPreparationBench2D>();
        intake.Configure(trial, AspirinTrialPreparationAction.LoadSynthesis,
            null, null, null, belt);

        seal.Interact(null);
        Assert.That(trial.State.CurrentPreparedCharge, Is.Not.Null);
        Assert.That(trial.State.HeldPreparedCharge, Is.Null,
            "The flask must not appear in hand while it is travelling on the belt.");
        Assert.That(trial.State.LoadedSynthesisCharge, Is.Null);
        Assert.That(belt.IsInTransit, Is.True);
        intake.Interact(null);
        Assert.That(trial.State.LoadedSynthesisCharge, Is.Null);

        typeof(AspirinTrialHandoffBelt2D).GetField("elapsed",
            BindingFlags.Instance | BindingFlags.NonPublic).SetValue(belt, 0.1f);
        typeof(AspirinTrialHandoffBelt2D).GetMethod("Update",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(belt, null);
        Assert.That(belt.HasArrived(trial.State.PreparationVersion), Is.True);
        intake.Interact(null);
        Assert.That(trial.State.LoadedSynthesisCharge,
            Is.SameAs(trial.State.CurrentPreparedCharge));
        Assert.That(trial.State.HeldPreparedCharge, Is.Null);
        Assert.That(belt.HasArrived(trial.State.PreparationVersion), Is.False);
    }

    [Test]
    public void FirstPassJarPresentedToMentorCannotClearLevel()
    {
        AspirinTrialState state = trial.State;
        PrimeStarter(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TryAddWater(out _), Is.True);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        var story = Child("Narrative").AddComponent<AspirinTrialNarrative2D>();
        story.Configure(trial, null);

        Assert.That(story.Present().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingPolish));
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False,
            "First-pass crystals are not a checked final sample.");
    }

    [Test]
    public void PolishingWorldControlsKeepOneJarThroughWashDryAndQuality()
    {
        AspirinTrialState state = trial.State;
        PrimeStarter(state, AspirinTrialCatalyst.PhosphoricAcid);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        state.TryHoldReaction(state.CurrentReaction, out _);
        state.TryFeed(out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TryAddWater(out _);
        state.TrySend(out _);

        AspirinTrialControl2D feed = Control("Feed", AspirinTrialControlKind.PolishFeed);
        feed.Interact(null);
        Assert.That(state.FedPolishingJar, Is.Null);
        AspirinTrialSample2D firstPass = Child("First-pass shelf")
            .AddComponent<AspirinTrialSample2D>();
        TMP_Text firstLabel = Child("First-pass label").AddComponent<TextMeshPro>();
        firstPass.Configure(trial, false, firstLabel, null);
        firstPass.Interact(null);
        Assert.That(state.CurrentJar.FirstRinse, Is.EqualTo(AspirinTrialRinse.Cold),
            "Collecting a retained first-pass solid applies its initial cold rinse.");
        Assert.That(firstLabel.text, Does.Contain("IN HAND"));
        feed.Interact(null);
        Assert.That(state.FedPolishingJar, Is.SameAs(state.CurrentJar));
        firstPass.Refresh();
        Assert.That(firstLabel.text, Does.Contain("AT POLISHING"));

        SpriteRenderer art = Child("Solvent focus art").AddComponent<SpriteRenderer>();
        AspirinTrialWorkupStation2D solvent = Child("Warm solvent control")
            .AddComponent<AspirinTrialWorkupStation2D>();
        solvent.Configure(trial, AspirinTrialWorkupAction.DissolveModest,
            art, null, null);
        solvent.SetInteractionFocus(true);
        Assert.That(art.color.r, Is.EqualTo(1f).Within(0.01f));
        Assert.That(solvent.PromptText, Does.Contain("measured solvent"));
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.AddWarmEthanolPortion,
            out _), Is.True);
        Assert.That(state.EthanolPortions, Is.EqualTo(1));
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.AddWarmEthanolPortion,
            out _), Is.True);
        Assert.That(state.EthanolPortions, Is.EqualTo(2));
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        state.TickWorkupCooling(3f);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.CleanCrystals));

        AspirinTrialSample2D finishedShelf = Child("Polished shelf")
            .AddComponent<AspirinTrialSample2D>();
        TMP_Text finishedLabel = Child("Polished label").AddComponent<TextMeshPro>();
        finishedShelf.ConfigurePolished(trial, finishedLabel, null);
        Assert.That(finishedLabel.text, Does.Contain("WET SAMPLE"));
        Assert.That(state.TrySelectRinseWater(AspirinTrialRinse.Cold, out _), Is.True);
        Assert.That(state.HasFilledWashBottle, Is.True);
        Assert.That(state.TryApplySelectedRinse(out _), Is.True);
        Assert.That(state.HasFilledWashBottle, Is.False);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Dry, out _), Is.True);
        finishedShelf.Refresh();
        finishedShelf.Interact(null);
        Assert.That(finishedLabel.text, Does.Contain("IN HAND"));
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 6:"));
        AspirinTrialNarrative2D mentorReview =
            Child("Mentor review").AddComponent<AspirinTrialNarrative2D>();
        mentorReview.Configure(trial, null);
        Assert.That(state.CurrentQuality, Is.Null);
        Assert.That(mentorReview.Present().Accepted, Is.True);
        Assert.That(state.CurrentQuality.Supportive, Is.True);
        Assert.That(state.HeldPolishedSample, Is.Null,
            "Mentor keeps the accepted jar after checking it.");
    }

    [Test]
    public void FilteredWhileWarmShowsAnEmptyCollectorThatMentorCanInspect()
    {
        AspirinTrialState state = FirstPassLoadedAtPolish();
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.FilterWhileWarm);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.NoCrystals));

        AspirinTrialSample2D shelf = Child("Empty collector shelf")
            .AddComponent<AspirinTrialSample2D>();
        TMP_Text shelfLabel = Child("Empty collector label").AddComponent<TextMeshPro>();
        shelf.ConfigurePolished(trial, shelfLabel, null);
        Assert.That(shelfLabel.text, Does.Contain("EMPTY COLLECTOR"));
        Assert.That(shelf.PromptText, Does.Contain("empty collector"));
        shelf.Interact(null);
        Assert.That(state.HeldPolishedSample, Is.SameAs(state.CurrentPolishedSample));
        Assert.That(shelfLabel.text, Does.Contain("IN HAND"));

        AspirinTrialCarryVisual2D carry = Child("Empty collector carry")
            .AddComponent<AspirinTrialCarryVisual2D>();
        carry.Configure(trial, Child("Player").transform, null, null);
        Assert.That(carry.VisibleItem, Is.EqualTo("EMPTY COLLECTOR"));
        Assert.That(state.TryDry(out _), Is.False);
        Assert.That(state.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.WrongPolish));
    }

    [Test]
    public void CarriedUndriedCrystalsAreLabeledWet()
    {
        AspirinTrialState state = FirstPassLoadedAtPolish();
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        AspirinTrialCarryVisual2D carry = Child("Wet carry")
            .AddComponent<AspirinTrialCarryVisual2D>();
        carry.Configure(trial, Child("Player").transform, null, null);
        Assert.That(carry.VisibleItem, Is.EqualTo("WET SAMPLE"));
    }

    [Test]
    public void PourUpdatesFlaskFillOnlyAfterMeasuredLiquidEnters()
    {
        AspirinTrialState state = trial.State;
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        PrimePreparationAfterDispatch(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        AspirinTrialDosingStand2D pour = Child("Pour visual")
            .AddComponent<AspirinTrialDosingStand2D>();
        SpriteRenderer fill = Child("Flask fill").AddComponent<SpriteRenderer>();
        SpriteRenderer beat = Child("Pour beat").AddComponent<SpriteRenderer>();
        pour.Configure(trial, AspirinTrialDosingAction.PourPartner, null, null);
        pour.BindPourVisual(fill, beat);
        Assert.That(fill.enabled, Is.False);
        pour.BindPourVisual(fill, beat); // scene refresh on an already empty flask
        Assert.That(state.TryMeasurePartnerVolume(2f, out _), Is.True);
        pour.SetInteractionFocus(false);
        Assert.That(fill.enabled, Is.False);
        Assert.That(state.TryPourPartner(out _), Is.True);
        pour.SetInteractionFocus(false);
        Assert.That(state.MeasuredPartnerVolumeMl, Is.Zero);
        Assert.That(state.PouredPartnerVolumeMl, Is.EqualTo(2f));
        Assert.That(fill.enabled, Is.True);
        Assert.That(fill.transform.localScale.y, Is.EqualTo(0.5f).Within(0.01f));
    }

    [Test]
    public void ObjectiveAdvancesOnlyWhenEachStationFinishesAndReturnsOnInvalidation()
    {
        AspirinTrialState state = trial.State;
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 1:"));

        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 2:"));
        PrimePreparationAfterDispatch(state);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.TryMeasurePartnerVolume(2f, out _);
        state.TryPourPartner(out _);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));

        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        for (int i = 0; i < 5; i++) state.TryAddCatalystDrop(out _);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));
        Assert.That(state.TryRun(out _), Is.True);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 3:"));
        FinishControlledWarm(state);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 4:"));

        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(state.TryFeed(out _), Is.True);
        Assert.That(state.TryAddWater(out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 4:"));
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 4:"),
            "The crude jar still needs its first rinse and pickup.");

        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        state.TryHoldResult(state.CurrentJar, out _);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 5:"));
        state.TryFeedPolishing(out _);
        state.TryWorkup(AspirinTrialWorkupAction.DissolveModest, out _);
        state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _);
        state.TickWorkupCooling(3f);
        state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _);
        state.TryWorkup(AspirinTrialWorkupAction.Filter, out _);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 5:"));
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _);
        state.TryWorkup(AspirinTrialWorkupAction.Dry, out _);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 6:"));

        state.SetOutlet(AspirinTrialOutlet.Filtrate);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 4:"));
        state.SetStarter(AspirinTrialStarter.None);
        Assert.That(trial.GetObjectiveOnEntry(), Does.StartWith("Station 1:"));
    }

    [Test]
    public void IntermediateChoicesDoNotEmitAnotherObjectiveUpdate()
    {
        JournalManager journal = Child("Journal").AddComponent<JournalManager>();
        typeof(JournalManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(journal, null);
        journal.SetObjective(trial.GetObjectiveOnEntry());
        int updates = 0;
        journal.OnObjectiveUpdated += _ => updates++;

        trial.DispatchStarter(AspirinTrialStarter.SalicylicAcid);
        Assert.That(updates, Is.EqualTo(1), "Dispatching the carrier starts Station 2.");
        trial.ReceiveStarterAtPreparation();
        trial.TarePreparationBalance();
        trial.AdjustChargeMass(1f);
        Assert.That(updates, Is.EqualTo(1), "Weighing has not loaded the flask yet.");
        trial.SealPreparedCharge();
        Assert.That(updates, Is.EqualTo(2), "A prepared flask starts Station 3.");
        trial.HoldPreparedCharge();
        trial.LoadSynthesis();
        trial.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        trial.MeasurePartnerVolume(2f);
        trial.PourPartner();
        Assert.That(updates, Is.EqualTo(2));
        trial.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        for (int i = 0; i < 5; i++) trial.AddCatalystDrop();
        trial.State.SetBathPlaced(true);
        trial.State.SetVesselPlaced(true);
        trial.SetHeater(true);
        Assert.That(updates, Is.EqualTo(2), "Synthesis choices should not repeat its objective.");
        Assert.That(trial.Run(), Is.True);
        Assert.That(updates, Is.EqualTo(2), "RUN starts warming without producing a vial.");
        trial.State.TickWarm(6f);
        Assert.That(trial.LiftVessel(), Is.True);
        Assert.That(updates, Is.EqualTo(3), "Producing a vial starts Station 4.");
    }

    [Test]
    public void RunEmitsNoVialUntilVesselLiftControlFinishesWarmth()
    {
        AspirinTrialState state = trial.State;
        PrimeStarter(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        int produced = 0;
        trial.ReactionProduced += _ => produced++;

        Assert.That(trial.Run(), Is.True);
        Assert.That(produced, Is.Zero);
        Assert.That(state.CurrentReaction, Is.Null);
        state.TickWarm(6f);
        Control("Vessel lift", AspirinTrialControlKind.LiftVessel).Interact(null);
        Assert.That(produced, Is.EqualTo(1));
        Assert.That(state.CurrentReaction.Exposure,
            Is.EqualTo(ModeledWarmExposure.Controlled));
    }

    [Test]
    public void LockedProcessViewPausesWarmBathUntilPlayerCanMoveAgain()
    {
        AspirinTrialState state = trial.State;
        PrimeStarter(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(trial.Run(), Is.True);

        PlayerController player = Child("Locked player").AddComponent<PlayerController>();
        typeof(AspirinTrialController2D).GetField("warmPlayer",
            BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(trial, player);
        MethodInfo advance = typeof(AspirinTrialController2D).GetMethod(
            "AdvanceWarm", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(advance, Is.Not.Null);
        player.SetMovementLocked(trial, true);
        advance.Invoke(trial, new object[] { 8f });
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Warming));
        Assert.That(state.CurrentReaction, Is.Null);

        player.SetMovementLocked(trial, false);
        advance.Invoke(trial, new object[] { 8f });
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
        Assert.That(state.CurrentReaction, Is.Null);
    }

    [Test]
    public void OpenPlayerMonologuePausesWarmBathUntilItCloses()
    {
        AspirinTrialState state = trial.State;
        PrimeStarter(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(trial.Run(), Is.True);

        GameObject dialogueObject = Child("Open player monologue");
        dialogueObject.SetActive(false);
        DialogueBoxUI dialogue = dialogueObject.AddComponent<DialogueBoxUI>();
        DialogueBoxUI previous = DialogueBoxUI.Instance;
        PropertyInfo instance = typeof(DialogueBoxUI).GetProperty("Instance",
            BindingFlags.Static | BindingFlags.Public);
        MethodInfo setOpen = typeof(DialogueBoxUI).GetProperty("IsOpen")
            .GetSetMethod(true);
        MethodInfo advance = typeof(AspirinTrialController2D).GetMethod(
            "AdvanceWarm", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(advance, Is.Not.Null);
        try
        {
            // The isolated EditMode fixture has no enabled dialogue UI. The
            // warm controller deliberately reads the registered singleton.
            instance.SetValue(null, dialogue);
            setOpen.Invoke(dialogue, new object[] { true });
            Assert.That(DialogueBoxUI.Instance, Is.SameAs(dialogue));
            advance.Invoke(trial, new object[] { 8f });
            Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Warming));
            Assert.That(state.CurrentReaction, Is.Null);

            setOpen.Invoke(dialogue, new object[] { false });
            advance.Invoke(trial, new object[] { 8f });
            Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
        }
        finally { instance.SetValue(null, previous); }
    }

    private static void PrimeStarter(AspirinTrialState state,
        AspirinTrialCatalyst catalyst = AspirinTrialCatalyst.SulfuricAcid)
    {
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        PrimePreparationAfterDispatch(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.TryMeasurePartnerVolume(2f, out _);
        state.TryPourPartner(out _);
        state.SetCatalyst(catalyst);
        for (int i = 0; i < 5; i++) state.TryAddCatalystDrop(out _);
    }

    private static void PrimePreparationAfterDispatch(AspirinTrialState state)
    {
        state.TryReceiveStarterAtPreparation(out _);
        state.TryTarePreparationBalance(out _);
        state.TryAdjustChargeMass(1f, out _);
        state.TrySealPreparedCharge(out _);
        state.TryHoldPreparedCharge(out _);
        state.TryLoadSynthesis(out _);
    }

    private AspirinTrialState FirstPassLoadedAtPolish()
    {
        AspirinTrialState state = trial.State;
        PrimeStarter(state);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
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
        return state;
    }

    private static void FinishControlledWarm(AspirinTrialState state)
    {
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out string reason), Is.True, reason);
    }

    private static void AdvanceHold(object target, string methodName,
        float seconds, bool held)
    {
        MethodInfo method = target.GetType().GetMethod(methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, methodName + " must provide deterministic hold advancement");
        method.Invoke(target, new object[] { seconds, held });
    }

    private AspirinTrialStarterRackItem2D Rack(string name,
        AspirinTrialStarter starter, out SpriteRenderer art, out TMP_Text label)
    {
        art = Child(name + " art").AddComponent<SpriteRenderer>();
        label = Child(name + " label").AddComponent<TextMeshPro>();
        AspirinTrialStarterRackItem2D script = Child(name)
            .AddComponent<AspirinTrialStarterRackItem2D>();
        script.Configure(trial, starter, "Inspection structure", art, label);
        return script;
    }
    private AspirinTrialControl2D Control(string name,
        AspirinTrialControlKind kind)
    {
        AspirinTrialControl2D control = Child(name)
            .AddComponent<AspirinTrialControl2D>();
        control.Configure(trial, null, kind, null, null);
        return control;
    }
    private GameObject Child(string name)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform);
        return item;
    }
}
