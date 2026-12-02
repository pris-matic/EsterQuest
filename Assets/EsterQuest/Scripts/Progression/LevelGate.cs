using UnityEngine;

public class LevelGate : InteractableObject
{
    [Header("Progression Requirement")]
    [Tooltip("The level ID required before this gate unlocks.")]
    [SerializeField] private string requiredLevelId = "room1_level1";

    [Header("Door References")]
    [SerializeField] private SpriteRenderer doorSprite;
    [SerializeField] private Collider2D doorCollider;
    [SerializeField] private Sprite openDoorArt;
    [SerializeField] private SpriteRenderer openDoorVisual;
    [SerializeField] private Sprite sealedDoorArt;
    [Tooltip("Offset of the sealed view from the closed sprite, in local coordinates.")]
    [SerializeField] private Vector2 sealedDoorOffset;
    [Tooltip("Hide the closed door when it unlocks if it has no open artwork.")]
    [SerializeField] private bool hideWhenUnlocked;

    [Header("Door Colors")]
    [SerializeField]
    private Color lockedColor =
        new Color(0.65f, 0.30f, 0.12f, 1f);

    [SerializeField]
    private Color unlockedColor =
        new Color(0.35f, 1f, 0.45f, 1f);

    [Header("Interaction Text")]
    [TextArea(2, 4)]
    [SerializeField]
    private string lockedMessage =
        "The door is locked. Complete the task first.";

    [TextArea(2, 4)]
    [SerializeField]
    private string unlockedMessage =
        "The door is unlocked.";

    private bool isUnlocked;
    private bool isSealedBehind;
    private bool isSubscribed;
    private Sprite closedDoorArt;
    private Vector3 closedDoorPosition;

    public bool IsUnlocked => isUnlocked;
    public bool IsSealedBehind => isSealedBehind;

    private void Start()
    {
        if (doorSprite != null)
        {
            closedDoorArt = doorSprite.sprite;
            closedDoorPosition = doorSprite.transform.localPosition;
        }
        SubscribeToProgression();

        if (IsRequirementComplete())
        {
            UnlockGate();
        }
        else
        {
            SetLockedVisual();
        }

        ChamberGateSeal2D.AttachIfInternalDivider(this);
    }

    private void Update()
    {
        // Bootstrap may load managers and room scenes in different frames.
        // Retry only until a valid subscription exists.
        if (!isSubscribed)
        {
            SubscribeToProgression();
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromProgression();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        string message = isSealedBehind
            ? "The door has closed behind you. Continue forward."
            : isUnlocked ? unlockedMessage : lockedMessage;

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

    private void SubscribeToProgression()
    {
        if (isSubscribed || LevelProgressionManager.Instance == null)
        {
            return;
        }

        LevelProgressionManager.Instance.OnLevelCleared += HandleLevelCleared;
        isSubscribed = true;

        Debug.Log(
            $"{gameObject.name} subscribed to LevelProgressionManager."
        );

        if (IsRequirementComplete())
        {
            UnlockGate();
        }
    }

    private void UnsubscribeFromProgression()
    {
        if (!isSubscribed || LevelProgressionManager.Instance == null)
        {
            return;
        }

        LevelProgressionManager.Instance.OnLevelCleared -= HandleLevelCleared;
        isSubscribed = false;
    }

    private void HandleLevelCleared(string clearedLevelId)
    {
        Debug.Log(
            $"{gameObject.name} received level-cleared event: {clearedLevelId}"
        );

        if (clearedLevelId == requiredLevelId)
        {
            UnlockGate();
        }
    }

    private bool IsRequirementComplete()
    {
        if (LevelProgressionManager.Instance == null)
        {
            return false;
        }

        return LevelProgressionManager.Instance.IsLevelCleared(requiredLevelId);
    }

    private void UnlockGate()
    {
        if (isUnlocked || isSealedBehind)
        {
            return;
        }

        isUnlocked = true;

        if (doorCollider != null)
        {
            doorCollider.enabled = false;
        }

        if (openDoorVisual != null)
        {
            openDoorVisual.enabled = true;
            if (doorSprite != null)
                doorSprite.enabled = false;
        }
        else if (doorSprite != null)
        {
            if (openDoorArt != null)
            {
                doorSprite.sprite = openDoorArt;
                doorSprite.color = lockedColor;
                doorSprite.enabled = true;
            }
            else
            {
                doorSprite.color = unlockedColor;
                doorSprite.enabled = !hideWhenUnlocked;
            }
        }

        Debug.Log($"{gameObject.name} is unlocked.");
    }

    public void SealBehind()
    {
        if (!isUnlocked || isSealedBehind) return;
        isSealedBehind = true;
        SetLockedVisual();
    }

    private void SetLockedVisual()
    {
        isUnlocked = false;

        if (doorCollider != null)
        {
            doorCollider.enabled = true;
        }

        if (openDoorVisual != null)
            openDoorVisual.enabled = false;

        if (doorSprite != null)
        {
            if (isSealedBehind && sealedDoorArt != null)
            {
                doorSprite.sprite = sealedDoorArt;
                doorSprite.transform.localPosition = closedDoorPosition + (Vector3)sealedDoorOffset;
            }
            else if (closedDoorArt != null)
            {
                doorSprite.sprite = closedDoorArt;
            }
            doorSprite.color = lockedColor;
            doorSprite.enabled = true;
        }
    }
}
