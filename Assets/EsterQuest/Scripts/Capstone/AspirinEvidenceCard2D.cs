using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinEvidenceCard2D : InteractableObject
{
    [SerializeField] private AspirinCaseController2D owner;
    [SerializeField] private AspirinEvidenceStation station;
    [SerializeField] private AspirinEvidenceChoice choice;
    [SerializeField] private string cardLabel;
    [SerializeField, TextArea(2, 6)] private string observation;
    [SerializeField] private SpriteRenderer focusIndicator;
    [SerializeField] private SpriteRenderer selectedIndicator;

    private AspirinCaseController2D subscribedOwner;
    private bool focused;
    private bool inspected;

    public AspirinEvidenceStation Station => station;
    public AspirinEvidenceChoice Choice => choice;
    public override string PromptText =>
        "E: " + (owner != null && owner.IsComplete
            ? "inspect record " : owner != null && owner.GetSelection(station) == choice
            ? "inspect selected " : inspected ? "select " : "inspect ") + cardLabel;

    public void Configure(AspirinCaseController2D caseOwner, AspirinEvidenceStation group,
        AspirinEvidenceChoice evidence, string label, string inspection,
        SpriteRenderer focus, SpriteRenderer selected)
    {
        Detach();
        owner = caseOwner;
        station = group;
        choice = evidence;
        cardLabel = label;
        observation = inspection;
        inspected = false;
        focusIndicator = focus;
        selectedIndicator = selected;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Attach();
        RefreshIndicators();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        RefreshIndicators();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (owner == null) return;
        if (inspected && !owner.IsComplete &&
            owner.GetSelection(station) != choice)
        {
            owner.TrySelect(station, choice);
            return;
        }
        if (!owner.NotifyInspected(station)) return;
        inspected = true;
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(observation);
        else interactionUI?.ShowMessage(observation);
    }

    private void OnEnable()
    {
        Attach();
        RefreshIndicators();
    }

    private void OnDisable()
    {
        Detach();
        focused = false;
        RefreshIndicators();
    }

    private void OnDestroy() { Detach(); }

    private void Attach()
    {
        if (owner == null || subscribedOwner == owner) return;
        Detach();
        subscribedOwner = owner;
        subscribedOwner.EvidenceChanged += OnEvidenceChanged;
    }

    private void Detach()
    {
        if (subscribedOwner == null) return;
        subscribedOwner.EvidenceChanged -= OnEvidenceChanged;
        subscribedOwner = null;
    }

    private void OnEvidenceChanged(AspirinEvidenceStation changed,
        AspirinEvidenceChoice selected)
    {
        if (changed == station) RefreshIndicators();
    }

    private void RefreshIndicators()
    {
        if (focusIndicator != null) focusIndicator.enabled = focused;
        if (selectedIndicator != null)
            selectedIndicator.enabled = owner != null &&
                owner.GetSelection(station) == choice;
    }
}
