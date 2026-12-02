using UnityEngine;

public sealed class PurificationHintBoard2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationChainStage stage;
    [SerializeField] private string entryId;

    public override string PromptText => "Press E to view hint drawing";

    public void Configure(PurificationBenchController2D owner, PurificationChainStage kind, string journalId)
    {
        bench = owner;
        stage = kind;
        entryId = journalId;
        promptText = "Press E to view hint drawing";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        bool followUp = bench.FailedAttempts >= 2;
        string imageKey = entryId + (followUp ? "_repeat" : string.Empty);
        bool shown = RoomHintImageUI.TryShow(imageKey);
        if (!shown)
            Debug.LogError($"Room hint image is missing: {imageKey}", this);
        JournalManager journal = JournalManager.Instance;
        journal?.AddDiscovery(entryId);
        if (followUp && shown) journal?.MarkFollowUpSeen(entryId);
    }

    public static string ConceptClueFor(PurificationChainStage stage, int failedAttempts)
    {
        if (stage == PurificationChainStage.AspirinIsolation)
            return failedAttempts >= 2
                ? "Cooling can form visible crystals from this liquid sample. Filtration then separates those crystals from the liquid; the two outlets carry different fractions."
                : "A filter retains a solid already present in the feed. Dissolved material passes through with the liquid.";

        return failedAttempts >= 2
            ? "A mild bicarbonate wash can transfer residual acid into the aqueous fraction. A separated organic fraction may still contain traces of water."
            : "This prepared vial contains liquid methyl benzoate, residual benzoic acid, and water. Each station changes or separates a different part of that feed.";
    }
}
