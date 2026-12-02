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
    [SerializeField] private SpriteRenderer jarArt;
    private Vector3 seatedPosition;
    private Color seatedColor;
    private float arrivalElapsed;
    private bool arriving;

    public Room4OutcomeShelf2D Shelf => shelf;
    public string DisplayName => displayName;
    public string Structure => structure;
    public string InspectionKnot => inspectionKnot;
    public string Explanation => explanation;
    public string ChemistExplanation => explanation +
        (string.IsNullOrEmpty(referenceScent) ? string.Empty :
            " Reference scent: " + referenceScent +
            ". Compare the structure too; scent does not prove identity or purity.");
    public string CloseViewText =>
        (string.IsNullOrEmpty(referenceScent)
            ? "I can see a sample in this jar, but I can't identify it by sight."
            : "This jar smells " + referenceScent + ". I wonder what made it.") +
        (shelf != null && shelf.IsOptionalCoproduct(this)
            ? "\nI can show this extra jar to C as well. The main jar is the one needed for the check."
            : "\nI'll bring it to C's table.");
    public bool IsCurrent => available && gameObject.activeInHierarchy &&
        shelf != null && shelf.RunVersion == runVersion;

    public void Configure(Room4OutcomeShelf2D owner, string name,
        string formula, string knot, string detail, int version,
        string scent = "", float? arrivalDelay = null)
    {
        SeatJar();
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
        if (!arrivalDelay.HasValue || jarArt == null) return;

        seatedPosition = jarArt.transform.localPosition;
        seatedColor = jarArt.color;
        arrivalElapsed = -arrivalDelay.Value;
        arriving = true;
        AdvanceArrival(0f);
    }

    public void Invalidate()
    {
        SeatJar();
        available = false;
        if (PuzzleSelectionManager.Instance != null &&
            PuzzleSelectionManager.Instance.SelectedObject == this)
            PuzzleSelectionManager.Instance.ClearSelection();
        gameObject.SetActive(false);
    }

    private void Update() => AdvanceArrival(Time.deltaTime);

    private void AdvanceArrival(float elapsed)
    {
        if (!arriving) return;
        const float duration = 0.32f;
        arrivalElapsed += elapsed;
        if (arrivalElapsed >= duration)
        {
            SeatJar();
            return;
        }

        float progress = Mathf.Clamp01(arrivalElapsed / duration);
        float height = (1f - progress) * (1f - progress) * 0.68f;
        jarArt.transform.localPosition = seatedPosition + Vector3.up * height;
        Color tint = seatedColor;
        tint.a *= Mathf.Clamp01(arrivalElapsed / 0.13f);
        jarArt.color = tint;
    }

    private void SeatJar()
    {
        if (!arriving) return;
        arriving = false;
        jarArt.transform.localPosition = seatedPosition;
        jarArt.color = seatedColor;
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
