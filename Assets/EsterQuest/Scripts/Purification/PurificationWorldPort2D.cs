using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationWorldPort2D : InteractableObject
{
    [SerializeField] private PurificationWorldRoute2D route;
    [SerializeField] private PurificationPortId portId;
    [SerializeField] private bool output;
    [SerializeField] private string shortName;
    [SerializeField] private SpriteRenderer indicator;
    [SerializeField] private TextMeshPro contentsLabel;
    private bool focused;
    private bool selected;
    private bool linked;

    public PurificationPortId PortId => portId;
    public override string PromptText => route != null && route.IsFixedExtractionFeed(portId)
        ? "E: inspect the fixed sample feed"
        : "E: " + (output ? "select " : "connect to ") + shortName;

    public void Configure(PurificationWorldRoute2D owner, PurificationPortId id,
        bool isOutput, string label, SpriteRenderer visual, TextMeshPro contents = null)
    {
        route = owner;
        portId = id;
        output = isOutput;
        shortName = label;
        indicator = visual;
        contentsLabel = contents;
        GetComponent<BoxCollider2D>().isTrigger = true;
        route?.Register(this);
        RefreshColor();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (route == null) return;
        route.Choose(portId, output, out string feedback);
        interactionUI?.ShowMessage(feedback);
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        RefreshColor();
    }

    public void SetRouteState(bool isSelected, bool hasLink)
    {
        selected = isSelected;
        linked = hasLink;
        RefreshColor();
    }

    public void SetContents(string description)
    {
        if (contentsLabel != null) contentsLabel.text = description;
    }

    private void RefreshColor()
    {
        if (indicator == null) return;
        indicator.color = selected ? new Color(1f, 0.72f, 0.15f) :
            focused ? new Color(0.95f, 0.88f, 0.45f) :
            linked ? new Color(0.16f, 0.76f, 0.58f) :
            route != null && route.IsFixedExtractionFeed(portId)
                ? new Color(0.48f, 0.62f, 0.68f) :
            output ? new Color(0.09f, 0.53f, 0.7f) :
            new Color(0.28f, 0.46f, 0.68f);
    }
}
