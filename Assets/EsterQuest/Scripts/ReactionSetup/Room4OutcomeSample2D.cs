using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class Room4OutcomeSample2D : InteractableObject
{
    [SerializeField] private Room4OutcomeShelf2D shelf;
    [SerializeField] private string displayName;
    [SerializeField] private string structure;
    [SerializeField] private string inspectionKnot;
    [SerializeField] private string explanation;
    [SerializeField] private string referenceScent;
    [SerializeField] private int runVersion;
    [SerializeField] private bool available;

    public Room4OutcomeShelf2D Shelf => shelf;
    public string DisplayName => displayName;
    public string Structure => structure;
    public string InspectionKnot => inspectionKnot;
    public string Explanation => explanation;
    public string ChemistExplanation => explanation +
        (string.IsNullOrEmpty(referenceScent) ? string.Empty :
            " Reference scent: " + referenceScent +
            ". Compare the structure too; scent does not prove identity or purity.");
    public string CloseViewText => displayName + (string.IsNullOrEmpty(structure)
        ? ". This trial has no identified product structure."
        : "\n" + structure) +
        (string.IsNullOrEmpty(referenceScent) ? string.Empty :
            "\nReference scent: " + referenceScent +
            ". Scent is not proof of structure, purity, or safety.") +
        (shelf != null && shelf.IsOptionalCoproduct(this)
            ? "\nYou may show this by-product to Senior Chemist C. The product jar is the sample required for checking."
            : "\nBring this sample to Senior Chemist C's table.");
    public bool IsCurrent => available && gameObject.activeInHierarchy &&
        shelf != null && shelf.RunVersion == runVersion;

    public void Configure(Room4OutcomeShelf2D owner, string name,
        string formula, string knot, string detail, int version,
        string scent = "")
    {
        shelf = owner;
        displayName = name;
        structure = formula;
        inspectionKnot = knot;
        explanation = detail;
        referenceScent = scent ?? string.Empty;
        runVersion = version;
        available = true;
        promptText = "Press E to select " + name;
        GetComponent<BoxCollider2D>().isTrigger = true;
        gameObject.SetActive(true);
    }

    public void Invalidate()
    {
        available = false;
        if (PuzzleSelectionManager.Instance != null &&
            PuzzleSelectionManager.Instance.SelectedObject == this)
            PuzzleSelectionManager.Instance.ClearSelection();
        gameObject.SetActive(false);
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (!IsCurrent) return;
        PuzzleSelectionManager.Instance?.SelectObject(this);
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(CloseViewText);
        else
            interactionUI?.ShowMessage(CloseViewText);
    }
}
