using UnityEngine;

public sealed class PurificationResetControl2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationWorldRoute2D worldRoute;
    [SerializeField] private PurificationConveyorController2D conveyor;

    public void Configure(PurificationBenchController2D owner)
    {
        bench = owner;
        promptText = "Press E to reset the purification trial";
    }

    public void Configure(PurificationBenchController2D owner, PurificationWorldRoute2D route)
    {
        Configure(owner);
        worldRoute = route;
    }

    public void Configure(PurificationBenchController2D owner, PurificationWorldRoute2D route,
        PurificationConveyorController2D choices)
    {
        Configure(owner, route);
        conveyor = choices;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        PurificationActionButton2D.Play(gameObject);
        if (bench.IsCompleted)
        {
            ReactionSetupReagent.Show(interactionUI,
                "This station is complete. Continue through the unlocked door.");
            return;
        }
        bench.ResetTrial();
        conveyor?.ResetChoices();
        worldRoute?.ClearSelection();
    }
}
