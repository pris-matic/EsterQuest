using UnityEngine;

public sealed class PurificationHintBoard2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationChainStage stage;
    [SerializeField] private string entryId;

    public void Configure(PurificationBenchController2D owner, PurificationChainStage kind, string journalId)
    {
        bench = owner;
        stage = kind;
        entryId = journalId;
        promptText = "Press E to read a purification clue";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        bool deeper = bench.FailedAttempts >= 2;
        string message = stage == PurificationChainStage.AspirinIsolation
            ? deeper
                ? "If the cooled sample shows crystals, they are the solid. A filter retains that solid while the liquid becomes filtrate."
                : "A filter separates an existing solid from a liquid. What must happen before a dissolved substance can be retained?"
            : deeper
                ? "A strong base can move both acidic compounds into the same water fraction. Compare a milder wash before the stronger one."
                : "The two acids do not respond equally to a mild base. Water and organic solvent form different layers; follow each layer.";
        ReactionSetupReagent.Show(interactionUI, message);
        JournalManager.Instance?.AddDiscovery(entryId);
    }
}
