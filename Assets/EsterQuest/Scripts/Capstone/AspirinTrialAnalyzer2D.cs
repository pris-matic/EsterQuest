using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialAnalyzer2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialModel2D onPad;
    [SerializeField] private SpriteRenderer focusArt;
    [SerializeField] private Vector2 padCenter;

    public AspirinTrialModel2D OnPad => onPad;
    public override string PromptText => "E: inspect structure on analyzer";

    public void Configure(AspirinTrialController2D controller, SpriteRenderer focus,
        Vector2 inspectionPad)
    {
        owner = controller; focusArt = focus;
        padCenter = inspectionPad;
        GetComponent<BoxCollider2D>().isTrigger = true;
        SetInteractionFocus(false);
    }

    public override void SetInteractionFocus(bool focused)
    {
        if (focusArt != null) focusArt.enabled = focused;
    }
    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (!owner.Analyze()) ui?.ShowMessage(owner.LastNotice);
    }
}
