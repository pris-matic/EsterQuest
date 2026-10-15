using UnityEngine;

public sealed class PurificationResetControl2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;

    public void Configure(PurificationBenchController2D owner)
    {
        bench = owner;
        promptText = "Press E to reset the purification trial";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        if (bench.IsCompleted)
        {
            ReactionSetupReagent.Show(interactionUI,
                "This station is complete. Continue through the unlocked door.");
            return;
        }
        bench.ResetTrial();
    }
}
