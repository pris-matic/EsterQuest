using UnityEngine;

public sealed class ReactionSlot : InteractableObject
{
    [SerializeField] private ReactionPuzzleController controller;
    [SerializeField] private string slotId;
    private ReactionComponentToken occupant;

    public string SlotId => slotId;
    public ReactionComponentToken Occupant
    {
        get => occupant;
        internal set
        {
            occupant = value;
            promptText = value == null
                ? "Press E to place selected component"
                : "Press E to select or replace placed component";
        }
    }

    public void Configure(ReactionPuzzleController owner, string id)
    {
        controller = owner;
        slotId = id?.Trim() ?? string.Empty;
        promptText = "Press E to place selected component";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        ReactionComponentToken selected =
            PuzzleSelectionManager.Instance?.SelectedObject as
                ReactionComponentToken;
        if (selected == null)
        {
            if (Occupant != null)
            {
                Occupant.Interact(interactionUI);
            }
            else
            {
                Show(interactionUI, "Select a labelled component first.");
            }
            return;
        }

        if (controller != null && controller.PlaceToken(selected, this))
        {
            PuzzleSelectionManager.Instance.ClearSelection();
            Show(interactionUI, $"Placed {selected.ComponentId}.");
        }
        else
        {
            string reason = controller != null
                ? controller.LastPlacementFeedback : null;
            Show(interactionUI, string.IsNullOrWhiteSpace(reason)
                ? "This slot cannot accept that action." : reason);
        }
    }

    private static void Show(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else
            interactionUI?.ShowMessage(message);
    }
}
