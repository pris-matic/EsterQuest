using UnityEngine;

public class InteractableObject : MonoBehaviour, IInteractable
{
    [Header("Interaction Text")]
    [SerializeField] protected string promptText = "Press E to interact";

    [TextArea(2, 5)]
    [SerializeField]
    protected string interactionMessage =
        "This is an interactable object.";

    [Header("Journal")]
    [Tooltip("Optional Discovery entry ID to unlock when this object is inspected.")]
    [SerializeField] private string journalEntryId;

    public virtual string PromptText => promptText;

    public virtual void SetInteractionFocus(bool hasFocus)
    {
    }

    public virtual void Interact(InteractionUI interactionUI)
    {
        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(interactionMessage);
        }
        else
        {
            interactionUI.ShowMessage(interactionMessage);
        }

        Debug.Log($"{gameObject.name}: {interactionMessage}");

        if (!string.IsNullOrWhiteSpace(journalEntryId))
        {
            if (JournalManager.Instance != null)
            {
                JournalManager.Instance.AddDiscovery(journalEntryId);
            }
            else
            {
                Debug.LogWarning(
                    "JournalManager is missing. Discovery could not be unlocked."
                );
            }
        }
    }
}
