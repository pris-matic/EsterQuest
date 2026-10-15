using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationBenchInteractable2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D owner;
    [SerializeField] private PurificationBenchPanel2D panel;

    public void Configure(PurificationBenchController2D bench, PurificationBenchPanel2D closeUp)
    {
        owner = bench;
        panel = closeUp;
        promptText = "Press E to use the separation bench";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (owner == null || panel == null || !owner.IsActiveBay ||
            DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen) return;
        panel.Open();
    }
}
