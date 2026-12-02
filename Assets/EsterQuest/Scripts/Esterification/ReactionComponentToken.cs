using UnityEngine;

public sealed class ReactionComponentToken : InteractableObject
{
    [SerializeField] private ReactionPuzzleController controller;
    [SerializeField] private string componentId;
    [SerializeField] private Vector3 homePosition;

    public string ComponentId => componentId;
    public Vector3 HomePosition => homePosition;

    public void Configure(ReactionPuzzleController owner, string id)
    {
        controller = owner;
        componentId = id?.Trim() ?? string.Empty;
        homePosition = transform.position;
        promptText = "Press E to select " + componentId;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (controller != null && controller.IsSolved)
        {
            Show(interactionUI, "This reaction model is complete.");
            return;
        }

        if (PuzzleSelectionManager.Instance != null)
        {
            PuzzleSelectionManager.Instance.SelectObject(this);
            GameAudioController.PlayCue(GameAudioController.Cue.Interaction);
            Show(interactionUI, $"Selected {componentId}. Choose a slot.");
        }
        else
        {
            Show(interactionUI, "Selection is unavailable.");
        }
    }

    private static void Show(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else
            interactionUI?.ShowMessage(message);
    }

    public void ResetToHome()
    {
        transform.position = homePosition;
    }
}
