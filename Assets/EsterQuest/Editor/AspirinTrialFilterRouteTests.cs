using NUnit.Framework;

public sealed class AspirinTrialFilterRouteTests
{
    [Test]
    public void SelectedFilterPathStopsAtUnpreparedFunnelThenReachesCollector()
    {
        AspirinTrialState state = FedTrial();
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterAfterCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);

        var beforePaper = AspirinTrialConveyor2D.ChosenPath(state, out string missing);
        Assert.That(beforePaper[beforePaper.Count - 1],
            Is.EqualTo(AspirinTrialRailKind.FilterAfterCooling));
        Assert.That(missing, Does.Contain("paper").IgnoreCase);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        var beforeVacuum = AspirinTrialConveyor2D.ChosenPath(state, out missing);
        Assert.That(beforeVacuum[beforeVacuum.Count - 1],
            Is.EqualTo(AspirinTrialRailKind.FilterAfterCooling));
        Assert.That(missing, Does.Contain("vacuum").IgnoreCase);
        state.SetVacuumConnected(true);
        var complete = AspirinTrialConveyor2D.ChosenPath(state, out missing);
        Assert.That(missing, Is.Empty);
        Assert.That(complete[complete.Count - 1],
            Is.EqualTo(AspirinTrialRailKind.RetainedSolid));
    }

    [Test]
    public void DistillationBranchDoesNotDependOnFilterSetup()
    {
        AspirinTrialState state = FedTrial();
        state.SetSeparation(AspirinTrialSeparation.Distillation);
        var path = AspirinTrialConveyor2D.ChosenPath(state, out string missing);
        Assert.That(missing, Is.Empty);
        Assert.That(path[path.Count - 1], Is.EqualTo(AspirinTrialRailKind.Distillate));
    }

    [Test]
    public void FilterFirstBranchAlsoStopsAtAnUnpreparedFunnel()
    {
        AspirinTrialState state = FedTrial();
        state.SetCooling(AspirinTrialCooling.Cool);
        state.SetSeparation(AspirinTrialSeparation.FilterBeforeCooling);
        state.SetOutlet(AspirinTrialOutlet.RetainedSolid);
        var blocked = AspirinTrialConveyor2D.ChosenPath(state, out string missing);
        Assert.That(blocked[blocked.Count - 1],
            Is.EqualTo(AspirinTrialRailKind.FilterBeforeCooling));
        Assert.That(missing, Does.Contain("paper").IgnoreCase);
        state.SetFilterPaper(AspirinTrialFilterPaper.Matching);
        state.SetVacuumConnected(true);
        var complete = AspirinTrialConveyor2D.ChosenPath(state, out missing);
        Assert.That(missing, Is.Empty);
        Assert.That(complete[complete.Count - 1],
            Is.EqualTo(AspirinTrialRailKind.RetainedSolid));
        Assert.That(state.TrySend(out _), Is.True);
        Assert.That(state.CurrentJar.Outcome,
            Is.EqualTo(AspirinTrialJarOutcome.NoCrystalsAtFilter));
    }

    [Test]
    public void IncompleteSendAndVisibleRouteNameTheSameFirstMissingChoice()
    {
        AspirinTrialState state = FedTrial();
        AspirinTrialConveyor2D.ChosenPath(state, out string visible);
        Assert.That(state.TrySend(out string validator), Is.False);
        Assert.That(visible, Does.Contain("cooling").IgnoreCase);
        Assert.That(validator, Does.Contain("cooling").IgnoreCase);
        state.SetCooling(AspirinTrialCooling.Cool);
        AspirinTrialConveyor2D.ChosenPath(state, out visible);
        Assert.That(state.TrySend(out validator), Is.False);
        Assert.That(visible, Does.Contain("separation").IgnoreCase);
        Assert.That(validator, Does.Contain("separation").IgnoreCase);
    }

    private static AspirinTrialState FedTrial()
    {
        var state = new AspirinTrialState();
        state.TryDispatchStarter(AspirinTrialStarter.SalicylicAcid, out _);
        state.TryReceiveStarterAtPreparation(out _);
        state.TryTarePreparationBalance(out _);
        state.TryAdjustChargeMass(1f, out _);
        state.TrySealPreparedCharge(out _);
        state.TryHoldPreparedCharge(out _);
        state.TryLoadSynthesis(out _);
        state.SetPartner(AspirinTrialPartner.EthanoicAnhydride);
        state.SetCatalyst(AspirinTrialCatalyst.PhosphoricAcid);
        state.TryMeasurePartnerVolume(2f, out _);
        state.TryPourPartner(out _);
        state.TryAddCatalystDrop(out _);
        state.SetBathPlaced(true);
        state.SetVesselPlaced(true);
        state.SetHeaterDocked(true);
        Assert.That(state.TryRun(out string reason), Is.True, reason);
        state.TickWarm(6f);
        Assert.That(state.TryLiftVessel(out reason), Is.True, reason);
        Assert.That(state.TryHoldReaction(state.CurrentReaction, out reason), Is.True, reason);
        Assert.That(state.TryFeed(out reason), Is.True, reason);
        Assert.That(state.TryAddWater(out reason), Is.True, reason);
        return state;
    }
}
