using UnityEngine;

public class PuzzleStation : InteractableObject
{
    [Header("Puzzle Data")]
    [SerializeField] private string levelId;

    [TextArea(2, 4)]
    [SerializeField]
    private string successMessage =
        "Correct! The laboratory task is complete.";

    [TextArea(2, 4)]
    [SerializeField]
    private string alreadyCompletedMessage =
        "This task is already complete.";

    private bool isCompleted;

    public override string PromptText
    {
        get
        {
            return isCompleted
                ? "Press E to review completed task"
                : promptText;
        }
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (isCompleted)
        {
            if (DialogueBoxUI.Instance != null)
            {
                DialogueBoxUI.Instance.ShowDialogue(successMessage);
            }
            else
            {
                interactionUI.ShowMessage(successMessage);
            }
            Debug.Log($"{gameObject.name}: {alreadyCompletedMessage}");
            return;
        }

        if (LevelProgressionManager.Instance == null)
        {
            if (DialogueBoxUI.Instance != null)
            {
                DialogueBoxUI.Instance.ShowDialogue(successMessage);
            }
            else
            {
                interactionUI.ShowMessage(successMessage);
            }
            Debug.LogError("PuzzleStation could not find LevelProgressionManager.");
            return;
        }

        isCompleted = true;

        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(successMessage);
        }
        else
        {
            interactionUI.ShowMessage(successMessage);
        }

        if (FeedbackPopupUI.Instance != null)
        {
            FeedbackPopupUI.Instance.ShowFeedback(
                "Correct!",
                FeedbackPopupUI.FeedbackType.Success
            );
        }

        Debug.Log($"{gameObject.name}: {successMessage}");

        LevelProgressionManager.Instance.CompleteLevel(levelId);
    }
}