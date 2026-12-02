using System;
using System.Collections.Generic;
using NUnit.Framework;

public class PurificationAspirinChainTests
{
    static PurificationChainRoute Route(params PurificationLink[] links)
    {
        var route = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        foreach (var link in links)
            Assert.That(route.TryConnect(link.Output, link.Input, out var issue), Is.True, issue);
        return route;
    }

    static PurificationLink Link(PurificationPortId output, PurificationPortId input)
    {
        return new PurificationLink(output, input);
    }

    [Test]
    public void AspirinEvaluationModelExists()
    {
        Type evaluator = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            evaluator = assembly.GetType("PurificationChainEvaluator");
            if (evaluator != null) break;
        }
        Assert.That(evaluator, Is.Not.Null, "The aspirin isolation evaluator is missing.");
    }

    [Test]
    public void CoolingThenFilteringRetainsAspirinAndSendsSolubleMaterialWithFiltrate()
    {
        var route = Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn),
            Link(PurificationPortId.CoolOut, PurificationPortId.FilterIn),
            Link(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn));
        var result = PurificationChainEvaluator.Evaluate(route);
        Assert.That(result.Success, Is.True);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.AspirinIsolated));
        Assert.That(result.Steps.Count, Is.EqualTo(2));
        Assert.That(result.Steps[0].Station, Is.EqualTo(PurificationStation.Cooling));
        Assert.That(result.Steps[0].StreamsAfterStep, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.CrystalSlurry && (x.Components & PurificationComponent.Aspirin) != 0));
        Assert.That(result.Steps[1].Station, Is.EqualTo(PurificationStation.Filtering));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.RetainedSolid && x.Destination == PurificationPortId.AspirinProductIn &&
                 (x.Components & PurificationComponent.Aspirin) != 0));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.Filtrate && (x.Components & PurificationComponent.SolubleImpurity) != 0));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("isolated aspirin crystals"));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Not.Contain("pure aspirin"));
    }

    [Test]
    public void FilteringBeforeCoolingLeavesAspirinInLiquid()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.FilterIn),
            Link(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn)));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.NoCrystalsAtFilter));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.Filtrate && (x.Components & PurificationComponent.Aspirin) != 0));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("dissolved"));
    }

    [Test]
    public void CoolingWithoutFilteringKeepsCrystalsMixedWithLiquid()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn),
            Link(PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn)));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedSlurry));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.DirectReceiverIn && x.Phase == PurificationPhase.CrystalSlurry));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("filter"));
    }

    [Test]
    public void DirectReceiverHasOneStepAndNoInventedSeparation()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn)));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
        Assert.That(result.Steps.Count, Is.EqualTo(1));
        Assert.That(result.Steps[0].Station, Is.EqualTo(PurificationStation.DirectReceiver));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Phase == PurificationPhase.DissolvedLiquid &&
                 (x.Components & PurificationComponent.Aspirin) != 0));
    }

    [Test]
    public void CollectingFiltrateLeavesTheCrystalsOnTheFilter()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn),
            Link(PurificationPortId.CoolOut, PurificationPortId.FilterIn),
            Link(PurificationPortId.FilterLiquidOut, PurificationPortId.AspirinProductIn)));
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.FiltrateCollected));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Outlet == PurificationPortId.FilterSolidOut && x.Phase == PurificationPhase.RetainedSolid &&
                 (x.Components & PurificationComponent.Aspirin) != 0));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.AspirinProductIn && x.Phase == PurificationPhase.Filtrate));
    }

    [Test]
    public void SendingBothFilterOutletsToProductVesselCannotIsolateAspirin()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn),
            Link(PurificationPortId.CoolOut, PurificationPortId.FilterIn),
            Link(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn),
            Link(PurificationPortId.FilterLiquidOut, PurificationPortId.AspirinProductIn)));
        Assert.That(result.Success, Is.False);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.MixedProductCollected));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.AspirinProductIn &&
                 x.Phase == PurificationPhase.RetainedSolid));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.AspirinProductIn &&
                 x.Phase == PurificationPhase.Filtrate &&
                 (x.Components & PurificationComponent.SolubleImpurity) != 0));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("both"));
    }

    [Test]
    public void FilteredLiquidSentToDirectReceiverIsFiltrateNotSlurry()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn),
            Link(PurificationPortId.CoolOut, PurificationPortId.FilterIn),
            Link(PurificationPortId.FilterLiquidOut, PurificationPortId.DirectReceiverIn)));
        Assert.That(result.Success, Is.False);
        Assert.That(result.Outcome, Is.EqualTo(PurificationOutcome.FiltrateCollected));
        Assert.That(result.Streams, Has.Some.Matches<PurificationStream>(
            x => x.Destination == PurificationPortId.DirectReceiverIn &&
                 x.Phase == PurificationPhase.Filtrate &&
                 (x.Components & PurificationComponent.SolubleImpurity) != 0));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("crystals remain on the filter"));
    }

    [Test]
    public void IncompleteRouteCannotBeEvaluated()
    {
        var route = Route(Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn));
        Assert.That(() => PurificationChainEvaluator.Evaluate(route), Throws.InvalidOperationException);
    }

    [Test]
    public void PlaybackStepsCannotBeRewrittenAfterEvaluation()
    {
        var result = PurificationChainEvaluator.Evaluate(Route(
            Link(PurificationPortId.SourceOut, PurificationPortId.CoolIn),
            Link(PurificationPortId.CoolOut, PurificationPortId.FilterIn),
            Link(PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn)));
        var editableSteps = result.Steps as IList<PurificationStep>;
        Assert.That(editableSteps, Is.Not.Null);
        Assert.That(() => editableSteps[0] = new PurificationStep(PurificationStation.DirectReceiver,
            new PurificationStream[0], "Changed"), Throws.TypeOf<NotSupportedException>());
    }
}
