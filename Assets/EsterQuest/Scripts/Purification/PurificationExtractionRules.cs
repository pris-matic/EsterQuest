using System;

public static class PurificationExtractionRules
{
    public static PurificationChainResult Evaluate(PurificationChainRoute route)
    {
        if (route == null) throw new ArgumentNullException(nameof(route));
        if (route.Stage != PurificationChainStage.Extraction)
            throw new ArgumentException("The extraction rules require the extraction bay.", nameof(route));
        if (route.SourceMethod == PurificationSourceMethod.Filter) return EvaluateFilter();
        if (route.SourceMethod == PurificationSourceMethod.Distillation) return EvaluateDistillation();

        var organic = PurificationComponent.BenzoicAcid | PurificationComponent.Phenol |
                      PurificationComponent.Methylbenzene;
        var firstAqueous = Extract(route.FirstWash, ref organic);
        var firstAqueousStream = new PurificationStream(PurificationPortId.Extraction1AqueousOut,
            Destination(route, PurificationPortId.Extraction1AqueousOut),
            PurificationPhase.Aqueous, firstAqueous);
        var firstOrganicStream = new PurificationStream(PurificationPortId.Extraction1OrganicOut,
            PurificationPortId.Extraction2In, PurificationPhase.Organic, organic);
        var firstStep = new PurificationStep(PurificationStation.ExtractionPass1,
            new [] { firstAqueousStream, firstOrganicStream },
            "Pass 1: " + Describe(firstAqueous) + " enters the water layer; " +
            Describe(organic) + " remains in the organic layer.");

        var secondAqueous = Extract(route.SecondWash, ref organic);
        var secondAqueousStream = new PurificationStream(PurificationPortId.Extraction2AqueousOut,
            Destination(route, PurificationPortId.Extraction2AqueousOut),
            PurificationPhase.Aqueous, secondAqueous);
        var finalOrganicStream = new PurificationStream(PurificationPortId.Extraction2OrganicOut,
            Destination(route, PurificationPortId.Extraction2OrganicOut),
            PurificationPhase.Organic, organic);
        var secondStep = new PurificationStep(PurificationStation.ExtractionPass2,
            new [] { firstAqueousStream, secondAqueousStream, finalOrganicStream },
            "Pass 2: " + Describe(secondAqueous) + " enters the water layer; " +
            Describe(organic) + " remains in the organic layer.");
        var finalStreams = new [] { firstAqueousStream, secondAqueousStream, finalOrganicStream };
        var steps = new [] { firstStep, secondStep };

        if (route.FirstWash == PurificationWash.Hydroxide)
            return new PurificationChainResult(false, PurificationOutcome.StrongBaseFirst,
                finalStreams, steps,
                "Strong base first moved benzoate and phenoxide together into the first aqueous fraction. They are not separated.");
        if (route.SecondWash == PurificationWash.Bicarbonate)
            return new PurificationChainResult(false, PurificationOutcome.WeakBaseTwice,
                finalStreams, steps,
                "Bicarbonate again leaves phenol with methylbenzene in the organic fraction. A stronger base is needed for phenol.");
        if (firstAqueousStream.Destination != PurificationPortId.BenzoateJarIn ||
            secondAqueousStream.Destination != PurificationPortId.PhenoxideJarIn ||
            finalOrganicStream.Destination != PurificationPortId.MethylbenzeneJarIn)
            return new PurificationChainResult(false, PurificationOutcome.WrongFractionLabels,
                finalStreams, steps,
                "The chemistry separated three fractions, but a jar label does not match its actual contents. Check which outlet feeds each jar.");
        return new PurificationChainResult(true, PurificationOutcome.ThreeFractionsRouted,
            finalStreams, steps,
            "Three labeled fractions are routed: aqueous benzoate, aqueous phenoxide, and methylbenzene-rich organic liquid. Later recovery still needs further steps.");
    }

    private static PurificationChainResult EvaluateFilter()
    {
        var streams = new [] {
            new PurificationStream(PurificationPortId.FilterSolidOut, PurificationPortId.DiagnosticIn,
                PurificationPhase.RetainedSolid, PurificationComponent.None),
            new PurificationStream(PurificationPortId.FilterLiquidOut, PurificationPortId.DiagnosticIn,
                PurificationPhase.Filtrate, PurificationComponent.BenzoicAcid |
                    PurificationComponent.Phenol | PurificationComponent.Methylbenzene)
        };
        return new PurificationChainResult(false, PurificationOutcome.FilterRetainsNothing,
            streams, new [] { new PurificationStep(PurificationStation.DiagnosticFilter, streams,
                "No suspended solid is retained; benzoic acid, phenol, and methylbenzene pass through together.") },
            "Filtering this dissolved mixture leaves no useful retained solid. All three components remain together in the filtrate.");
    }

    private static PurificationChainResult EvaluateDistillation()
    {
        var streams = new [] {
            new PurificationStream(PurificationPortId.SourceOut, PurificationPortId.DiagnosticIn,
                PurificationPhase.Organic, PurificationComponent.Methylbenzene),
            new PurificationStream(PurificationPortId.DistillationIn, PurificationPortId.DiagnosticIn,
                PurificationPhase.MixedResidue, PurificationComponent.BenzoicAcid | PurificationComponent.Phenol)
        };
        return new PurificationChainResult(false, PurificationOutcome.DistillationLeavesMixedResidue,
            streams, new [] { new PurificationStep(PurificationStation.Distillation, streams,
                "A methylbenzene-rich stream leaves; benzoic acid and phenol remain mixed in the residue.") },
            "Distillation separates much of the solvent, but benzoic acid and phenol remain together. It does not route three fractions.");
    }

    private static PurificationComponent Extract(PurificationWash wash, ref PurificationComponent organic)
    {
        var aqueous = PurificationComponent.None;
        if ((organic & PurificationComponent.BenzoicAcid) != 0 &&
            (wash == PurificationWash.Bicarbonate || wash == PurificationWash.Hydroxide))
        {
            organic &= ~PurificationComponent.BenzoicAcid;
            aqueous |= PurificationComponent.Benzoate;
        }
        if ((organic & PurificationComponent.Phenol) != 0 && wash == PurificationWash.Hydroxide)
        {
            organic &= ~PurificationComponent.Phenol;
            aqueous |= PurificationComponent.Phenoxide;
        }
        return aqueous;
    }

    private static PurificationPortId Destination(PurificationChainRoute route, PurificationPortId output)
    {
        foreach (var link in route.Links) if (link.Output == output) return link.Input;
        throw new InvalidOperationException("Missing extraction fraction link from " + output);
    }

    private static string Describe(PurificationComponent components)
    {
        if (components == PurificationComponent.None) return "no tracked compound";
        var names = new System.Collections.Generic.List<string>();
        if ((components & PurificationComponent.BenzoicAcid) != 0) names.Add("benzoic acid");
        if ((components & PurificationComponent.Phenol) != 0) names.Add("phenol");
        if ((components & PurificationComponent.Methylbenzene) != 0) names.Add("methylbenzene");
        if ((components & PurificationComponent.Benzoate) != 0) names.Add("benzoate");
        if ((components & PurificationComponent.Phenoxide) != 0) names.Add("phenoxide");
        return string.Join(" and ", names.ToArray());
    }
}
