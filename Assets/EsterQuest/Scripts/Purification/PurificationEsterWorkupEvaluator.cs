using System;
using System.Collections.Generic;

// Qualitative workup of a prepared assessment vial. Its feed contains liquid
// methyl benzoate, residual dissolved benzoic acid and water, but no excess
// methanol, acid catalyst or carrier solvent. Distillation is not universally
// unnecessary in ester workup; it is unnecessary for this particular feed.
public static class PurificationEsterWorkupEvaluator
{
    public static PurificationChainResult Evaluate(PurificationEsterWorkupChoices choices)
    {
        if (choices == null) throw new ArgumentNullException(nameof(choices));
        if (!choices.IsComplete) throw new InvalidOperationException("Set every workup lever before SEND.");

        var steps = new List<PurificationStep>();
        var streams = new List<PurificationStream>();
        PurificationComponent organic = PurificationComponent.MethylBenzoate |
            PurificationComponent.BenzoicAcid | PurificationComponent.Water;
        PurificationComponent aqueous = PurificationComponent.Water;

        Add(steps, streams, PurificationStation.WorkupPreFilter,
            choices.PreFilter == WorkupUseChoice.Use ? "The liquid passed through the pre-filter; no solid was retained." :
                "The liquid bypassed the pre-filter.",
            choices.PreFilter == WorkupUseChoice.Use ? PurificationPortId.WorkupPreFilterOut :
                PurificationPortId.WorkupPreFilterBypassOut, PurificationPortId.WorkupWashIn,
            PurificationPhase.Organic, organic);

        if (choices.Wash == WorkupWashChoice.Bicarbonate || choices.Wash == WorkupWashChoice.Hydroxide)
        {
            organic &= ~PurificationComponent.BenzoicAcid;
            aqueous = PurificationComponent.Benzoate | PurificationComponent.Water;
        }
        else if (choices.Wash == WorkupWashChoice.Water)
            aqueous = PurificationComponent.Water;

        // The strong-base setting represents prolonged contact, so some ester
        // hydrolyses; the target is reduced in yield, not erased instantly.
        bool reducedYield = choices.Wash == WorkupWashChoice.Hydroxide;
        bool selectedOrganic = choices.Outlet == WorkupOutletChoice.Organic;
        var organicStream = new PurificationStream(PurificationPortId.WorkupOrganicOut,
            selectedOrganic ? PurificationPortId.WorkupDryerIn : PurificationPortId.WorkupWasteIn,
            PurificationPhase.Organic, organic);
        var aqueousStream = new PurificationStream(PurificationPortId.WorkupAqueousOut,
            selectedOrganic ? PurificationPortId.WorkupWasteIn : PurificationPortId.WorkupDryerIn,
            PurificationPhase.Aqueous, aqueous);
        streams.Add(organicStream);
        streams.Add(aqueousStream);
        steps.Add(new PurificationStep(PurificationStation.WorkupWash,
            new[] { organicStream, aqueousStream },
            "The funnel separated a labelled organic fraction and aqueous fraction."));

        PurificationComponent product = selectedOrganic ? organic : aqueous;
        if (selectedOrganic && choices.Drying == WorkupUseChoice.Use)
            product &= ~PurificationComponent.Water;
        Add(steps, streams, PurificationStation.WorkupDrying,
            choices.Drying == WorkupUseChoice.Use
                ? "The chosen fraction crossed the drying cartridge."
                : "The chosen fraction bypassed the drying cartridge.",
            choices.Drying == WorkupUseChoice.Use ? PurificationPortId.WorkupDryerOut :
                PurificationPortId.WorkupDryerBypassOut, PurificationPortId.WorkupDistillIn,
            selectedOrganic ? PurificationPhase.Organic : PurificationPhase.Aqueous, product);

        Add(steps, streams, PurificationStation.WorkupFinalDistillation,
            choices.Distillation == WorkupUseChoice.Use
                ? "The chosen fraction passed the final distillation station."
                : "The chosen fraction bypassed final distillation.",
            choices.Distillation == WorkupUseChoice.Use ? PurificationPortId.WorkupDistillOut :
                PurificationPortId.WorkupDistillBypassOut, PurificationPortId.WorkupProductIn,
            selectedOrganic ? PurificationPhase.Organic : PurificationPhase.Aqueous, product);

        bool clean = selectedOrganic && product == PurificationComponent.MethylBenzoate;
        bool efficient = choices.PreFilter == WorkupUseChoice.Bypass &&
            choices.Distillation == WorkupUseChoice.Bypass && !reducedYield;
        PurificationOutcome outcome;
        string feedback;
        if (!selectedOrganic)
        { outcome = PurificationOutcome.EsterWrongLayer; feedback = "The collected aqueous jar does not contain the target ester."; }
        else if (reducedYield && (choices.PreFilter == WorkupUseChoice.Use ||
                                  choices.Distillation == WorkupUseChoice.Use))
        { outcome = PurificationOutcome.EsterYieldAndWaste;
          feedback = "Strong-base contact reduced ester yield, and extra stations added handling."; }
        else if (reducedYield)
        { outcome = PurificationOutcome.EsterYieldReduced; feedback = "Prolonged strong-base contact reduced ester yield."; }
        else if ((product & PurificationComponent.BenzoicAcid) != 0)
        { outcome = PurificationOutcome.EsterResidualAcid; feedback = "Residual benzoic acid remains with the ester."; }
        else if ((product & PurificationComponent.Water) != 0)
        { outcome = PurificationOutcome.EsterWet; feedback = "Water remains in the collected ester layer."; }
        else if (choices.PreFilter == WorkupUseChoice.Use && choices.Distillation == WorkupUseChoice.Use)
        { outcome = PurificationOutcome.EsterOverprocessed; feedback = "The ester is clean, but both extra stations wasted handling."; }
        else if (choices.PreFilter == WorkupUseChoice.Use)
        { outcome = PurificationOutcome.EsterUnnecessaryFilter; feedback = "The ester is clean, but pre-filtering retained no solid."; }
        else if (choices.Distillation == WorkupUseChoice.Use)
        { outcome = PurificationOutcome.EsterUnnecessaryDistillation; feedback = "The ester is clean, but this prepared sample needed no final distillation."; }
        else
        { outcome = PurificationOutcome.EsterPurified; feedback = "A dry methyl-benzoate sample was isolated efficiently."; }

        return new PurificationChainResult(outcome == PurificationOutcome.EsterPurified, outcome,
            streams, steps, feedback, product, aqueous, clean, efficient, reducedYield);
    }

    private static void Add(List<PurificationStep> steps, List<PurificationStream> all,
        PurificationStation station, string caption, PurificationPortId outlet,
        PurificationPortId destination, PurificationPhase phase, PurificationComponent components)
    {
        var stream = new PurificationStream(outlet, destination, phase, components);
        all.Add(stream);
        steps.Add(new PurificationStep(station, new[] { stream }, caption));
    }
}
