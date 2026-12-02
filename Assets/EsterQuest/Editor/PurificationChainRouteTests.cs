using System;
using NUnit.Framework;

public class PurificationChainRouteTests
{
    static void Connect(PurificationChainRoute route, PurificationPortId output, PurificationPortId input)
    {
        Assert.That(route.TryConnect(output, input, out var issue), Is.True, issue);
    }

    [Test]
    public void FiniteRouteModelIsAvailableToTheBench()
    {
        Type routeType = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            routeType = assembly.GetType("PurificationChainRoute");
            if (routeType != null) break;
        }
        Assert.That(routeType, Is.Not.Null, "The Room 5 fixed-port route model is missing.");
    }

    [Test]
    public void CoolingThenFilteringAndRetainingSolidIsPhysicallyComplete()
    {
        var route = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        Connect(route, PurificationPortId.SourceOut, PurificationPortId.CoolIn);
        Connect(route, PurificationPortId.CoolOut, PurificationPortId.FilterIn);
        Connect(route, PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
    }

    [Test]
    public void DirectAndChemicallyWrongAspirinRoutesCanRun()
    {
        var direct = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        Connect(direct, PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
        Assert.That(PurificationRouteValidator.Validate(direct).IsComplete, Is.True);

        var filtrate = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        Connect(filtrate, PurificationPortId.SourceOut, PurificationPortId.CoolIn);
        Connect(filtrate, PurificationPortId.CoolOut, PurificationPortId.FilterIn);
        Connect(filtrate, PurificationPortId.FilterLiquidOut, PurificationPortId.AspirinProductIn);
        Assert.That(PurificationRouteValidator.Validate(filtrate).IsComplete, Is.True);
    }

    [Test]
    public void ExtractionIncludesFixedLinksAndNeedsTwoWashesAndThreeReceivers()
    {
        var route = new PurificationChainRoute(PurificationChainStage.Extraction);
        Assert.That(route.Links, Has.Some.Matches<PurificationLink>(x => x.Output == PurificationPortId.SourceOut && x.Input == PurificationPortId.Extraction1In));
        Assert.That(route.Links, Has.Some.Matches<PurificationLink>(x => x.Output == PurificationPortId.Extraction1OrganicOut && x.Input == PurificationPortId.Extraction2In));
        Assert.That(PurificationRouteValidator.Validate(route).Issue, Is.EqualTo(PurificationRouteIssue.MissingLink));
        Connect(route, PurificationPortId.Extraction1AqueousOut, PurificationPortId.BenzoateJarIn);
        Connect(route, PurificationPortId.Extraction2AqueousOut, PurificationPortId.PhenoxideJarIn);
        Connect(route, PurificationPortId.Extraction2OrganicOut, PurificationPortId.MethylbenzeneJarIn);
        Assert.That(PurificationRouteValidator.Validate(route).Issue, Is.EqualTo(PurificationRouteIssue.UnsetWash));
        route.SetWash(1, PurificationWash.Hydroxide);
        route.SetWash(2, PurificationWash.Bicarbonate);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True, "A strong-first route is chemically wrong but physically runnable.");
    }

    [Test]
    public void ReplacingOneJarLeavesOtherRoutesIntact()
    {
        var route = new PurificationChainRoute(PurificationChainStage.Extraction);
        Connect(route, PurificationPortId.Extraction1AqueousOut, PurificationPortId.BenzoateJarIn);
        Connect(route, PurificationPortId.Extraction2AqueousOut, PurificationPortId.PhenoxideJarIn);
        Connect(route, PurificationPortId.Extraction2OrganicOut, PurificationPortId.MethylbenzeneJarIn);
        Connect(route, PurificationPortId.Extraction1AqueousOut, PurificationPortId.PhenoxideJarIn);
        Assert.That(route.Links, Has.Some.Matches<PurificationLink>(x => x.Output == PurificationPortId.Extraction2AqueousOut && x.Input == PurificationPortId.PhenoxideJarIn));
        Assert.That(route.Links, Has.Some.Matches<PurificationLink>(x => x.Output == PurificationPortId.Extraction1AqueousOut && x.Input == PurificationPortId.PhenoxideJarIn));
        Assert.That(route.Links, Has.Some.Matches<PurificationLink>(x => x.Output == PurificationPortId.Extraction2OrganicOut && x.Input == PurificationPortId.MethylbenzeneJarIn));
    }

    [Test]
    public void IncompatibleFixedAndWrongStageLinksAreRejected()
    {
        var extraction = new PurificationChainRoute(PurificationChainStage.Extraction);
        Assert.That(extraction.TryConnect(PurificationPortId.SourceOut, PurificationPortId.Extraction1In, out var fixedIssue), Is.False);
        Assert.That(fixedIssue, Does.Contain("fixed"));
        Assert.That(extraction.TryConnect(PurificationPortId.Extraction1AqueousOut, PurificationPortId.Extraction2In, out var phaseIssue), Is.False);
        Assert.That(phaseIssue, Does.Contain("IncompatiblePort"));
        var aspirin = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        Assert.That(aspirin.TryConnect(PurificationPortId.Extraction2OrganicOut, PurificationPortId.AspirinProductIn, out var stageIssue), Is.False);
        Assert.That(stageIssue, Does.Contain("WrongStage"));
        Assert.That(aspirin.TryConnect(PurificationPortId.FilterSolidOut, PurificationPortId.DirectReceiverIn, out var solidIssue), Is.False);
        Assert.That(solidIssue, Does.Contain("IncompatiblePort"));
    }

    [Test]
    public void CycleIsRejectedAndMissingOutputIsIdentified()
    {
        var route = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        Connect(route, PurificationPortId.SourceOut, PurificationPortId.CoolIn);
        Connect(route, PurificationPortId.CoolOut, PurificationPortId.FilterIn);
        Assert.That(route.TryConnect(PurificationPortId.FilterLiquidOut, PurificationPortId.CoolIn, out var issue), Is.False);
        Assert.That(issue, Does.Contain("Cycle"));
        var validation = PurificationRouteValidator.Validate(route);
        Assert.That(validation.Issue, Is.EqualTo(PurificationRouteIssue.MissingLink));
        Assert.That(validation.MissingOutput, Is.EqualTo(PurificationPortId.FilterSolidOut));
    }

    [Test]
    public void DiagnosticMethodsDoNotDestroyExtractionChoices()
    {
        var route = new PurificationChainRoute(PurificationChainStage.Extraction);
        Connect(route, PurificationPortId.Extraction1AqueousOut, PurificationPortId.BenzoateJarIn);
        Connect(route, PurificationPortId.Extraction2AqueousOut, PurificationPortId.PhenoxideJarIn);
        Connect(route, PurificationPortId.Extraction2OrganicOut, PurificationPortId.MethylbenzeneJarIn);
        route.SetWash(1, PurificationWash.Bicarbonate);
        route.SetWash(2, PurificationWash.Hydroxide);
        route.SetSourceMethod(PurificationSourceMethod.Filter);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
        Assert.That(route.Links, Has.None.Matches<PurificationLink>(x => x.Output == PurificationPortId.Extraction1AqueousOut));
        route.SetSourceMethod(PurificationSourceMethod.Distillation);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
        route.SetSourceMethod(PurificationSourceMethod.Extraction);
        Assert.That(route.FirstWash, Is.EqualTo(PurificationWash.Bicarbonate));
        Assert.That(route.SecondWash, Is.EqualTo(PurificationWash.Hydroxide));
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
        route.Reset();
        Assert.That(PurificationRouteValidator.Validate(route).Issue, Is.EqualTo(PurificationRouteIssue.MissingLink));
    }
}
