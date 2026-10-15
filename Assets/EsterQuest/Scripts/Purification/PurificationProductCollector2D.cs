using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationProductCollector2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D owner;

    public void Configure(PurificationBenchController2D bench)
    {
        owner = bench;
        promptText = "Press E to collect the retained crystals";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (owner == null || !owner.IsActiveBay) return;
        if (owner.TryCollectAspirin())
            ReactionSetupReagent.Show(interactionUI,
                "Collected isolated aspirin crystals. Their purity has not been measured.");
        else
            ReactionSetupReagent.Show(interactionUI,
                "Run the sample, inspect the result, then collect the solid retained by the filter.");
    }
}
