using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationWorldSelector2D : InteractableObject
{
    [SerializeField] private PurificationConveyorController2D owner;
    [SerializeField] private PurificationConveyorControlId controlId;
    [SerializeField] private TMP_Text stateLabel;
    [SerializeField] private SpriteRenderer switchVisual;
    [SerializeField] private bool isHighlighted;
    [SerializeField] private Sprite defaultLever;
    [SerializeField] private Sprite alternateLever;
    private PurificationAnimationArt leverArt;
    private bool focused;

    private static readonly Color Normal = new Color(0.22f, 0.58f, 0.65f);
    private static readonly Color Missing = new Color(0.98f, 0.72f, 0.23f);
    private static readonly Color Focused = new Color(1f, 0.94f, 0.4f);

    public PurificationConveyorControlId ControlId => controlId;
    public bool IsHighlighted => isHighlighted;
    public override string PromptText => "E: change " + PurificationConveyorController2D.ControlName(controlId) +
        " (" + (owner != null ? owner.CurrentLabel(controlId) : "CHOOSE") + ")";

    public void Configure(PurificationConveyorController2D controller,
        PurificationConveyorControlId id, TMP_Text label)
    {
        owner = controller;
        controlId = id;
        stateLabel = label;
        switchVisual = transform.Find("SwitchArtSlot")?.GetComponent<SpriteRenderer>() ??
            GetComponentInChildren<SpriteRenderer>();
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (owner == null || !owner.Cycle(controlId)) return;
        SetHighlighted(false);
        Refresh();
    }

    public void SetHighlighted(bool highlighted)
    {
        isHighlighted = highlighted;
        RefreshColor();
    }

    internal void ConfigureLeverArt(SpriteRenderer visual, PurificationAnimationArt art)
    {
        switchVisual = visual;
        leverArt = art;
        Refresh();
        RefreshColor();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        RefreshColor();
    }

    private void RefreshColor()
    {
        if (switchVisual == null)
            switchVisual = transform.Find("SwitchArtSlot")?.GetComponent<SpriteRenderer>() ??
                GetComponentInChildren<SpriteRenderer>();
        if (switchVisual != null)
            switchVisual.color = focused ? Focused : isHighlighted ? Missing :
                defaultLever != null ? Color.white : Normal;
    }

    private void Start() { Refresh(); }
    private void Update() { Refresh(); }

    private void Refresh()
    {
        if (switchVisual != null && owner != null)
        {
            var (choice, count) = owner.LeverPosition(controlId);
            Sprite pose = leverArt != null ? leverArt.LeverAt(choice, count) :
                choice == 1 ? alternateLever : defaultLever;
            if (pose != null && switchVisual.sprite != pose) switchVisual.sprite = pose;
        }
        if (stateLabel == null || owner == null) return;
        string text = WorldLabel(controlId) +
            "\n" + owner.CurrentLabel(controlId);
        if (stateLabel.text != text) stateLabel.text = text;
    }

    private static string WorldLabel(PurificationConveyorControlId id)
    {
        switch (id)
        {
            case PurificationConveyorControlId.FirstAqueous: return "WATER 1";
            case PurificationConveyorControlId.SecondAqueous: return "WATER 2";
            case PurificationConveyorControlId.FinalOrganic: return "ORGANIC";
            default: return PurificationConveyorController2D.ControlName(id).ToUpperInvariant();
        }
    }
}
