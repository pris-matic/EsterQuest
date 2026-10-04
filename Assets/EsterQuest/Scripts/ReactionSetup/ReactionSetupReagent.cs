using UnityEngine;

// A labelled bottle is selected like the samples in the Functional Group Hall.
// It cannot be confused with either of the rail-mounted, push-only channels.
public sealed class ReactionSetupReagent : InteractableObject
{
    [SerializeField] private string reagentId;
    [SerializeField] private string displayName;

    public string ReagentId => reagentId;
    public string DisplayName => displayName;

    public void Configure(string id, string label)
    {
        reagentId = id;
        displayName = label;
        promptText = "Press E to select " + displayName;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (PuzzleSelectionManager.Instance == null)
        {
            Show(interactionUI, "The reagent shelf is unavailable.");
            return;
        }

        PuzzleSelectionManager.Instance.SelectObject(this);
        Show(interactionUI, "Selected " + displayName + ". Choose a labelled flask port.");
    }

    internal static void Show(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else
            interactionUI?.ShowMessage(message);
    }
}
