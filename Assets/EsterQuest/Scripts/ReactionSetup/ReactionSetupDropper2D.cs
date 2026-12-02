using TMPro;
using UnityEngine;

// The source bottle and vessel dose are separate world interactions.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class ReactionSetupDropper2D : InteractableObject
{
    [SerializeField] private ReactionSetupController owner;
    [SerializeField] private TMP_Text status;
    [SerializeField] private SpriteRenderer dropperArt;

    public void Configure(ReactionSetupController controller, TMP_Text statusLabel)
    {
        if (owner != null) owner.ConfigurationChanged -= Refresh;
        owner = controller;
        status = statusLabel;
        promptText = "Press E to charge the dropper from the selected bottle";
        GetComponent<BoxCollider2D>().isTrigger = true;
        if (isActiveAndEnabled && owner != null)
            owner.ConfigurationChanged += Refresh;
        Refresh();
    }

    private void OnEnable()
    {
        if (owner != null) owner.ConfigurationChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (owner != null) owner.ConfigurationChanged -= Refresh;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (owner == null)
        { ReactionSetupReagent.Show(interactionUI, "The dropper is unavailable."); return; }
        owner.TryChargeCatalystDropper(out string reason);
        Refresh();
        ReactionSetupReagent.Show(interactionUI, reason);
    }

    private void Refresh()
    {
        bool charged = owner != null && !string.IsNullOrEmpty(owner.ChargedCatalystId);
        if (dropperArt != null)
            dropperArt.color = charged ? new Color(0.63f, 0.88f, 1f) : Color.white;
        if (status == null) return;
        status.text = !charged
            ? "DROPPER\nEMPTY"
            : "DROPPER\n" + owner.ChargedCatalystId.Replace('_', ' ').ToUpperInvariant();
    }
}
