using NUnit.Framework;

public class PurificationEsterWorkupEvaluatorTests
{
    private static PurificationEsterWorkupChoices Correct()
    {
        var choices = new PurificationEsterWorkupChoices();
        choices.SetPreFilter(WorkupUseChoice.Bypass);
        choices.SetWash(WorkupWashChoice.Bicarbonate);
        choices.SetOutlet(WorkupOutletChoice.Organic);
        choices.SetDrying(WorkupUseChoice.Use);
        choices.SetDistillation(WorkupUseChoice.Bypass);
        return choices;
    }

    [Test]
    public void EachControlStartsUnsetAndSendCanNameTheFirstMissingOne()
    {
        var choices = new PurificationEsterWorkupChoices();
        Assert.That(choices.IsComplete, Is.False);
        Assert.That(choices.FirstMissing, Is.EqualTo(PurificationEsterControlId.PreFilter));
        choices.SetPreFilter(WorkupUseChoice.Bypass);
        Assert.That(choices.FirstMissing, Is.EqualTo(PurificationEsterControlId.Wash));
        choices.SetWash(WorkupWashChoice.None);
        Assert.That(choices.FirstMissing, Is.EqualTo(PurificationEsterControlId.Outlet));
        choices.SetOutlet(WorkupOutletChoice.Organic);
        Assert.That(choices.FirstMissing, Is.EqualTo(PurificationEsterControlId.Drying));
        choices.SetDrying(WorkupUseChoice.Bypass);
        Assert.That(choices.FirstMissing, Is.EqualTo(PurificationEsterControlId.Distillation));
    }

    [Test]
    public void IntendedRouteProducesOneDryEsterJar()
    {
        var result = PurificationEsterWorkupEvaluator.Evaluate(Correct());
        Assert.That(result.Success, Is.True);
        Assert.That(result.ProductContents, Is.EqualTo(PurificationComponent.MethylBenzoate));
        Assert.That((result.AqueousContents & PurificationComponent.Benzoate) != 0, Is.True);
        Assert.That(result.IsChemicallyClean, Is.True);
        Assert.That(result.IsEfficient, Is.True);
        Assert.That(result.Steps.Count, Is.EqualTo(4));
    }

    [TestCase(WorkupWashChoice.None)]
    [TestCase(WorkupWashChoice.Water)]
    public void InsufficientWashLeavesAcid(WorkupWashChoice wash)
    {
        var choices = Correct(); choices.SetWash(wash);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That(result.Success, Is.False);
        Assert.That((result.ProductContents & PurificationComponent.BenzoicAcid) != 0, Is.True);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.EsterResidualAcid));
    }

    [Test]
    public void ChoosingAqueousOutletLosesTargetEster()
    {
        var choices = Correct(); choices.SetOutlet(WorkupOutletChoice.Aqueous);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That((result.ProductContents & PurificationComponent.MethylBenzoate) == 0, Is.True);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.EsterWrongLayer));
    }

    [Test]
    public void BypassingDryerLeavesWater()
    {
        var choices = Correct(); choices.SetDrying(WorkupUseChoice.Bypass);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That((result.ProductContents & PurificationComponent.Water) != 0, Is.True);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.EsterWet));
    }

    [Test]
    public void StrongBaseModelsYieldLossWithoutClaimingTotalDestruction()
    {
        var choices = Correct(); choices.SetWash(WorkupWashChoice.Hydroxide);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That((result.ProductContents & PurificationComponent.MethylBenzoate) != 0, Is.True);
        Assert.That(result.YieldReduced, Is.True);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.EsterYieldReduced));
    }

    [TestCase(true, false, PurificationOutcome.EsterUnnecessaryFilter)]
    [TestCase(false, true, PurificationOutcome.EsterUnnecessaryDistillation)]
    [TestCase(true, true, PurificationOutcome.EsterOverprocessed)]
    public void ExtraApparatusCanLeaveACleanButInefficientSample(bool filter, bool distill,
        PurificationOutcome outcome)
    {
        var choices = Correct();
        if (filter) choices.SetPreFilter(WorkupUseChoice.Use);
        if (distill) choices.SetDistillation(WorkupUseChoice.Use);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That(result.ProductContents, Is.EqualTo(PurificationComponent.MethylBenzoate));
        Assert.That(result.IsChemicallyClean, Is.True);
        Assert.That(result.IsEfficient, Is.False);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Outcome, Is.EqualTo(outcome));
    }

    [Test]
    public void CombinedErrorsReportMissingTargetBeforeWastedHandling()
    {
        var choices = Correct();
        choices.SetPreFilter(WorkupUseChoice.Use);
        choices.SetOutlet(WorkupOutletChoice.Aqueous);
        choices.SetDrying(WorkupUseChoice.Bypass);
        choices.SetDistillation(WorkupUseChoice.Use);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.EsterWrongLayer));
    }

    [Test]
    public void AllApparatusRouteReportsYieldLossAndUnnecessaryHandling()
    {
        var choices = Correct();
        choices.SetPreFilter(WorkupUseChoice.Use);
        choices.SetWash(WorkupWashChoice.Hydroxide);
        choices.SetDistillation(WorkupUseChoice.Use);
        var result = PurificationEsterWorkupEvaluator.Evaluate(choices);
        Assert.That(result.Success, Is.False);
        Assert.That(result.ProductContents, Is.EqualTo(PurificationComponent.MethylBenzoate));
        Assert.That(result.YieldReduced, Is.True);
        Assert.That(result.IsEfficient, Is.False);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.EsterYieldAndWaste));
    }

    [Test]
    public void EveryCompleteFiveLeverSettingProducesAResultAndOnlyTheIntendedRoutePasses()
    {
        int attempted = 0;
        int accepted = 0;
        foreach (WorkupUseChoice preFilter in new[] { WorkupUseChoice.Bypass, WorkupUseChoice.Use })
        foreach (WorkupWashChoice wash in new[] { WorkupWashChoice.None,
            WorkupWashChoice.Water, WorkupWashChoice.Bicarbonate, WorkupWashChoice.Hydroxide })
        foreach (WorkupOutletChoice outlet in new[] { WorkupOutletChoice.Organic, WorkupOutletChoice.Aqueous })
        foreach (WorkupUseChoice drying in new[] { WorkupUseChoice.Bypass, WorkupUseChoice.Use })
        foreach (WorkupUseChoice distillation in new[] { WorkupUseChoice.Bypass, WorkupUseChoice.Use })
        {
            var choices = new PurificationEsterWorkupChoices();
            choices.SetPreFilter(preFilter);
            choices.SetWash(wash);
            choices.SetOutlet(outlet);
            choices.SetDrying(drying);
            choices.SetDistillation(distillation);
            Assert.That(choices.IsComplete, Is.True);

            PurificationChainResult result = PurificationEsterWorkupEvaluator.Evaluate(choices);
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Steps.Count, Is.EqualTo(4));
            Assert.That(result.Feedback, Is.Not.Empty);
            if (result.Success) accepted++;
            attempted++;
        }

        Assert.That(attempted, Is.EqualTo(64));
        Assert.That(accepted, Is.EqualTo(1),
            "Every wrong complete route should run, while only the intended workup clears 5-2.");
    }
}
