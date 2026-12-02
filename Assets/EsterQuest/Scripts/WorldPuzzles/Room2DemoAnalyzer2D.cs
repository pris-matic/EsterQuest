public sealed class Room2DemoAnalyzer2D : InteractableObject
{
    public override string PromptText => "Press E to inspect";

    public override void Interact(InteractionUI interactionUI)
    {
        InkDialogueController.Instance?.StartDialogue("Player", "room2_demo_analyzer");
    }
}
