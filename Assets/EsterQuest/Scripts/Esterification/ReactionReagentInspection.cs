using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ReactionReagentInspection : InteractableObject
{
    [SerializeField] private Sprite closeUp;
    [SerializeField, TextArea] private string thought;

    public void Configure(Sprite jar, string playerThought)
    {
        closeUp = jar;
        thought = playerThought;
        promptText = "E Inspect";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerInspection(closeUp, thought, dimBackground: true);
        else
            interactionUI?.ShowMessage(thought);
    }
}
