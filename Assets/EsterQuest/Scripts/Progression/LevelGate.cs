using UnityEngine;

public class LevelGate : InteractableObject
{
    [Header("Gate Requirement")]
    [SerializeField] private string requiredLevelId;

    [Header("Gate References")]
    [SerializeField] private SpriteRenderer doorSprite;
    [SerializeField] private BoxCollider2D doorCollider;

    [Header("Messages")]
    [TextArea(2, 4)]
    [SerializeField]
    private string lockedMessage =
        "The door is locked.";

    [TextArea(2, 4)]
    [SerializeField]
    private string unlockedMessage =
        "The door is unlocked.";

    [Header("Temporary Visual State")]
    [SerializeField]
    private Color lockedColor =
        new Color(0.55f, 0.25f, 0.1f, 1f);

    [SerializeField]
    private Color unlockedColor =
        new Color(0.25f, 0.75f, 0.35f, 1f);

    private bool isUnlocked;

    public override string PromptText
    {
        get
        {
            return isUnlocked
                ? "The exit is open"
                : promptText;
        }
    }

    private void Start()
    {
        if (LevelProgressionManager.Instance == null)
        {
            Debug.LogError("LevelGate could not find LevelProgressionManager.");
            return;
        }

        LevelProgressionManager.Instance.OnLevelCleared += HandleLevelCleared;

        RefreshGateState();
    }

    private void OnDestroy()
    {
        if (LevelProgressionManager.Instance != null)
        {
            LevelProgressionManager.Instance.OnLevelCleared -= HandleLevelCleared;
        }
    }

    public override void Interact(InteractionUI interactionUI)
    {
        string message = isUnlocked ? unlockedMessage : lockedMessage;

        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(message);
        }
        else
        {
            interactionUI.ShowMessage(message);
        }

        Debug.Log($"{gameObject.name}: {message}");
    }

    private void HandleLevelCleared(string clearedLevelId)
    {
        if (clearedLevelId == requiredLevelId)
        {
            RefreshGateState();
        }
    }

    private void RefreshGateState()
    {
        if (LevelProgressionManager.Instance == null)
        {
            return;
        }

        bool wasUnlocked = isUnlocked;

        isUnlocked = LevelProgressionManager.Instance.IsLevelCleared(requiredLevelId);

        if (doorCollider != null)
        {
            doorCollider.enabled = !isUnlocked;
        }

        if (doorSprite != null)
        {
            doorSprite.color = isUnlocked ? unlockedColor : lockedColor;
        }

        if (!wasUnlocked && isUnlocked)
        {
            if (FeedbackPopupUI.Instance != null)
            {
                FeedbackPopupUI.Instance.ShowFeedback(
                    "Door unlocked.",
                    FeedbackPopupUI.FeedbackType.Info
                );
            }

            Debug.Log($"{gameObject.name} is unlocked.");
        }
        else
        {
            Debug.Log(
                isUnlocked
                    ? $"{gameObject.name} is unlocked."
                    : $"{gameObject.name} is locked."
            );
        }
    }
}