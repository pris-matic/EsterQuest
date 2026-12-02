using UnityEngine;

public class InteractableObject : MonoBehaviour, IInteractable
{
    [Header("Interaction Text")]
    [SerializeField] protected string promptText = "Press E to interact";

    [TextArea(2, 5)]
    [SerializeField]
    protected string interactionMessage =
        "This is an interactable object.";

    [Tooltip("Optional player thought shown on the first inspection of the hint image.")]
    [SerializeField, TextArea(2, 3)] private string firstReadThought;

    [Header("Journal")]
    [Tooltip("Optional Discovery entry ID to unlock when this object is inspected.")]
    [SerializeField] protected string journalEntryId;

    public virtual string PromptText =>
        RoomHintCatalog.Load()?.Find(journalEntryId) != null
            ? "Press E to view hint drawing"
            : promptText;

    public virtual void SetInteractionFocus(bool hasFocus)
    {
    }

    public virtual void Interact(InteractionUI interactionUI)
    {
        string thought = JournalManager.Instance?.IsEntryUnlocked(journalEntryId) == true
            ? null : firstReadThought;
        DialogueBoxUI dialogue = DialogueBoxUI.Instance;
        if (dialogue != null && !dialogue.IsOpen && !string.IsNullOrWhiteSpace(thought))
        {
            Sprite drawing = RoomHintCatalog.Load()?.Find(journalEntryId);
            if (drawing != null)
            {
                dialogue.ShowPlayerInspection(drawing, thought, landscape: true);
                if (dialogue.IsOpen)
                {
                    UnlockJournalDiscovery();
                    return;
                }
            }
        }

        if (RoomHintImageUI.TryShow(journalEntryId))
        {
            UnlockJournalDiscovery();
            return;
        }

        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(interactionMessage);
        }
        else
        {
            interactionUI.ShowMessage(interactionMessage);
        }

        Debug.Log($"{gameObject.name}: {interactionMessage}");

        UnlockJournalDiscovery();
    }

    protected void UnlockJournalDiscovery()
    {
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
