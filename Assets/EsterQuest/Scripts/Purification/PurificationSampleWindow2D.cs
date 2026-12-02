using UnityEngine;

// A separate world point for inspecting a finished bench result.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationSampleWindow2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationBenchPanel2D panel;
    [SerializeField] private PurificationConveyorPresenter2D worldPresenter;

    public override string PromptText
    {
        get
        {
            if (worldPresenter == null) return base.PromptText;
            if (bench == null || bench.LastResult == null) return "E: check result screen";
            if (bench.RunState == PurificationBenchRunState.RecoveryCard)
                return "E: acknowledge recovery note";
            if (bench.RunState == PurificationBenchRunState.AwaitingInspection)
                return "E: inspect result";
            return "E: review result";
        }
    }

    public void Configure(PurificationBenchController2D owner)
    {
        bench = owner;
        panel = null;
        worldPresenter = null;
        promptText = "Press E to inspect the result";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public void Configure(PurificationBenchController2D owner, PurificationBenchPanel2D resultPanel)
    {
        Configure(owner);
        panel = resultPanel;
    }

    public void Configure(PurificationBenchController2D owner,
        PurificationConveyorPresenter2D presenter)
    {
        Configure(owner);
        worldPresenter = presenter;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        if (worldPresenter != null)
        {
            InspectInWorld();
            return;
        }
        if (bench.LastResult == null)
        {
            ReactionSetupReagent.Show(interactionUI,
                bench.Route.Stage == PurificationChainStage.AspirinIsolation
                    ? "The crude aspirin vial contains dissolved material. Run a route at the bench to see what separates."
                    : "The mixture contains benzoic acid and phenol in methylbenzene. Run the bench to see where each component goes.");
            return;
        }
        if (bench.RunState == PurificationBenchRunState.StepPlayback)
        {
            ReactionSetupReagent.Show(interactionUI, "Finish watching each separation step at the bench first.");
            return;
        }
        if (panel != null)
        {
            panel.Open();
            return;
        }
        if (bench.RunState == PurificationBenchRunState.AwaitingInspection)
            bench.MarkResultInspected();
        string message = bench.LastResult.Success
            ? bench.Route.Stage == PurificationChainStage.AspirinIsolation
                ? "The filter retained aspirin crystals. Collect the solid from the product vessel; purity has not been measured."
                : "The three labeled fractions reached their jars. Return to the bench to review how the aqueous compounds could be recovered."
            : FailureReason(bench.LastResult.Outcome) + " Change a switch and SEND again.";
        ReactionSetupReagent.Show(interactionUI, message);
    }

    private void InspectInWorld()
    {
        if (bench.LastResult == null)
        {
            worldPresenter.ShowWorldNotice("NO RESULT\nCHOOSE + SEND",
                "Choose the apparatus route and press SEND to observe the separation.");
            return;
        }
        if (bench.RunState == PurificationBenchRunState.StepPlayback)
        {
            worldPresenter.ShowWorldNotice("SAMPLE MOVING\nWATCH THE TRACK",
                "Watch the sample travel through the selected apparatus first.");
            return;
        }
        if (bench.RunState == PurificationBenchRunState.RecoveryCard)
            bench.AcknowledgeRecoveryCard();
        else if (bench.RunState == PurificationBenchRunState.AwaitingInspection)
            bench.MarkResultInspected();
        worldPresenter.ShowWorldInspection();
    }

    private static string FailureReason(PurificationOutcome outcome)
    {
        switch (outcome)
        {
            case PurificationOutcome.NoCrystalsAtFilter:
                return "Nothing solid stayed on the filter because the aspirin was still dissolved.";
            case PurificationOutcome.UnseparatedSlurry:
                return "Crystals and liquid reached the receiver together.";
            case PurificationOutcome.UnseparatedLiquid:
                return "The liquid reached the receiver without isolation.";
            case PurificationOutcome.FiltrateCollected:
                return "The liquid is filtrate; the desired crystals stayed on the filter.";
            case PurificationOutcome.FilterBeforeCooling:
                return "Crystals formed only after the filter; the cooled slurry still needs filtration.";
            case PurificationOutcome.MixedProductCollected:
                return "The crystals were mixed back into impurity-containing filtrate.";
            case PurificationOutcome.StrongBaseFirst:
                return "The strong first wash moved both acidic compounds into one water fraction.";
            case PurificationOutcome.WeakBaseTwice:
                return "Phenol stayed in the organic layer after two mild washes.";
            case PurificationOutcome.WrongFractionLabels:
                return "At least one jar label does not match the fraction it received.";
            case PurificationOutcome.FilterRetainsNothing:
                return "No solid was held by the filter; this method did not split the liquid mixture.";
            case PurificationOutcome.DistillationLeavesMixedResidue:
                return "The solvent left, but the two acidic compounds remained together.";
            default: return "The fractions did not reach the intended vessels.";
        }
    }
}
