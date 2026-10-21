using NUnit.Framework;

public sealed class AspirinTrialStateTests
{
    [Test]
    public void ActiveStationTracksCompletedMilestonesAndEarliestInvalidatedStep()
    {
        var state = new AspirinTrialState();
        Assert.That(state.ActiveStation, Is.EqualTo(1));
        state.SetStarter(AspirinTrialStarter.SalicylicAcid);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(state.ActiveStation, Is.EqualTo(2));
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        state.SetHeaterDocked(true);
        state.TryRun(out _);
        Assert.That(state.ActiveStation, Is.EqualTo(3));
        state.TryHoldReaction(state.CurrentReaction, out _);
        state.TryFeed(out _);
        Assert.That(state.ActiveStation, Is.EqualTo(3));
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TrySend(out _);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.ActiveStation, Is.EqualTo(3));
        state.SetStarter(AspirinTrialStarter.None);
        Assert.That(state.ActiveStation, Is.EqualTo(1));
    }

    [Test]
    public void RunNamesTheFirstMissingConditionWithoutCreatingAVial()
    {
        var state = new AspirinTrialState();

        Assert.That(state.TryRun(out string reason), Is.False);
        Assert.That(reason, Does.Contain("starter"));
        state.SetStarter(AspirinTrialStarter.SalicylicAcid);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("partner"));
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("catalyst"));
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        Assert.That(state.TryRun(out reason), Is.False);
        Assert.That(reason, Does.Contain("heater"));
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
        AspirinTrialCatalyst.SulfuricAcid, "room6:starter")]
    [TestCase(AspirinTrialStarter.MethylSalicylate, AspirinTrialPartner.EthanoicAnhydride,
        AspirinTrialCatalyst.SulfuricAcid, "room6:starter")]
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
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(state.TryFeed(out reason), Is.True, reason);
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
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(state.TryFeed(out reason), Is.True, reason);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.NonTargetResult));
        Assert.That(state.CurrentJar.ContainsIdentifiedAspirin, Is.False);
        Assert.That(state.TryHoldResult(state.CurrentJar, out reason), Is.True, reason);
        Assert.That(state.Review(AspirinTrialClaim.ResearchSpecimen).Status,
            Is.EqualTo(AspirinTrialReviewStatus.WrongReaction));
    }

    [Test]
    public void MovingDockedStarterInvalidatesBothCurrentAndHeldResults()
    {
        var state = CompletedTrial();
        AspirinTrialReaction oldVial = state.CurrentReaction;
        AspirinTrialJar oldJar = state.CurrentJar;
        Assert.That(state.TryHoldResult(oldJar, out string reason), Is.True, reason);
        state.SetStarter(AspirinTrialStarter.BenzoicAcid);
        Assert.That(state.CurrentReaction, Is.Null);
        Assert.That(state.FedReaction, Is.Null);
        Assert.That(state.CurrentJar, Is.Null);
        Assert.That(state.HeldResult, Is.Null);
        Assert.That(state.TryHoldReaction(oldVial, out reason), Is.False);
        Assert.That(state.TryHoldResult(oldJar, out reason), Is.False);
        Assert.That(state.Review(AspirinTrialClaim.ResearchSpecimen).Status,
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
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(state.TryFeed(out reason), Is.True, reason);
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        Assert.That(state.TrySend(out reason), Is.True, reason);
        Assert.That(state.CurrentJar.Outcome, Is.EqualTo(AspirinTrialJarOutcome.DistillationNoCrystals));
        Assert.That(state.CurrentJar.ResidueContainsAspirin, Is.True);
        Assert.That(state.CurrentJar.IsolatedAspirinCrystals, Is.False);
    }

    [Test]
    public void ClaimReviewRequiresCurrentJarAndSupportedConclusion()
    {
        var state = CompletedTrial();
        Assert.That(state.Review(AspirinTrialClaim.ResearchSpecimen).Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingSample));
        Assert.That(state.TryHoldResult(state.CurrentJar, out string reason), Is.True, reason);
        Assert.That(state.Review(AspirinTrialClaim.None).Status,
            Is.EqualTo(AspirinTrialReviewStatus.MissingClaim));
        Assert.That(state.Review(AspirinTrialClaim.PatientReady).Status,
            Is.EqualTo(AspirinTrialReviewStatus.UnsupportedClaim));
        Assert.That(state.HeldResult, Is.SameAs(state.CurrentJar));
        Assert.That(state.Review(AspirinTrialClaim.ResearchSpecimen).Accepted, Is.True);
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

    private static AspirinTrialState CompletedTrial()
    {
        var state = ReadyReaction();
        state.TryRun(out _);
        state.TryHoldReaction(state.CurrentReaction, out _);
        state.TryFeed(out _);
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        state.TrySend(out _);
        return state;
    }

    private static AspirinTrialState ReadyReaction(
        AspirinTrialCatalyst catalyst = AspirinTrialCatalyst.SulfuricAcid,
        AspirinTrialStarter starter = AspirinTrialStarter.SalicylicAcid,
        AspirinTrialPartner partner = AspirinTrialPartner.EthanoicAnhydride)
    {
        var state = new AspirinTrialState();
        state.SetStarter(starter);
        state.SetPartner(partner);
        state.SetCatalyst(catalyst);
        state.SetHeaterDocked(true);
        return state;
    }
}
