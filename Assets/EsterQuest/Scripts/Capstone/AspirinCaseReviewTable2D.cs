using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinCaseReviewTable2D : InteractableObject
{
    [SerializeField] private AspirinCaseController2D owner;
    [SerializeField] private SpriteRenderer focusIndicator;

    public override string PromptText => "E: present aspirin evidence to Mentor";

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
        if (owner != null) owner.Review();
    }
}
