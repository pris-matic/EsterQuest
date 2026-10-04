using UnityEngine;

public enum ProducedOutputRole
{
    Ester,
    Byproduct
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ProducedEsterSample : InteractableObject
{
    [SerializeField] private ReactionPuzzleController owner;
    [SerializeField] private string componentId;
    [SerializeField] private bool activeSample;
    [SerializeField] private ProducedOutputRole role;
    private ProducedEsterSample batchEster;

    public ReactionPuzzleController Owner => owner;
    public string ComponentId => componentId;
    public bool IsActiveSample => activeSample && gameObject.activeInHierarchy;
    public ProducedOutputRole Role => role;
    public ProducedEsterSample BatchEster => batchEster;

    public void Configure(ReactionPuzzleController puzzle, string productId)
    {
        Configure(puzzle, productId, ProducedOutputRole.Ester, null);
    }

    public void Configure(ReactionPuzzleController puzzle, string productId,
        ProducedOutputRole outputRole, ProducedEsterSample esterFromBatch)
    {
        owner = puzzle;
        componentId = productId ?? string.Empty;
        role = outputRole;
        batchEster = esterFromBatch;
        activeSample = true;
        promptText = role == ProducedOutputRole.Ester
            ? "Press E to select produced ester"
            : "Press E to select produced by-product";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public void Invalidate()
    {
        activeSample = false;
        if (PuzzleSelectionManager.Instance != null &&
            PuzzleSelectionManager.Instance.SelectedObject == this)
            PuzzleSelectionManager.Instance.ClearSelection();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (!IsActiveSample) return;
        if (PuzzleSelectionManager.Instance == null)
        {
            ShowFeedback(interactionUI, "Selection is unavailable.");
            return;
        }
        PuzzleSelectionManager.Instance.SelectObject(this);
        ShowFeedback(interactionUI, role == ProducedOutputRole.Ester
            ? "Selected the produced ester sample. I'll bring it to Senior Chemist B."
            : "Selected the produced by-product. I'll bring it to Senior Chemist B.");
    }

    private static void ShowFeedback(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else interactionUI?.ShowMessage(message);
    }
}
