using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinCaseReviewTable2D : InteractableObject
{
    [SerializeField] private AspirinCaseController2D owner;
    [SerializeField] private SpriteRenderer focusIndicator;

    public override string PromptText => owner != null && owner.IsComplete
        ? "E: review completed aspirin case"
        : "E: present aspirin evidence to Mentor";

    public void Configure(AspirinCaseController2D caseOwner)
    {
        owner = caseOwner;
        focusIndicator = transform.Find("FocusArtSlot")?.GetComponent<SpriteRenderer>();
        GetComponent<BoxCollider2D>().isTrigger = true;
        SetInteractionFocus(false);
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        if (focusIndicator != null) focusIndicator.enabled = hasFocus;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (owner == null) return;
        if (owner.IsComplete)
        {
            interactionUI?.ShowMessage(
                "Case complete. Mentor accepted the aspirin evidence; review the journal any time.");
            return;
        }
        owner.Review();
    }
}
