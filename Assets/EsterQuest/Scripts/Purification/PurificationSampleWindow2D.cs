using UnityEngine;

// A separate world point for inspecting a finished bench result.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationSampleWindow2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;

    public void Configure(PurificationBenchController2D owner)
    {
        bench = owner;
        promptText = "Press E to inspect the result";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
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
        if (bench.RunState == PurificationBenchRunState.AwaitingInspection)
            bench.MarkResultInspected();
        string message = bench.LastResult.Success
            ? bench.Route.Stage == PurificationChainStage.AspirinIsolation
                ? "The filter retained aspirin crystals. Collect the solid from the product vessel; purity has not been measured."
                : "The three labeled fractions reached their jars. Return to the bench to review how the aqueous compounds could be recovered."
            : FailureReason(bench.LastResult.Outcome) + " Reset the bench to try another route.";
        ReactionSetupReagent.Show(interactionUI, message);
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
