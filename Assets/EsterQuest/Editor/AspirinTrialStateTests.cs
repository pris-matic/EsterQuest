using NUnit.Framework;
using System.Reflection;

public sealed class AspirinTrialStateTests
{
    [Test]
    public void ReactionRunRequiresPhysicallyInstalledBathBeforeHeating()
    {
        AspirinTrialState state = ReadyReaction(assemble: false);

        Assert.That(state.TryRun(out string reason), Is.False);
        Assert.That(reason, Does.Contain("bath").IgnoreCase);
    }

    [Test]
    public void VesselCannotInstallBeforeBathAndRunNamesVesselAfterBath()
    {
        AspirinTrialState state = ReadyReaction(assemble: false);
        state.SetVesselPlaced(true);
        Assert.That(state.VesselPlaced, Is.False);
        state.SetBathPlaced(true);
        Assert.That(state.TryRun(out string reason), Is.False);
        Assert.That(reason, Does.Contain("vessel").IgnoreCase);
        state.SetVesselPlaced(true);
        Assert.That(state.TryRun(out reason), Is.True, reason);
    }

    [Test]
    public void ResetRigClearsInstalledApparatus()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.BathPlaced, Is.True);
        Assert.That(state.VesselPlaced, Is.True);
        state.ResetRig();
        Assert.That(state.BathPlaced, Is.False);
        Assert.That(state.VesselPlaced, Is.False);
    }

    [Test]
    public void FilterRouteCannotProduceCrudeJarWithoutPreparingFirstFilter()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _, prepareFilter: false), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);

        Assert.That(state.TrySend(out string reason), Is.False);
        Assert.That(reason, Does.Contain("filter").IgnoreCase);
        Assert.That(state.CurrentJar, Is.Null);
    }

    [Test]
    public void MatchingPaperStillNeedsVacuumAndThenRetainsCrudeSolid()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _, prepareFilter: false), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        Assert.That(state.TrySend(out string reason), Is.False);
        Assert.That(reason, Does.Contain("vacuum").IgnoreCase);
        state.SetVacuumConnected(true);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.HasRetainedCrystals, Is.True);
    }

    [Test]
    public void UndersizedPaperProducesDiagnosticCollectorAndSpecificReview()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _, prepareFilter: false), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.SetFilterPaper(AspirinTrialFilterPaper.Undersized);
        state.SetVacuumConnected(true);
        Assert.That(state.TrySend(out string reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.FilterGapLoss));
        Assert.That(state.CurrentJar.HasRetainedCrystals, Is.False);
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.False,
            "The no-solid collector must not enter Station 5.");
        Assert.That(state.Review().MistakeKey, Is.EqualTo("room6:filter_paper"));
    }

    [Test]
    public void DistillationBypassesFirstFilterSetup()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _, prepareFilter: false), Is.True);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out string reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome,
            Is.EqualTo(AspirinTrialJarOutcome.DistillationNoCrystals));
    }

    [Test]
    public void RouteResetClearsOldFilterSetup()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _, prepareFilter: false), Is.True);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        state.ResetRoute();
        Assert.That(state.FilterPaper, Is.EqualTo(AspirinTrialFilterPaper.Unset));
        Assert.That(state.VacuumConnected, Is.False);
    }

    [Test]
    public void StartingReactionClearsPreselectedPaperAndHose()
    {
        AspirinTrialState state = ReadyReaction();
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);

        Assert.That(state.TryRun(out string reason), Is.True, reason);

        Assert.That(state.FilterPaper, Is.EqualTo(AspirinTrialFilterPaper.Unset));
        Assert.That(state.VacuumConnected, Is.False);
    }

    [Test]
    public void SelectingCatalystSourceCannotDoseUntilDropperIsCharged()
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        PrimePreparation(state);
        Assert.That(state.TrySetCatalyst(AspirinTrialCatalyst.PhosphoricAcid,
            out _), Is.True);
        Assert.That(state.TryAddCatalystDrop(out _), Is.False,
            "Choosing the bottle must not silently fill the dropper.");
        Assert.That(state.CatalystDropCount, Is.Zero);
        Assert.That(state.TryChargeCatalystDropper(out _), Is.True);
        Assert.That(state.TryAddCatalystDrop(out _), Is.True);
        Assert.That(state.CatalystDropCount, Is.EqualTo(1));
    }

    [Test]
    public void SwitchingSourceAfterDoseRequiresRigReset()
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        PrimePreparation(state);
        state.TrySetCatalyst(AspirinTrialCatalyst.PhosphoricAcid, out _);
        state.TryChargeCatalystDropper(out _);
        state.TryAddCatalystDrop(out _);
        Assert.That(state.TrySetCatalyst(AspirinTrialCatalyst.Water,
            out string reason), Is.False);
        Assert.That(reason, Does.Contain("Reset"));
        Assert.That(state.Catalyst, Is.EqualTo(AspirinTrialCatalyst.PhosphoricAcid));
        Assert.That(state.ChargedCatalyst, Is.EqualTo(AspirinTrialCatalyst.PhosphoricAcid));
        Assert.That(state.CatalystDropCount, Is.EqualTo(1));
        state.ResetRig();
        Assert.That(state.ChargedCatalyst, Is.EqualTo(AspirinTrialCatalyst.None));
        Assert.That(state.TrySetCatalyst(AspirinTrialCatalyst.Water,
            out _), Is.True);
    }

    [Test]
    public void FiveVisibleDropsAreTheMaximumForOneTrial()
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        PrimePreparation(state);
        state.TrySetCatalyst(AspirinTrialCatalyst.PhosphoricAcid, out _);
        state.TryChargeCatalystDropper(out _);
        for (int i = 0; i < 5; i++)
            Assert.That(state.TryAddCatalystDrop(out _), Is.True);
        Assert.That(state.TryAddCatalystDrop(out _), Is.False);
        Assert.That(state.CatalystDropCount, Is.EqualTo(5));
    }
    [Test]
    public void RackPickSwapAndReturnKeepOneCandidateWithoutDispatching()
    {
        var state = new AspirinTrialState();
        Assert.That(state.TryPickStarterCandidate(AspirinTrialStarter.BenzoicAcid, out _), Is.True);
        Assert.That(state.HeldStarterCandidate, Is.EqualTo(AspirinTrialStarter.BenzoicAcid));
        Assert.That(state.TryPickStarterCandidate(AspirinTrialStarter.Phenol, out _), Is.True);
        Assert.That(state.HeldStarterCandidate, Is.EqualTo(AspirinTrialStarter.Phenol));
        Assert.That(state.CurrentStarterCarrier, Is.Null);
        Assert.That(state.TryReturnStarterCandidate(out _), Is.True);
        Assert.That(state.HeldStarterCandidate, Is.EqualTo(AspirinTrialStarter.None));
        Assert.That(System.Enum.GetValues(typeof(AspirinTrialStarter)).Length, Is.EqualTo(5));
    }

    [Test]
    public void RackPickParksHeldCurrentArtifactAndOnlyDispatchExpiresIt()
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        AspirinTrialStarterCarrier old = state.CurrentStarterCarrier;
        state.TryHoldStarterCarrier(old, out _);
        Assert.That(state.TryPickStarterCandidate(AspirinTrialStarter.Phenol, out _), Is.True);
        Assert.That(state.HeldStarterCarrier, Is.Null);
        Assert.That(state.CurrentStarterCarrier, Is.SameAs(old));
        Assert.That(state.TryReturnStarterCandidate(out _), Is.True);
        Assert.That(state.TryHoldStarterCarrier(old, out _), Is.True);
        state.TryPickStarterCandidate(AspirinTrialStarter.BenzoicAcid, out _);
        Assert.That(state.TryDispatchHeldStarter(out _), Is.True);
        Assert.That(state.CurrentStarterCarrier, Is.Not.SameAs(old));
        Assert.That(state.TryHoldStarterCarrier(old, out _), Is.False);
    }

    [Test]
    public void InspectingAnotherRackSampleParksCurrentJarWithoutInvalidatingBatch()
    {
        AspirinTrialState state = CompletedTrial();
        AspirinTrialJar jar = state.CurrentJar;
        AspirinTrialReaction vial = state.CurrentReaction;
        state.TryHoldResult(jar, out _);
        Assert.That(state.TryPickStarterCandidate(AspirinTrialStarter.Phenol, out _), Is.True);
        Assert.That(state.HeldResult, Is.Null);
        Assert.That(state.CurrentJar, Is.SameAs(jar));
        Assert.That(state.CurrentReaction, Is.SameAs(vial));
        Assert.That(state.TryReturnStarterCandidate(out _), Is.True);
        Assert.That(state.TryHoldResult(jar, out _), Is.True);
        state.TryPickStarterCandidate(AspirinTrialStarter.BenzoicAcid, out _);
        state.TryDispatchHeldStarter(out _);
        Assert.That(state.CurrentJar, Is.Null);
        Assert.That(state.CurrentReaction, Is.Null);
    }

    [TestCase(AspirinTrialStarter.Phenol)]
    [TestCase(AspirinTrialStarter.MethylSalicylate)]
    [TestCase(AspirinTrialStarter.BenzoicAcid)]
    [TestCase(AspirinTrialStarter.SalicylicAcid)]
    public void PreparedChargeRetainsTheActuallyDispatchedStarter(AspirinTrialStarter starter)
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(starter, out _);
        Assert.That(state.TryReceiveStarterAtPreparation(out _), Is.True);
        Assert.That(state.TryTarePreparationBalance(out _), Is.True);
        Assert.That(state.TryAdjustChargeMass(1f, out _), Is.True);
        Assert.That(state.TrySealPreparedCharge(out _), Is.True);
        Assert.That(state.CurrentPreparedCharge.SourceCarrier,
            Is.SameAs(state.CurrentStarterCarrier));
        Assert.That(state.CurrentPreparedCharge.SourceCarrier.Starter, Is.EqualTo(starter));
    }

    [Test]
    public void AChosenStarterNeedsDispatchBeforePreparationCanBegin()
    {
        var state = new AspirinTrialState();
        state.SetStarter(AspirinTrialStarter.SalicylicAcid);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);

        Assert.That(state.ActiveStation, Is.EqualTo(1),
            "Choosing a starter and partner alone must not skip the movement handoff.");
    }

    [Test]
    public void ReactionCannotRunBeforeTheStarterHasBeenWeighedAndLoaded()
    {
        var state = new AspirinTrialState();
        state.SetStarter(AspirinTrialStarter.SalicylicAcid);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetHeaterDocked(true);

        Assert.That(state.TryRun(out _), Is.False);
        Assert.That(state.CurrentReaction, Is.Null);
    }

    [Test]
    public void DispatchedCarrierKeepsTheSelectedIdentityAndOldCarrierExpires()
    {
        var state = new AspirinTrialState();
        MethodInfo dispatch = typeof(AspirinTrialState).GetMethod("TryDispatchStarter");
        Assert.That(dispatch, Is.Not.Null, "A pushed starter must create a carrier.");
        object[] firstArgs = { AspirinTrialStarter.BenzoicAcid, null };
        Assert.That(dispatch.Invoke(state, firstArgs), Is.EqualTo(true));
        PropertyInfo current = typeof(AspirinTrialState).GetProperty("CurrentStarterCarrier");
        Assert.That(current, Is.Not.Null);
        object oldCarrier = current.GetValue(state);
        Assert.That(oldCarrier.GetType().GetProperty("Starter")?.GetValue(oldCarrier),
            Is.EqualTo(AspirinTrialStarter.BenzoicAcid));

        object[] secondArgs = { AspirinTrialStarter.SalicylicAcid, null };
        Assert.That(dispatch.Invoke(state, secondArgs), Is.EqualTo(true));
        Assert.That(current.GetValue(state), Is.Not.SameAs(oldCarrier));
        MethodInfo hold = typeof(AspirinTrialState).GetMethod("TryHoldStarterCarrier");
        Assert.That(hold, Is.Not.Null);
        object[] holdArgs = { oldCarrier, null };
        Assert.That(hold.Invoke(state, holdArgs), Is.EqualTo(false));
    }

    [Test]
    public void ActiveStationTracksCompletedMilestonesAndEarliestInvalidatedStep()
    {
        var state = new AspirinTrialState();
        Assert.That(state.ActiveStation, Is.EqualTo(1));
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        Assert.That(state.ActiveStation, Is.EqualTo(2));
        PrimePreparation(state);
        Assert.That(state.ActiveStation, Is.EqualTo(3));
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.TryMeasurePartnerVolume(2f, out _);
        state.TryPourPartner(out _);
        for (int i = 0; i < 5; i++) state.TryAddCatalystDrop(out _);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        state.TryRun(out _);
        FinishControlledWarm(state);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        state.TryHoldReaction(state.CurrentReaction, out _);
        FeedWithWater(state, out _);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TrySend(out _);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        state.SetStarter(AspirinTrialStarter.None);
        Assert.That(state.ActiveStation, Is.EqualTo(1));
    }

    [Test]
    public void StationFourKeepsObjectiveUntilRetainedJarIsCollected()
    {
        AspirinTrialState state = CompletedTrial();
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        Assert.That(state.ObjectivePhase, Is.EqualTo(AspirinTrialPhase.ConfigureRoute));
        Assert.That(state.CurrentJar.FirstRinse, Is.EqualTo(AspirinTrialRinse.Cold));
        Assert.That(state.TryHoldResult(state.CurrentJar, out string reason), Is.True, reason);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.ObjectivePhase, Is.EqualTo(AspirinTrialPhase.Polish));
    }

    [Test]
    public void CollectingRetainedCrystalsAppliesOneColdFirstRinse()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        AspirinTrialJar beforeCollection = state.CurrentJar;
        Assert.That(beforeCollection.FirstRinse, Is.EqualTo(AspirinTrialRinse.Unset));
        Assert.That(state.TryHoldResult(beforeCollection, out _), Is.True);
        AspirinTrialJar collected = state.CurrentJar;
        Assert.That(collected.FirstRinse, Is.EqualTo(AspirinTrialRinse.Cold));
        Assert.That(collected.SourceReaction, Is.SameAs(beforeCollection.SourceReaction));
        Assert.That(state.TryHoldResult(collected, out _), Is.True);
        Assert.That(state.CurrentJar, Is.SameAs(collected));
    }

    [Test]
    public void WarmingLocksTheMeasuredLiquidPortion()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryMeasurePartnerVolume(0.5f, out _), Is.True);
        Assert.That(state.TryRun(out string reason), Is.True, reason);
        float poured = state.PouredPartnerVolumeMl;
        Assert.That(state.TryPourPartner(out reason), Is.False);
        Assert.That(reason, Does.Contain("warming").IgnoreCase);
        Assert.That(state.TryMeasurePartnerVolume(0.1f, out reason), Is.False);
        Assert.That(state.PouredPartnerVolumeMl, Is.EqualTo(poured));
    }

    [Test]
    public void RunNamesTheFirstMissingConditionWithoutCreatingAVial()
    {
        var state = new AspirinTrialState();

        Assert.That(state.TryRun(out string reason), Is.False);
        Assert.That(reason, Does.Contain("starter"));
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("Weigh"));
        PrimePreparation(state);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("partner"));
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("pour"));
        state.TryMeasurePartnerVolume(2f, out _);
        state.TryPourPartner(out _);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("bath").IgnoreCase);
        state.SetBathPlaced(true);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("vessel").IgnoreCase);
        state.SetVesselPlaced(true);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("heater").IgnoreCase);
        Assert.That(state.CurrentReaction, Is.Null);
        Assert.That(state.RunVersion, Is.Zero);
    }

    [TestCase(AspirinTrialCatalyst.SulfuricAcid)]
    [TestCase(AspirinTrialCatalyst.PhosphoricAcid)]
    public void SuitableCatalystAndControlledWarmingProduceCrudeAspirinAndEthanoicAcid(
        AspirinTrialCatalyst catalyst)
    {
        var state = ReadyReaction(catalyst);

        Assert.That(state.TryRun(out string reason), Is.True, reason);
        FinishControlledWarm(state);
        AspirinTrialReaction vial = state.CurrentReaction;
        Assert.That(vial, Is.Not.Null);
        Assert.That(vial.Starter, Is.EqualTo(AspirinTrialStarter.SalicylicAcid));
        Assert.That(vial.Partner, Is.EqualTo(AspirinTrialPartner.EthanoicAnhydride));
        Assert.That(vial.Catalyst, Is.EqualTo(catalyst));
        Assert.That(vial.HeaterDocked, Is.True);
        Assert.That(vial.Outcome, Is.EqualTo(AspirinTrialReactionOutcome.CrudeAspirin));
        Assert.That(vial.CoProduct, Is.EqualTo(AspirinTrialCoProduct.EthanoicAcid));
        Assert.That(vial.ContainsAspirin, Is.True);
        Assert.That(vial.Observation.ToLowerInvariant(), Does.Contain("crude"));
        Assert.That(vial.InputVersion, Is.EqualTo(state.InputVersion));
        Assert.That(vial.RunVersion, Is.EqualTo(state.RunVersion));
    }

    [TestCase(AspirinTrialStarter.BenzoicAcid, AspirinTrialPartner.EthanoicAnhydride,
        AspirinTrialCatalyst.SulfuricAcid, "room6:starter_benzoic")]
    [TestCase(AspirinTrialStarter.MethylSalicylate, AspirinTrialPartner.EthanoicAnhydride,
        AspirinTrialCatalyst.SulfuricAcid, "room6:starter_methyl_salicylate")]
    [TestCase(AspirinTrialStarter.Phenol, AspirinTrialPartner.EthanoicAnhydride,
        AspirinTrialCatalyst.SulfuricAcid, "room6:starter_phenol")]
    [TestCase(AspirinTrialStarter.SalicylicAcid, AspirinTrialPartner.EthanoicAcid,
        AspirinTrialCatalyst.SulfuricAcid, "room6:partner")]
    [TestCase(AspirinTrialStarter.SalicylicAcid, AspirinTrialPartner.Ethanol,
        AspirinTrialCatalyst.SulfuricAcid, "room6:partner")]
    [TestCase(AspirinTrialStarter.SalicylicAcid, AspirinTrialPartner.EthanoicAnhydride,
        AspirinTrialCatalyst.Water, "room6:condition")]
    public void CompleteWrongSetupStillMakesAnInspectableNonTargetVial(
        AspirinTrialStarter starter, AspirinTrialPartner partner,
        AspirinTrialCatalyst catalyst, string mistakeKey)
    {
        var state = ReadyReaction(catalyst, starter, partner);

        Assert.That(state.TryRun(out string reason), Is.True, reason);
        FinishControlledWarm(state);
        AspirinTrialReaction vial = state.CurrentReaction;
        Assert.That(vial, Is.Not.Null);
        Assert.That(vial.Starter, Is.EqualTo(starter));
        Assert.That(vial.Partner, Is.EqualTo(partner));
        Assert.That(vial.Outcome, Is.EqualTo(AspirinTrialReactionOutcome.NonTarget));
        Assert.That(vial.ContainsAspirin, Is.False);
        Assert.That(vial.CoProduct, Is.EqualTo(AspirinTrialCoProduct.None));
        Assert.That(vial.MistakeKey, Is.EqualTo(mistakeKey));
        Assert.That(vial.Observation, Is.Not.Empty);
    }

    [Test]
    public void FixedAqueousStepAndCoolFilterSolidRouteIsolatesAspirinCrystals()
    {
        var state = ReadyReaction();
        Assert.That(state.TryRun(out string reason), Is.True, reason);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(FeedWithWater(state, out reason), Is.True, reason);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);

        Assert.That(state.TrySend(out reason), Is.True, reason);
        AspirinTrialJar jar = state.CurrentJar;
        Assert.That(jar, Is.Not.Null);
        Assert.That(jar.SourceReaction, Is.SameAs(state.CurrentReaction));
        Assert.That(jar.AqueousStepApplied, Is.True);
        Assert.That(jar.Cooling, Is.EqualTo(AspirinTrialCooling.Cool));
        Assert.That(jar.Separation, Is.EqualTo(AspirinTrialSeparation.FilterAfterCooling));
        Assert.That(jar.Outlet, Is.EqualTo(AspirinTrialOutlet.RetainedSolid));
        Assert.That(jar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.IsolatedAspirinCrystals));
        Assert.That(jar.IsolatedAspirinCrystals, Is.True);
        Assert.That(jar.ContainsIdentifiedAspirin, Is.True);
        Assert.That(jar.Observation.ToLowerInvariant(), Does.Contain("crystal"));
    }

    [Test]
    public void CorrectRouteNeverTurnsAWrongReactionIntoAspirin()
    {
        var state = ReadyReaction(starter: AspirinTrialStarter.BenzoicAcid);
        Assert.That(state.TryRun(out string reason), Is.True, reason);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(FeedWithWater(state, out reason), Is.True, reason);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.RetainedNonTargetSolid));
        Assert.That(state.CurrentJar.ContainsIdentifiedAspirin, Is.False);
        Assert.That(state.TryHoldResult(state.CurrentJar, out reason), Is.True, reason);
        Assert.That(state.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.WrongReaction));
    }

    [Test]
    public void MovingDockedStarterInvalidatesBothCurrentAndHeldResults()
    {
        var state = CompletedTrial();
        AspirinTrialReaction oldVial = state.CurrentReaction;
        AspirinTrialJar oldJar = state.CurrentJar;
        Assert.That(state.TryHoldResult(oldJar, out string reason), Is.True, reason);
        state.TryDispatchStarter(AspirinTrialStarter.BenzoicAcid, out _);
        Assert.That(state.CurrentReaction, Is.Null);
        Assert.That(state.FedReaction, Is.Null);
        Assert.That(state.CurrentJar, Is.Null);
        Assert.That(state.HeldResult, Is.Null);
        Assert.That(state.TryHoldReaction(oldVial, out reason), Is.False);
        Assert.That(state.TryHoldResult(oldJar, out reason), Is.False);
        Assert.That(state.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingSample));
    }

    [Test]
    public void ChangingRouteOnlyInvalidatesItsResultJar()
    {
        var state = CompletedTrial();
        AspirinTrialReaction vial = state.CurrentReaction;
        AspirinTrialJar oldJar = state.CurrentJar;
        state.SetOutlet(AspirinTrialOutlet.Filtrate);
        Assert.That(state.CurrentReaction, Is.SameAs(vial));
        Assert.That(state.FedReaction, Is.SameAs(vial));
        Assert.That(state.CurrentJar, Is.Null);
        Assert.That(state.TryHoldResult(oldJar, out string reason), Is.False);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.AspirinInFiltrate));
    }

    [Test]
    public void DistillationRunsButLeavesAspirinOutOfCrystalCollector()
    {
        var state = ReadyReaction();
        Assert.That(state.TryRun(out string reason), Is.True, reason);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(FeedWithWater(state, out reason), Is.True, reason);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.DistillationNoCrystals));
        Assert.That(state.CurrentJar.ResidueContainsAspirin, Is.True);
        Assert.That(state.CurrentJar.IsolatedAspirinCrystals, Is.False);
    }

    [Test]
    public void WrongSeparationProducesAResultWithoutClaimingCrystalsReachedTheShelf()
    {
        var state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out _), Is.True);
        Assert.That(FeedWithWater(state, out _), Is.True);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out string notice), Is.True);
        Assert.That(state.CurrentJar.IsolatedAspirinCrystals, Is.False);
        Assert.That(notice, Does.Contain("result jar").IgnoreCase);
        Assert.That(notice, Does.Not.Contain("crystals reached").IgnoreCase);
    }

    [Test]
    public void ReviewRequiresPolishedCheckedSample()
    {
        var state = CompletedTrial();
        Assert.That(state.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingSample));
        Assert.That(state.TryHoldResult(state.CurrentJar, out string reason), Is.True, reason);
        Assert.That(state.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingPolish));
        Assert.That(state.TryFeedPolishing(out reason), Is.True, reason);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out reason), Is.True, reason);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out reason), Is.True, reason);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out reason), Is.True, reason);
        Assert.That(state.TryDry(out reason), Is.True, reason);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out reason),
            Is.True, reason);
        Assert.That(state.TryInspectQuality(out reason), Is.True, reason);
        Assert.That(state.HeldPolishedSample, Is.SameAs(state.CurrentPolishedSample));
        Assert.That(state.Review().Accepted, Is.True);
    }

    [Test]
    public void ResettingTheWeighedChargeKeepsStarterButInvalidatesLaterArtifacts()
    {
        AspirinTrialState state = CompletedTrial();
        AspirinTrialStarterCarrier carrier = state.CurrentStarterCarrier;
        AspirinTrialReaction reaction = state.CurrentReaction;
        AspirinTrialJar jar = state.CurrentJar;
        Assert.That(reaction.SourceCarrier, Is.SameAs(carrier));
        Assert.That(jar.SourceReaction, Is.SameAs(reaction));
        Assert.That(state.TryResetPreparation(out string reason), Is.True, reason);
        Assert.That(state.CurrentStarterCarrier, Is.SameAs(carrier));
        Assert.That(state.CurrentPreparedCharge, Is.Null);
        Assert.That(state.ActiveStation, Is.EqualTo(2));
        Assert.That(state.CurrentReaction, Is.Null);
        Assert.That(state.CurrentJar, Is.Null);
        Assert.That(state.TryTarePreparationBalance(out reason), Is.True, reason);
        Assert.That(state.TryAdjustChargeMass(1f, out reason), Is.True, reason);
        Assert.That(state.TrySealPreparedCharge(out reason), Is.True, reason);
        Assert.That(state.CurrentPreparedCharge.SourceCarrier, Is.SameAs(carrier));
    }

    [Test]
    public void FullCurrentBatchAdvancesToQualityThenRollsBackAtItsFirstInvalidatedOutput()
    {
        AspirinTrialState state = CompletedTrial();
        AspirinTrialStarterCarrier carrier = state.CurrentStarterCarrier;
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _), Is.True);
        Assert.That(state.TryDry(out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(6));
        Assert.That(state.CurrentPolishedSample.SourceJar.SourceReaction.SourceCarrier,
            Is.SameAs(carrier));
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryInspectQuality(out _), Is.True);
        Assert.That(state.Review().Accepted, Is.True);

        state.SetRinse(AspirinTrialRinse.Hot);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.CurrentJar.SourceReaction.SourceCarrier, Is.SameAs(carrier));
        Assert.That(state.CurrentPolishedSample, Is.Null);
        state.SetCooling(AspirinTrialCooling.Bypass);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        state.TryDispatchStarter(AspirinTrialStarter.BenzoicAcid, out _);
        Assert.That(state.ActiveStation, Is.EqualTo(2));
    }

    [Test]
    public void RepeatedSendReplacesJarEvenWhenRouteIsUnchanged()
    {
        var state = CompletedTrial();
        AspirinTrialJar oldJar = state.CurrentJar;
        Assert.That(state.TryHoldResult(oldJar, out string reason), Is.True, reason);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.SendVersion, Is.GreaterThan(oldJar.SendVersion));
        Assert.That(state.HeldResult, Is.Null);
        Assert.That(state.TryHoldResult(oldJar, out reason), Is.False);
    }

    [Test]
    public void PropanoicPartnerKeepsAnalogIdentityThroughCrystalsAndShiftedQuality()
    {
        AspirinTrialState state = ReadyReaction(partner: AspirinTrialPartner.PropanoicAnhydride);
        Assert.That(state.TryRun(out _), Is.True);
        FinishControlledWarm(state);
        AspirinTrialReaction vial = state.CurrentReaction;
        Assert.That(vial.ProductIdentity, Is.EqualTo(AspirinTrialProductIdentity.OPropionylSalicylicAcid));
        Assert.That(vial.ContainsAspirin, Is.False);
        state.TryHoldReaction(vial, out _);
        FeedWithWater(state, out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.RetainedAnalogCrystals));
        Assert.That(state.CurrentJar.HasRetainedCrystals, Is.True);
        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome, Is.EqualTo(AspirinTrialPolishOutcome.CleanCrystals));
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _);
        state.TryDry(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryInspectQuality(out _);
        Assert.That(state.CurrentQuality.Pattern, Is.EqualTo(AspirinTrialQualityPattern.NarrowShifted));
        Assert.That(state.CurrentQuality.Supportive, Is.False);
        Assert.That(state.Review().Accepted, Is.False);
        Assert.That(state.Review().MistakeKey,
            Is.EqualTo("room6:partner_propanoic"));
    }

    [Test]
    public void ResettingNearMissRigExpiresItsJarAndQuality()
    {
        AspirinTrialState state = ReadyReaction(partner: AspirinTrialPartner.PropanoicAnhydride);
        state.TryRun(out _);
        FinishControlledWarm(state);
        state.TryHoldReaction(state.CurrentReaction, out _);
        FeedWithWater(state, out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TrySend(out _);
        state.TryRinseCrude(AspirinTrialRinse.Cold, out _);
        AspirinTrialJar old = state.CurrentJar;
        state.TryHoldResult(old, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        state.TryPolish(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _);
        state.TryDry(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryInspectQuality(out _);
        Assert.That(state.CurrentQuality, Is.Not.Null);
        state.ResetRig();
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(state.CurrentReaction, Is.Null);
        Assert.That(state.CurrentJar, Is.Null);
        Assert.That(state.CurrentQuality, Is.Null);
        Assert.That(state.TryHoldResult(old, out _), Is.False);
    }

    [Test]
    public void SkippedAnalogWorkupGivesBroadEvidenceRatherThanNarrowShifted()
    {
        AspirinTrialState state = ReadyReaction(partner: AspirinTrialPartner.PropanoicAnhydride);
        state.TryRun(out _);
        FinishControlledWarm(state);
        state.TryHoldReaction(state.CurrentReaction, out _);
        FeedWithWater(state, out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TrySend(out _);
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Skip);
        state.SetSolvent(AspirinTrialSolvent.Skip);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        state.TryPolish(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryDry(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryInspectQuality(out _);
        Assert.That(state.CurrentQuality.Pattern,
            Is.EqualTo(AspirinTrialQualityPattern.BroadOrDepressed));
    }

    [Test]
    public void RunBeginsWarmthWithoutProducingAVialAndCannotBeRepeated()
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out string reason), Is.True, reason);
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Warming));
        Assert.That(state.CurrentReaction, Is.Null);
        Assert.That(state.ActiveStation, Is.EqualTo(3));
        Assert.That(state.TryRun(out _), Is.False);
        Assert.That(state.RunVersion, Is.EqualTo(1));
        state.TickWarm(6f);
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
        Assert.That(state.CurrentReaction, Is.Null);
    }

    [TestCase(5.99f, ModeledWarmExposure.Short, AspirinTrialReactionOutcome.IncompleteConversion,
        AspirinTrialReviewStatus.IncompleteWarm, "room6:short_warm")]
    [TestCase(6f, ModeledWarmExposure.Controlled, AspirinTrialReactionOutcome.CrudeAspirin,
        AspirinTrialReviewStatus.Accepted, "")]
    [TestCase(18f, ModeledWarmExposure.Prolonged, AspirinTrialReactionOutcome.ProlongedExposure,
        AspirinTrialReviewStatus.ProlongedWarm, "room6:prolonged_warm")]
    public void LiftingVesselImmediatelyPreservesExposureAndAspirinIdentity(
        float elapsed, ModeledWarmExposure exposure, AspirinTrialReactionOutcome outcome,
        AspirinTrialReviewStatus reviewStatus, string key)
    {
        AspirinTrialState state = ReadyReaction();
        Assert.That(state.TryRun(out _), Is.True);
        state.TickWarm(elapsed);
        Assert.That(state.TryLiftVessel(out string reason), Is.True, reason);
        AspirinTrialReaction vial = state.CurrentReaction;
        Assert.That(vial, Is.Not.Null);
        Assert.That(vial.Exposure, Is.EqualTo(exposure));
        Assert.That(vial.StopMethod, Is.EqualTo(ModeledWarmStopMethod.VesselLift));
        Assert.That(vial.Outcome, Is.EqualTo(outcome));
        Assert.That(vial.ProductIdentity, Is.EqualTo(AspirinTrialProductIdentity.Aspirin));
        Assert.That(vial.MistakeKey, Is.EqualTo(key));
        Assert.That(state.TryLiftVessel(out _), Is.False);
        Assert.That(state.CurrentReaction, Is.SameAs(vial));
        Assert.That(state.TryHoldReaction(vial, out _), Is.True);
        if (exposure != ModeledWarmExposure.Controlled)
            Assert.That(state.Review().Status, Is.EqualTo(reviewStatus));
    }

    [TestCase(3f, ModeledWarmExposure.Short)]
    [TestCase(5.99f, ModeledWarmExposure.Controlled)]
    [TestCase(16.5f, ModeledWarmExposure.Prolonged)]
    public void ParkedHeaterFinishesAfterResidualBathCooling(float elapsed,
        ModeledWarmExposure exposure)
    {
        AspirinTrialState state = ReadyReaction();
        state.TryRun(out _);
        state.TickWarm(elapsed);
        Assert.That(state.TryRemoveHeater(out _), Is.True);
        Assert.That(state.HeaterDocked, Is.False);
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Cooling));
        Assert.That(state.CurrentReaction, Is.Null);
        state.TickWarm(1.99f);
        Assert.That(state.CurrentReaction, Is.Null);
        state.TickWarm(0.01f);
        Assert.That(state.CurrentReaction, Is.Not.Null);
        Assert.That(state.CurrentReaction.Exposure, Is.EqualTo(exposure));
        Assert.That(state.CurrentReaction.StopMethod,
            Is.EqualTo(ModeledWarmStopMethod.HeaterRemoved));
        AspirinTrialReaction vial = state.CurrentReaction;
        state.TickWarm(5f);
        Assert.That(state.CurrentReaction, Is.SameAs(vial));
        Assert.That(state.TryRemoveHeater(out _), Is.False);
    }

    [Test]
    public void VesselLiftDuringCoolingEndsExposureOnce()
    {
        AspirinTrialState state = ReadyReaction();
        state.TryRun(out _);
        state.TickWarm(5f);
        state.TryRemoveHeater(out _);
        state.TickWarm(0.5f);
        Assert.That(state.TryLiftVessel(out _), Is.True);
        Assert.That(state.CurrentReaction.Exposure, Is.EqualTo(ModeledWarmExposure.Short));
        Assert.That(state.CurrentReaction.StopMethod,
            Is.EqualTo(ModeledWarmStopMethod.VesselLift));
        AspirinTrialReaction vial = state.CurrentReaction;
        state.TickWarm(3f);
        Assert.That(state.CurrentReaction, Is.SameAs(vial));
    }

    [Test]
    public void RigResetCancelsWarmthAndDoseChangesCannotAlterAnActiveRun()
    {
        AspirinTrialState state = ReadyReaction();
        state.TryRun(out _);
        state.TickWarm(6f);
        Assert.That(state.TrySetPartner(AspirinTrialPartner.PropanoicAnhydride,
            out _), Is.False);
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Ready));
        Assert.That(state.CurrentReaction, Is.Null);
        state.ResetRig();
        Assert.That(state.WarmStage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(state.CurrentReaction, Is.Null);
    }

    [TestCase(ModeledWarmExposure.Short, AspirinTrialReviewStatus.IncompleteWarm,
        "room6:short_warm")]
    [TestCase(ModeledWarmExposure.Prolonged, AspirinTrialReviewStatus.ProlongedWarm,
        "room6:prolonged_warm")]
    public void UncontrolledAspirinVialTraversesWorkupButMentorRejectsItsHeatHistory(
        ModeledWarmExposure exposure, AspirinTrialReviewStatus verdict, string key)
    {
        AspirinTrialState state = ReadyReaction();
        state.TryRun(out _);
        state.TickWarm(exposure == ModeledWarmExposure.Short ? 5f : 18f);
        state.TryLiftVessel(out _);
        AspirinTrialReaction vial = state.CurrentReaction;
        Assert.That(state.TryHoldReaction(vial, out _), Is.True);
        Assert.That(FeedWithWater(state, out _), Is.True);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.CurrentJar.SourceReaction, Is.SameAs(vial));
        Assert.That(state.CurrentJar.IsolatedAspirinCrystals, Is.True);
        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _), Is.True);
        Assert.That(state.TryDry(out _), Is.True);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryInspectQuality(out _), Is.True);
        Assert.That(state.CurrentQuality.SourceSample.SourceJar.SourceReaction,
            Is.SameAs(vial));
        Assert.That(state.CurrentQuality.Supportive, Is.False);
        Assert.That(state.CurrentQuality.Pattern,
            Is.EqualTo(AspirinTrialQualityPattern.BroadOrDepressed));
        Assert.That(state.Review().Status, Is.EqualTo(verdict));
        Assert.That(state.Review().MistakeKey, Is.EqualTo(key));
    }

    [TestCase(AspirinTrialStarter.BenzoicAcid, AspirinTrialPartner.EthanoicAnhydride, 5f)]
    [TestCase(AspirinTrialStarter.SalicylicAcid, AspirinTrialPartner.Ethanol, 18f)]
    public void WrongReagentIdentityStillTakesPriorityOverWarmHistory(
        AspirinTrialStarter starter, AspirinTrialPartner partner, float elapsed)
    {
        AspirinTrialState state = ReadyReaction(starter: starter, partner: partner);
        state.TryRun(out _);
        state.TickWarm(elapsed);
        state.TryLiftVessel(out _);
        Assert.That(state.CurrentReaction.ContainsAspirin, Is.False);
        state.TryHoldReaction(state.CurrentReaction, out _);
        Assert.That(state.Review().Status, Is.EqualTo(AspirinTrialReviewStatus.WrongReaction));
    }

    [Test]
    public void AnalogFiltrateDoesNotClaimAspirinWasCollected()
    {
        AspirinTrialState state = ReadyReaction(partner: AspirinTrialPartner.PropanoicAnhydride);
        state.TryRun(out _);
        FinishControlledWarm(state);
        state.TryHoldReaction(state.CurrentReaction, out _);
        FeedWithWater(state, out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.Filtrate);
        state.TrySend(out _);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.AnalogInFiltrate));
        Assert.That(state.CurrentJar.ContainsIdentifiedAspirin, Is.False);
        Assert.That(state.CurrentJar.HasRetainedCrystals, Is.False);
    }

    private static AspirinTrialState CompletedTrial()
    {
        var state = ReadyReaction();
        state.TryRun(out _);
        FinishControlledWarm(state);
        state.TryHoldReaction(state.CurrentReaction, out _);
        FeedWithWater(state, out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TrySend(out _);
        Assert.That(state.TryRinseCrude(AspirinTrialRinse.Cold, out _), Is.True);
        return state;
    }

    private static void FinishControlledWarm(AspirinTrialState state)
    {
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out string reason), Is.True, reason);
    }

    private static bool FeedWithWater(AspirinTrialState state, out string reason,
        bool prepareFilter = true)
    {
        if (!state.TryFeed(out reason)) return false;
        if (!state.TryAddWater(out reason)) return false;
        if (prepareFilter)
        {
            state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
            state.SetVacuumConnected(true);
        }
        return true;
    }

    private static AspirinTrialState ReadyReaction(
        AspirinTrialCatalyst catalyst = AspirinTrialCatalyst.SulfuricAcid,
        AspirinTrialStarter starter = AspirinTrialStarter.SalicylicAcid,
        AspirinTrialPartner partner = AspirinTrialPartner.EthanoicAnhydride,
        bool assemble = true)
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(starter, out _);
        PrimePreparation(state);
        state.SetPartner(partner);
        state.SetCatalyst(catalyst);
        Assert.That(state.TryMeasurePartnerVolume(2f, out _), Is.True);
        Assert.That(state.TryPourPartner(out _), Is.True);
        for (int i = 0; i < 5; i++)
            Assert.That(state.TryAddCatalystDrop(out _), Is.True);
        if (assemble)
        {
            state.SetBathPlaced(true);
            state.SetVesselPlaced(true);
        }
        state.SetHeaterDocked(true);
        return state;
    }

    private static void PrimePreparation(AspirinTrialState state)
    {
        Assert.That(state.TryReceiveStarterAtPreparation(out string reason), Is.True, reason);
        Assert.That(state.TryTarePreparationBalance(out reason), Is.True, reason);
        Assert.That(state.TryAdjustChargeMass(1f, out reason), Is.True, reason);
        Assert.That(state.TrySealPreparedCharge(out reason), Is.True, reason);
        Assert.That(state.TryHoldPreparedCharge(out reason), Is.True, reason);
        Assert.That(state.TryLoadSynthesis(out reason), Is.True, reason);
    }
}
