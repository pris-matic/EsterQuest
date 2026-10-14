using System;
using NUnit.Framework;

public class PurificationExtractionChainTests
{
    static PurificationChainRoute Route(PurificationWash first, PurificationWash second,
        PurificationPortId firstJar = PurificationPortId.BenzoateJarIn,
        PurificationPortId secondJar = PurificationPortId.PhenoxideJarIn,
        PurificationPortId thirdJar = PurificationPortId.MethylbenzeneJarIn)
    {
        var route = new PurificationChainRoute(PurificationChainStage.Extraction);
        route.SetWash(1, first);
        route.SetWash(2, second);
        Assert.That(route.TryConnect(PurificationPortId.Extraction1AqueousOut, firstJar, out var one), Is.True, one);
        Assert.That(route.TryConnect(PurificationPortId.Extraction2AqueousOut, secondJar, out var two), Is.True, two);
        Assert.That(route.TryConnect(PurificationPortId.Extraction2OrganicOut, thirdJar, out var three), Is.True, three);
        return route;
    }

    [Test]
    public void ExtractionRulesModelExists()
    {
        Type rules = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            rules = assembly.GetType("PurificationExtractionRules");
            if (rules != null) break;
        }
        Assert.That(rules, Is.Not.Null, "The three-component extraction evaluator is missing.");
    }

    [Test]
    public void WeakThenStrongWashRoutesThreeDistinctFractions()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(PurificationWash.Bicarbonate, PurificationWash.Hydroxide));
        Assert.That(result.Success, Is.True);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.ThreeFractionsRouted));
        Assert.That(result.Steps.Count, Is.EqualTo(2));
        Assert.That(result.Steps[0].Station, Is.EqualTo(PurificationStation.ExtractionPass1));
        Assert.That(result.Steps[0].StreamsAfterStep, Has.Some.Matches<PurificationStream>(
            x => x.Outlet == PurificationPortId.Extraction1AqueousOut &&
                 x.Components == PurificationComponent.Benzoate && x.Phase == PurificationPhase.Aqueous));
        Assert.That(result.Steps[1].Station, Is.EqualTo(PurificationStation.ExtractionPass2));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.PhenoxideJarIn &&
                 x.Components == PurificationComponent.Phenoxide));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.MethylbenzeneJarIn &&
                 x.Components == PurificationComponent.Methylbenzene));
    }

    [Test]
    public void StrongBaseFirstCoextractsBenzoateAndPhenoxide()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(PurificationWash.Hydroxide, PurificationWash.Bicarbonate));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.StrongBaseFirst));
        Assert.That(result.Steps[0].StreamsAfterStep, Has.Some.Matches<PurificationStream>(
            x => x.Outlet == PurificationPortId.Extraction1AqueousOut &&
                 (x.Components & PurificationComponent.Benzoate) != 0 &&
                 (x.Components & PurificationComponent.Phenoxide) != 0));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("together"));
    }

    [Test]
    public void TwoWeakWashesLeavePhenolWithOrganicSolvent()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(PurificationWash.Bicarbonate, PurificationWash.Bicarbonate));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.WeakBaseTwice));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Outlet == PurificationPortId.Extraction2OrganicOut &&
                 (x.Components & PurificationComponent.Phenol) != 0 &&
                 (x.Components & PurificationComponent.Methylbenzene) != 0));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("phenol"));
    }

    [Test]
    public void SwappedJarLabelsDoNotAlterTheChemistry()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(PurificationWash.Bicarbonate,
            PurificationWash.Hydroxide, PurificationPortId.PhenoxideJarIn, PurificationPortId.BenzoateJarIn));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.WrongFractionLabels));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.PhenoxideJarIn &&
                 x.Components == PurificationComponent.Benzoate));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("label"));
    }

    [Test]
    public void DiagnosticFilterShowsNoRetainedSolid()
    {
        var route = Route(PurificationWash.Bicarbonate, PurificationWash.Hydroxide);
        route.SetSourceMethod(PurificationSourceMethod.Filter);
        var result = PurificationChainEvaluator.Evaluate(route);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.FilterRetainsNothing));
        Assert.That(result.Steps.Count, Is.EqualTo(1));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.RetainedSolid && x.Components == PurificationComponent.None));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.Filtrate &&
                 (x.Components & PurificationComponent.BenzoicAcid) != 0));
    }

    [Test]
    public void DiagnosticDistillationLeavesMixedAcidAndPhenolResidue()
    {
        var route = Route(PurificationWash.Bicarbonate, PurificationWash.Hydroxide);
        route.SetSourceMethod(PurificationSourceMethod.Distillation);
        var result = PurificationChainEvaluator.Evaluate(route);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.DistillationLeavesMixedResidue));
        Assert.That(result.Steps.Count, Is.EqualTo(1));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Components == PurificationComponent.Methylbenzene && x.Phase == PurificationPhase.Organic));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.MixedResidue &&
                 (x.Components & PurificationComponent.BenzoicAcid) != 0 &&
                 (x.Components & PurificationComponent.Phenol) != 0));
    }
}
