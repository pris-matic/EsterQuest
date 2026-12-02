using System;
using System.Collections.Generic;

public static class PurificationChainEvaluator
{
    public static PurificationChainResult Evaluate(PurificationChainRoute route)
    {
        if (route == null) throw new ArgumentNullException(nameof(route));
        if (!PurificationRouteValidator.Validate(route).IsComplete)
            throw new InvalidOperationException("Connect the complete physical route before sending the sample.");
        if (route.Stage == PurificationChainStage.Extraction)
            return PurificationExtractionRules.Evaluate(route);
        return EvaluateAspirin(route);
    }

    private static PurificationChainResult EvaluateAspirin(PurificationChainRoute route)
    {
        const PurificationComponent crude = PurificationComponent.Aspirin | PurificationComponent.SolubleImpurity;
        var steps = new List<PurificationStep>();
        PurificationStream[] streams = new PurificationStream[0];
        bool cooled = false;
        bool filtered = false;
        bool filteredBeforeCooling = false;
        var outlet = PurificationPortId.SourceOut;
        for (int stationCount = 0; stationCount < 4; stationCount++)
        {
            var destination = Destination(route, outlet);
            if (destination == PurificationPortId.CoolIn)
            {
                cooled = true;
                streams = new [] { new PurificationStream(PurificationPortId.CoolOut,
                    Destination(route, PurificationPortId.CoolOut), PurificationPhase.CrystalSlurry, crude) };
                steps.Add(new PurificationStep(PurificationStation.Cooling, streams,
                    "Cooling forms visible aspirin crystals, still suspended in liquid with soluble material."));
                outlet = PurificationPortId.CoolOut;
                continue;
            }
            if (destination == PurificationPortId.FilterIn)
            {
                if (!cooled) filteredBeforeCooling = true;
                filtered = true;
                var solidDestination = HasDestination(route, PurificationPortId.FilterSolidOut)
                    ? Destination(route, PurificationPortId.FilterSolidOut) : PurificationPortId.DiagnosticIn;
                var liquidDestination = HasDestination(route, PurificationPortId.FilterLiquidOut)
                    ? Destination(route, PurificationPortId.FilterLiquidOut) : PurificationPortId.DiagnosticIn;
                streams = cooled
                    ? new [] {
                        new PurificationStream(PurificationPortId.FilterSolidOut, solidDestination,
                            PurificationPhase.RetainedSolid, PurificationComponent.Aspirin),
                        new PurificationStream(PurificationPortId.FilterLiquidOut, liquidDestination,
                            PurificationPhase.Filtrate, PurificationComponent.SolubleImpurity) }
                    : new [] {
                        new PurificationStream(PurificationPortId.FilterSolidOut, solidDestination,
                            PurificationPhase.RetainedSolid, PurificationComponent.None),
                        new PurificationStream(PurificationPortId.FilterLiquidOut, liquidDestination,
                            PurificationPhase.Filtrate, crude) };
                steps.Add(new PurificationStep(PurificationStation.Filtering, streams,
                    cooled
                        ? "The filter retains aspirin crystals; liquid and most soluble material pass through."
                        : "No crystals formed yet. Dissolved aspirin passes through with the liquid."));
                outlet = HasDestination(route, PurificationPortId.FilterSolidOut)
                    ? PurificationPortId.FilterSolidOut : PurificationPortId.FilterLiquidOut;
                continue;
            }
            if (destination == PurificationPortId.DirectReceiverIn)
            {
                if (filteredBeforeCooling && cooled)
                    return new PurificationChainResult(false, PurificationOutcome.FilterBeforeCooling,
                        streams, steps.ToArray(),
                        "Crystals formed after the filter. The resulting slurry reached the receiver without being filtered again, so aspirin crystals are not isolated.");
                if (filtered && cooled)
                    return new PurificationChainResult(false, PurificationOutcome.FiltrateCollected,
                        streams, steps.ToArray(),
                        "The receiver collected liquid filtrate; aspirin crystals remain on the filter.");
                if (filtered)
                    return new PurificationChainResult(false, PurificationOutcome.NoCrystalsAtFilter,
                        streams, steps.ToArray(),
                        "The receiver collected filtrate with dissolved aspirin; no crystals formed on the filter.");
                if (outlet == PurificationPortId.SourceOut || outlet == PurificationPortId.CoolOut)
                {
                    streams = new [] { new PurificationStream(outlet, destination,
                        cooled ? PurificationPhase.CrystalSlurry : PurificationPhase.DissolvedLiquid, crude) };
                    steps.Add(new PurificationStep(PurificationStation.DirectReceiver, streams,
                        cooled ? "Crystals and liquid enter the receiver together; nothing separates them."
                            : "The crude liquid enters the receiver without cooling or separation."));
                }
                return new PurificationChainResult(false,
                    cooled ? PurificationOutcome.UnseparatedSlurry : PurificationOutcome.UnseparatedLiquid,
                    streams, steps.ToArray(),
                    cooled ? "Crystals remain mixed with liquid. Filter the slurry to isolate them."
                        : "The uncooled liquid still contains dissolved aspirin and soluble material.");
            }
            if (destination == PurificationPortId.AspirinProductIn)
            {
                if (!filtered || !cooled)
                    return new PurificationChainResult(false, PurificationOutcome.NoCrystalsAtFilter,
                        streams, steps.ToArray(), "The filter has no crystals: aspirin was still dissolved in the liquid.");
                if (HasDestination(route, PurificationPortId.FilterSolidOut) &&
                    Destination(route, PurificationPortId.FilterSolidOut) == PurificationPortId.AspirinProductIn &&
                    HasDestination(route, PurificationPortId.FilterLiquidOut) &&
                    Destination(route, PurificationPortId.FilterLiquidOut) == PurificationPortId.AspirinProductIn)
                    return new PurificationChainResult(false, PurificationOutcome.MixedProductCollected,
                        streams, steps.ToArray(),
                        "Both filter outlets entered the product vessel: the crystals mixed with impurity-containing filtrate again.");
                if (outlet == PurificationPortId.FilterLiquidOut)
                    return new PurificationChainResult(false, PurificationOutcome.FiltrateCollected,
                        streams, steps.ToArray(), "The vessel collected liquid filtrate; aspirin crystals remain on the filter.");
                return new PurificationChainResult(true, PurificationOutcome.AspirinIsolated,
                    streams, steps.ToArray(),
                    "Collected isolated aspirin crystals from the filter. Most soluble material left with the filtrate; isolation does not establish purity.");
            }
            throw new InvalidOperationException("A physically complete route reached an unknown station input.");
        }
        throw new InvalidOperationException("The aspirin route contains too many station visits.");
    }

    private static bool HasDestination(PurificationChainRoute route, PurificationPortId output)
    {
        foreach (var link in route.Links) if (link.Output == output) return true;
        return false;
    }

    private static PurificationPortId Destination(PurificationChainRoute route, PurificationPortId output)
    {
        foreach (var link in route.Links) if (link.Output == output) return link.Input;
        throw new InvalidOperationException("Missing route link from " + output);
    }
}
