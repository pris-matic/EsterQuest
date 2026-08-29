using UnityEngine;

public interface IInteractable
{
    string PromptText { get; }
    void Interact(InteractionUI interactionUI);
}
