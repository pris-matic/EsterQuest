using NUnit.Framework;
using System.Reflection;

public sealed class AspirinTrialPolishingStateTests
{
    [Test]
    public void FirstPassCrystalsAreNotTheFinishedResearchSample()
    {
        AspirinTrialState state = FirstPass();
        Assert.That(state.ActiveStation, Is.EqualTo(4));
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.Review().Accepted, Is.False);
    }

    [Test]
    public void CorrectPolishingAndQualityCheckUnlockMentorReview()
    {
        AspirinTrialState state = FirstPass();
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.CurrentPolishedSample.IsDry, Is.False);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.TryInspectQuality(out string wetReason), Is.False);
        Assert.That(wetReason, Does.Contain("dry").IgnoreCase);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _), Is.True);
        Assert.That(state.TryDry(out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(6));
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryInspectQuality(out _), Is.True);
        Assert.That(state.CurrentQuality.Supportive, Is.True);
        Assert.That(state.Review().Accepted, Is.True);
    }

    [Test]
    public void CheckedCurrentResearchSampleNeedsNoDialogueAnswer()
    {
        AspirinTrialState state = Finished();
        Assert.That(state.Review().Accepted, Is.True);
        state.SetRinse(AspirinTrialRinse.Hot);
        Assert.That(state.Review().Accepted, Is.False);
    }

    [TestCase(AspirinTrialRinse.Hot, AspirinTrialSolvent.ModestWarm)]
    [TestCase(AspirinTrialRinse.Cold, AspirinTrialSolvent.ExcessWarm)]
    public void HotRinseOrExcessSolventLosesYieldWithoutClaimingImpurity(
        AspirinTrialRinse rinse, AspirinTrialSolvent solvent)
    {
        AspirinTrialState state = FirstPass(rinse);
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetSolvent(solvent);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.LowYield));
        Assert.That(state.CurrentPolishedSample.Observation, Does.Contain("yield").IgnoreCase);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _);
        state.TryDry(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryInspectQuality(out _);
        Assert.That(state.CurrentQuality.Pattern,
            Is.EqualTo(AspirinTrialQualityPattern.NearAspirinReference));
        Assert.That(state.CurrentQuality.Supportive, Is.True,
            "Lost mass is a yield problem, not evidence that the remaining dry solid is impure.");
        Assert.That(state.CurrentPolishedSample.RecoveredMassGrams,
            Is.GreaterThanOrEqualTo(AspirinTrialState.MinimumReviewMassGrams));
        Assert.That(state.Review().Status,
            Is.EqualTo(AspirinTrialReviewStatus.Accepted));
        Assert.That(state.Review().Observation,
            Does.Contain("lost").IgnoreCase);
    }

    [Test]
    public void FilteringWarmSolutionDoesNotCollectReformedCrystals()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.FilterWhileWarm);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.NoCrystals));
        Assert.That(state.TryDry(out _), Is.False);
    }

    [Test]
    public void SkippingWarmDissolutionLeavesBroaderQualityEvidence()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.Skip);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        Assert.That(state.TryPolish(out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.BroadRange));
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _);
        state.TryDry(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        Assert.That(state.TryInspectQuality(out _), Is.True);
        Assert.That(state.CurrentQuality.Supportive, Is.False);
        Assert.That(state.Review().Accepted, Is.False);
    }

    [Test]
    public void QualityCheckNeedsTheCurrentDrySampleInHand()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetRinse(AspirinTrialRinse.Cold);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        state.TryPolish(out _);
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _), Is.True);
        Assert.That(state.TryDry(out _), Is.True);
        Assert.That(state.TryInspectQuality(out string reason), Is.False);
        Assert.That(reason, Does.Contain("Take the current dry sample"));
        Assert.That(state.CurrentQuality, Is.Null);
    }

    [Test]
    public void ChangingPolishSettingInvalidatesOnlyDownstreamWork()
    {
        AspirinTrialState state = Finished();
        AspirinTrialJar originalJar = state.CurrentJar;
        state.SetRinse(AspirinTrialRinse.Hot);
        Assert.That(state.CurrentJar, Is.SameAs(originalJar));
        Assert.That(state.CurrentPolishedSample, Is.Null);
        Assert.That(state.CurrentQuality, Is.Null);
        Assert.That(state.ActiveStation, Is.EqualTo(5));
        Assert.That(state.Review().Accepted, Is.False);
    }

    [Test]
    public void ReplacingFirstPassJarExpiresPolishedSampleAndQualityEvidence()
    {
        AspirinTrialState state = Finished();
        AspirinTrialPolishedSample old = state.CurrentPolishedSample;
        state.TrySend(out _);
        Assert.That(state.CurrentPolishedSample, Is.Null);
        Assert.That(state.CurrentQuality, Is.Null);
        Assert.That(state.TryHoldPolished(old, out _), Is.False);
        Assert.That(state.ActiveStation, Is.EqualTo(4));
    }

    [Test]
    public void CarriedWorkpieceMovesThroughPhysicalOperationsBeforeMentor()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        Assert.That(state.WorkupStage, Is.EqualTo(AspirinTrialWorkupStage.FirstPass));
        Assert.That(state.IsWorkupCarried, Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.RinseCold, out _), Is.False,
            "The first rinse is completed at Station 4 before carrying this jar.");
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.DissolveModest, out _), Is.True);
        Assert.That(state.WorkupStage, Is.EqualTo(AspirinTrialWorkupStage.Dissolved));
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        Assert.That(state.IsWorkupCarried, Is.False);
        state.TickWorkupCooling(3f);
        Assert.That(state.WorkupStage, Is.EqualTo(AspirinTrialWorkupStage.Cooled));
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(state.IsWorkupCarried, Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.CleanCrystals));
        Assert.That(state.IsWorkupCarried, Is.False);
        Assert.That(state.TrySelectRinseWater(AspirinTrialRinse.Cold, out _), Is.True);
        Assert.That(state.TryApplySelectedRinse(out _), Is.True,
            "The wet solid stays on the suction filter during the final wash.");
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Dry, out _), Is.True);
        Assert.That(state.ActiveStation, Is.EqualTo(6));
    }

    [Test]
    public void BypassesAndEarlyFilteringRemainPlayableMistakes()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.BroadRange));
        Assert.That(state.TryRestartWorkup(out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.RinseCold, out _), Is.False);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.DissolveModest, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.NoCrystals));
    }

    [Test]
    public void RetryAndUpstreamChangeExpireTheCarriedWorkpiece()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.TryWorkup(AspirinTrialWorkupAction.DissolveExcess, out _);
        int oldVersion = state.WorkupVersion;
        Assert.That(state.TryRestartWorkup(out _), Is.True);
        Assert.That(state.WorkupVersion, Is.GreaterThan(oldVersion));
        Assert.That(state.Rinse, Is.EqualTo(AspirinTrialRinse.Cold));
        Assert.That(state.WorkupStage, Is.EqualTo(AspirinTrialWorkupStage.FirstPass));
        state.SetOutlet(AspirinTrialOutlet.Filtrate);
        Assert.That(state.WorkupStage, Is.EqualTo(AspirinTrialWorkupStage.Unloaded));
        Assert.That(state.IsWorkupCarried, Is.False);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.RinseCold, out _), Is.False);
    }

    [Test]
    public void EthanolStopsAtFirstClearSolution()
    {
        AspirinTrialState state = LoadedWorkup();
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(Read<int>(state, "EthanolPortions"), Is.EqualTo(1));
        Assert.That(Read<float>(state, "DissolutionFraction01"), Is.InRange(0.01f, 0.99f));
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(Read<int>(state, "EthanolPortions"), Is.EqualTo(2));
        Assert.That(Read<float>(state, "DissolutionFraction01"), Is.EqualTo(1f));
        Assert.That(state.Solvent, Is.EqualTo(AspirinTrialSolvent.ModestWarm));
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True,
            "A deliberate third portion remains a runnable excess-solvent mistake.");
        Assert.That(Read<int>(state, "EthanolPortions"), Is.EqualTo(3));
        Assert.That(state.Solvent, Is.EqualTo(AspirinTrialSolvent.ExcessWarm));
    }

    [Test]
    public void EarlyCoolingCanResumeUntilFilter()
    {
        AspirinTrialState state = LoadedWorkup();
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        state.TickWorkupCooling(0.8f);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(Read<bool>(state, "CrystalsVisible"), Is.False);
        Assert.That(Apply(state, "TryReturnToCooling"), Is.True);
        state.TickWorkupCooling(3f);
        Assert.That(Read<bool>(state, "CrystalsVisible"), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.CleanCrystals));
    }

    [Test]
    public void SelectedWaterMustBeAppliedAtFilter()
    {
        AspirinTrialState state = FilteredWorkup();
        Assert.That(SelectWater(state, AspirinTrialRinse.Cold), Is.True);
        Assert.That(Read<bool>(state, "HasFilledWashBottle"), Is.True);
        Assert.That(Read<AspirinTrialRinse>(state, "SelectedRinseWater"),
            Is.EqualTo(AspirinTrialRinse.Cold));
        Assert.That(state.CurrentPolishedSample.FinalWash,
            Is.EqualTo(AspirinTrialRinse.Unset),
            "Picking a source must not wash the retained crystals.");
        Assert.That(Apply(state, "TryApplySelectedRinse"), Is.True);
        Assert.That(state.CurrentPolishedSample.FinalWash,
            Is.EqualTo(AspirinTrialRinse.Cold));
        Assert.That(state.CurrentPolishedSample.IsDry, Is.False);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Dry, out _), Is.True,
            "The wet solid stays on the filter through washing and drying.");
        Assert.That(state.CurrentPolishedSample.IsDry, Is.True);
    }

    [Test]
    public void YieldLossIsNotCalledImpurity()
    {
        AspirinTrialState state = LoadedWorkup();
        for (int i = 0; i < 3; i++)
            Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        state.TickWorkupCooling(3f);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        Assert.That(SelectWater(state, AspirinTrialRinse.Hot), Is.True);
        Assert.That(Apply(state, "TryApplySelectedRinse"), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Dry, out _), Is.True);
        Assert.That(state.CurrentPolishedSample.Outcome,
            Is.EqualTo(AspirinTrialPolishOutcome.LowYield));
        Assert.That(state.CurrentPolishedSample.RecoveredMassGrams,
            Is.GreaterThanOrEqualTo(AspirinTrialState.MinimumReviewMassGrams));
        Assert.That(state.TryHoldPolished(state.CurrentPolishedSample, out _), Is.True);
        Assert.That(state.TryInspectQuality(out _), Is.True);
        Assert.That(state.CurrentQuality.Supportive, Is.True);
        AspirinTrialReview review = state.Review();
        Assert.That(review.Accepted, Is.True);
        Assert.That(review.Observation, Does.Contain("lost").IgnoreCase);
    }

    private static AspirinTrialState LoadedWorkup()
    {
        AspirinTrialState state = FirstPass();
        Assert.That(state.TryHoldResult(state.CurrentJar, out _), Is.True);
        Assert.That(state.TryFeedPolishing(out _), Is.True);
        return state;
    }

    private static AspirinTrialState FilteredWorkup()
    {
        AspirinTrialState state = LoadedWorkup();
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(Apply(state, "TryAddWarmEthanolPortion"), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.PlaceCooling, out _), Is.True);
        state.TickWorkupCooling(3f);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.TakeCooling, out _), Is.True);
        Assert.That(state.TryWorkup(AspirinTrialWorkupAction.Filter, out _), Is.True);
        return state;
    }

    private static bool Apply(AspirinTrialState state, string name)
    {
        MethodInfo method = typeof(AspirinTrialState).GetMethod(name);
        Assert.That(method, Is.Not.Null, name + " should be a real specimen operation.");
        object[] arguments = { null };
        bool done = (bool)method.Invoke(state, arguments);
        Assert.That(done, Is.True, arguments[0]?.ToString());
        return done;
    }

    private static bool SelectWater(AspirinTrialState state, AspirinTrialRinse source)
    {
        MethodInfo method = typeof(AspirinTrialState).GetMethod("TrySelectRinseWater");
        Assert.That(method, Is.Not.Null);
        object[] arguments = { source, null };
        return (bool)method.Invoke(state, arguments);
    }

    private static T Read<T>(AspirinTrialState state, string name)
    {
        PropertyInfo property = typeof(AspirinTrialState).GetProperty(name);
        Assert.That(property, Is.Not.Null, name);
        return (T)property.GetValue(state);
    }

    private static AspirinTrialState Finished()
    {
        AspirinTrialState state = FirstPass();
        state.TryHoldResult(state.CurrentJar, out _);
        state.TryFeedPolishing(out _);
        state.SetSolvent(AspirinTrialSolvent.ModestWarm);
        state.SetRecollection(AspirinTrialRecollection.CoolThenFilter);
        state.TryPolish(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryWorkup(AspirinTrialWorkupAction.FinalWashCold, out _);
        state.TryDry(out _);
        state.TryHoldPolished(state.CurrentPolishedSample, out _);
        state.TryInspectQuality(out _);
        return state;
    }

    private static AspirinTrialState FirstPass(AspirinTrialRinse rinse = AspirinTrialRinse.Cold)
    {
        var state = new AspirinTrialState();
        Assert.That(state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _), Is.True);
        Assert.That(state.TryReceiveStarterAtPreparation(out _), Is.True);
        Assert.That(state.TryTarePreparationBalance(out _), Is.True);
        Assert.That(state.TryAdjustChargeMass(1f, out _), Is.True);
        Assert.That(state.TrySealPreparedCharge(out _), Is.True);
        Assert.That(state.TryHoldPreparedCharge(out _), Is.True);
        Assert.That(state.TryLoadSynthesis(out _), Is.True);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.SulfuricAcid);
        Assert.That(state.TryMeasurePartnerVolume(2f, out _), Is.True);
        Assert.That(state.TryPourPartner(out _), Is.True);
        for (int i = 0; i < 5; i++)
            Assert.That(state.TryAddCatalystDrop(out _), Is.True);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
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
        Assert.That(state.TryRinseCrude(rinse, out _), Is.True);
        return state;
    }
}
