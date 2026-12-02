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
    private Sprite closeUp;
    private SpriteRenderer jarRenderer;
    private SpriteRenderer support;

    public ReactionPuzzleController Owner => owner;
    public string ComponentId => componentId;
    public bool IsActiveSample => activeSample && gameObject.activeInHierarchy;
    public ProducedOutputRole Role => role;
    public ProducedEsterSample BatchEster => batchEster;
    internal SpriteRenderer MiniatureArt => jarRenderer;
    internal SpriteRenderer Support => support;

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

    internal void ConfigureJarArt(Sprite miniature, Sprite inspection, SpriteRenderer bench)
    {
        jarRenderer = transform.Find("Box").GetComponent<SpriteRenderer>();
        jarRenderer.sprite = miniature;
        closeUp = inspection;
        promptText = "E Inspect";
        SetSupport(bench);
    }

    internal void SetSupport(SpriteRenderer surface)
    {
        support = surface;
        MatchSupportDepth();
    }

    private void LateUpdate() => MatchSupportDepth();

    private void MatchSupportDepth()
    {
        if (jarRenderer != null && support != null)
        {
            jarRenderer.sortingLayerID = support.sortingLayerID;
            jarRenderer.sortingOrder = support.sortingOrder + 1;
        }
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
        if (closeUp != null && DialogueBoxUI.Instance != null)
        {
            string thought = role == ProducedOutputRole.Byproduct
                ? "Oh, we got water too. That goes with the ester."
                : ObserveScent(owner?.CurrentRecipe?.scentDescription);
            DialogueBoxUI.Instance.ShowPlayerInspection(closeUp, thought, dimBackground: true);
            return;
        }
        ShowFeedback(interactionUI, role == ProducedOutputRole.Ester
            ? ObserveScent(owner?.CurrentRecipe?.scentDescription)
            : "Selected the produced by-product. I'll bring it to Senior Chemist B.");
    }

    private static string ObserveScent(string scent)
    {
        return scent switch
        {
            "fruity, pear-like" => "Huh, that smells a little like pear.",
            "fruity/pineapple-like" => "Is that pineapple? It smells kind of fruity.",
            "fruity or solvent-like" => "It smells a bit fruity, with something sharper underneath.",
            "fruity" => "Huh, that's a little fruity.",
            "wintergreen-like" => "That smells kind of like wintergreen.",
            "spicy, anisic, wintergreen-like" => "Sort of spicy. Is that wintergreen?",
            "faint, sweet, floral" => "There's a faint, sweet smell. A little flowery.",
            "heavy floral with fruity undertones" => "I get a strong floral smell, and maybe a bit of fruit.",
            "warm, heavy, floral-fruity" => "That smells sweet and floral, with a little fruit.",
            "faint, sweet, balsamic" => "There's a faint, sweet smell. I can't quite place it.",
            _ => "I can't quite place the scent."
        };
    }

    private static void ShowFeedback(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else interactionUI?.ShowMessage(message);
    }
}
