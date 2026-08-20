using UnityEngine;

public class InteractableObject : MonoBehaviour, IInteractable
{
    [Header("Interaction Text")]
    [SerializeField] private string promptText = "Press E to interact";

    [TextArea(2, 5)]
    [SerializeField] private string interactionMessage = "This is a test object.";

    public string PromptText => promptText;

    public virtual void Interact(InteractionUI interactionUI)
    {
        interactionUI.ShowMessage(interactionMessage);
        Debug.Log($"{gameObject.name}: {interactionMessage}");
    }
}