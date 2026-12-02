using System;
using NUnit.Framework;

public class PurificationConveyorChoicesTests
{
    private static bool Has(PurificationChainRoute route, PurificationPortId output, PurificationPortId input)
    {
        foreach (PurificationLink link in route.Links)
            if (link.Output == output && link.Input == input) return true;
        return false;
    }

    [Test]
    public void ConveyorChoiceModelExists()
    {
        Type choices = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            choices = assembly.GetType("PurificationConveyorChoices");
            if (choices != null) break;
        }
        Assert.That(choices, Is.Not.Null, "Room 5 needs a finite choice model for its world switches.");
    }

    [Test]
    public void FilterThenCoolExplainsThatCrystalsFormAfterTheFilter()
    {
        var route = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
        Assert.That(route.TryConnect(PurificationPortId.SourceOut, PurificationPortId.FilterIn, out _), Is.True);
        Assert.That(route.TryConnect(PurificationPortId.FilterLiquidOut, PurificationPortId.CoolIn, out _), Is.True);
        Assert.That(route.TryConnect(PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn, out _), Is.True);

        var result = PurificationChainEvaluator.Evaluate(route);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Outcome.ToString(), Is.EqualTo("FilterBeforeCooling"));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Contain("after the filter"));
        Assert.That(result.Feedback.ToLowerInvariant(), Does.Not.Contain("remain on the filter"));
    }

    [Test]
    public void AspirinSuccessProjectsThreeLinks()
    {
        var choices = new PurificationConveyorChoices(PurificationChainStage.AspirinIsolation);
        choices.SetFeed(AspirinFeedChoice.Cool);
        choices.SetCoolOutlet(AspirinCoolChoice.Filter);
        choices.SetFilterOutlet(AspirinFilterChoice.SolidToProduct);
        var route = choices.BuildRoute(PurificationWash.None, PurificationWash.None,
            PurificationSourceMethod.Extraction);
        Assert.That(route.Links.Count, Is.EqualTo(3));
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
        Assert.That(PurificationChainEvaluator.Evaluate(route).Outcome,
            Is.EqualTo(PurificationOutcome.AspirinIsolated));
    }

    [Test]
    public void FilterFirstTerminatesAtReceiverWithoutCycleOrStaleLinks()
    {
        var choices = new PurificationConveyorChoices(PurificationChainStage.AspirinIsolation);
        choices.SetFeed(AspirinFeedChoice.Cool);
        choices.SetCoolOutlet(AspirinCoolChoice.Filter);
        choices.SetFilterOutlet(AspirinFilterChoice.SolidToProduct);
        choices.BuildRoute(PurificationWash.None, PurificationWash.None,
            PurificationSourceMethod.Extraction);

        choices.SetFeed(AspirinFeedChoice.Filter);
        choices.SetFilterOutlet(AspirinFilterChoice.FiltrateToCool);
        var route = choices.BuildRoute(PurificationWash.None, PurificationWash.None,
            PurificationSourceMethod.Extraction);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
        Assert.That(Has(route, PurificationPortId.CoolOut, PurificationPortId.FilterIn), Is.False);
        Assert.That(Has(route, PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn), Is.True);
        Assert.That(PurificationChainEvaluator.Evaluate(route).Outcome,
            Is.EqualTo(PurificationOutcome.FilterBeforeCooling));
    }

    [Test]
    public void SwitchingFromFilterFirstBackToCoolRequiresAUsableFilterOutlet()
    {
        var choices = new PurificationConveyorChoices(PurificationChainStage.AspirinIsolation);
        choices.SetFeed(AspirinFeedChoice.Filter);
        choices.SetFilterOutlet(AspirinFilterChoice.FiltrateToCool);

        choices.SetFeed(AspirinFeedChoice.Cool);
        choices.SetCoolOutlet(AspirinCoolChoice.Filter);
        var route = choices.BuildRoute(PurificationWash.None, PurificationWash.None,
            PurificationSourceMethod.Extraction);

        Assert.That(choices.FirstMissing(route),
            Is.EqualTo(PurificationConveyorControlId.FilterOutlet),
            "SEND must name the filter switch after its old filter-first branch becomes unusable.");
        choices.SetFilterOutlet(AspirinFilterChoice.SolidToProduct);
        route = choices.BuildRoute(PurificationWash.None, PurificationWash.None,
            PurificationSourceMethod.Extraction);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
    }

    [Test]
    public void InactiveAspirinSelectorsAreNotMissing()
    {
        var choices = new PurificationConveyorChoices(PurificationChainStage.AspirinIsolation);
        choices.SetFeed(AspirinFeedChoice.Direct);
        var route = choices.BuildRoute(PurificationWash.None, PurificationWash.None,
            PurificationSourceMethod.Extraction);
        Assert.That(route.Links.Count, Is.EqualTo(1));
        Assert.That(choices.FirstMissing(route), Is.Null);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
    }

    [Test]
    public void DuplicateJarChoicesRemainRunnable()
    {
        var choices = new PurificationConveyorChoices(PurificationChainStage.Extraction);
        choices.SetFractionJar(PurificationPortId.Extraction1AqueousOut, FractionJarChoice.A);
        choices.SetFractionJar(PurificationPortId.Extraction2AqueousOut, FractionJarChoice.A);
        choices.SetFractionJar(PurificationPortId.Extraction2OrganicOut, FractionJarChoice.C);
        var route = choices.BuildRoute(PurificationWash.Bicarbonate,
            PurificationWash.Hydroxide, PurificationSourceMethod.Extraction);
        Assert.That(PurificationRouteValidator.Validate(route).IsComplete, Is.True);
        Assert.That(PurificationChainEvaluator.Evaluate(route).Outcome,
            Is.EqualTo(PurificationOutcome.WrongFractionLabels));
    }

    [Test]
    public void DiagnosticMethodRetainsExtractionChoices()
    {
        var choices = new PurificationConveyorChoices(PurificationChainStage.Extraction);
        choices.SetFractionJar(PurificationPortId.Extraction1AqueousOut, FractionJarChoice.A);
        choices.SetFractionJar(PurificationPortId.Extraction2AqueousOut, FractionJarChoice.B);
        choices.SetFractionJar(PurificationPortId.Extraction2OrganicOut, FractionJarChoice.C);
        var diagnostic = choices.BuildRoute(PurificationWash.Bicarbonate,
            PurificationWash.Hydroxide, PurificationSourceMethod.Filter);
        Assert.That(PurificationRouteValidator.Validate(diagnostic).IsComplete, Is.True);
        Assert.That(choices.FirstMissing(diagnostic), Is.Null);
        var restored = choices.BuildRoute(PurificationWash.Bicarbonate,
            PurificationWash.Hydroxide, PurificationSourceMethod.Extraction);
        Assert.That(Has(restored, PurificationPortId.Extraction1AqueousOut,
            PurificationPortId.BenzoateJarIn), Is.True);
    }
}
