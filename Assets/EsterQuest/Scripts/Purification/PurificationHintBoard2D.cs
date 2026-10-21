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
            ? "For this prepared ester vial, compare the mild bicarbonate wash with water and strong base. Keep the ester-rich organic fraction, then consider what residual water needs."
            : "The assessment vial contains liquid methyl benzoate, residual benzoic acid, and water. Which stations have a job for those contents?";
    }
}
