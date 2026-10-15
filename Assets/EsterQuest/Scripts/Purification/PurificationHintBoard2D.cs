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
        ReactionSetupReagent.Show(interactionUI,
            ConceptClueFor(stage, bench.FailedAttempts));
        JournalManager.Instance?.AddDiscovery(entryId);
    }

    public static string ConceptClueFor(PurificationChainStage stage, int failedAttempts)
    {
        if (stage == PurificationChainStage.AspirinIsolation)
            return failedAttempts >= 2
                ? "Cooling lets aspirin form visible solid crystals. A filter retains those crystals while liquid becomes filtrate; inspect which fraction holds the aspirin."
                : "A filter retains a solid, but dissolved material passes through with liquid. What must change before aspirin can be held by the filter?";

        return failedAttempts >= 2
            ? "Bicarbonate can move benzoic acid into the aqueous layer as benzoate. Hydroxide can move phenol as phenoxide too. Neutral methylbenzene stays organic. Compare what each wash removes."
            : "Benzoic acid and phenol respond differently to a mild base. Track what moves into the aqueous layer and what remains in the organic layer.";
    }
}
