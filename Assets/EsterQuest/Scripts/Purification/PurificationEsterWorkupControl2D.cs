using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationEsterWorkupControl2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationWorldRoute2D tracks;
    [SerializeField] private PurificationEsterControlId control;
    [SerializeField] private TMP_Text choiceLabel;
    private SpriteRenderer leverVisual;
    private Color normalColor;
    private bool hasNormalColor;

    private static readonly Color Focused = new Color(1f, 0.94f, 0.4f);

    public PurificationEsterControlId ControlId => control;

    public override void SetInteractionFocus(bool hasFocus)
    {
        if (leverVisual == null)
        {
            leverVisual = transform.Find("LeverArtSlot")?.GetComponent<SpriteRenderer>() ??
                GetComponentInChildren<SpriteRenderer>();
        }
        if (leverVisual == null) return;
        if (!hasNormalColor)
        {
            normalColor = leverVisual.color;
            hasNormalColor = true;
        }
        leverVisual.color = hasFocus ? Focused : normalColor;
    }

    public void Configure(PurificationBenchController2D owner, PurificationWorldRoute2D route,
        PurificationEsterControlId id, TMP_Text label)
    {
        bench = owner;
        tracks = route;
        control = id;
        choiceLabel = label;
        promptText = "E: set " + ControlName(id);
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    private void Start() { Refresh(); }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay || bench.IsCompleted ||
            bench.RunState != PurificationBenchRunState.Editing) return;
        PurificationEsterWorkupChoices choices = bench.WorkupChoices;
        switch (control)
        {
            case PurificationEsterControlId.PreFilter:
                choices.SetPreFilter(Next(choices.PreFilter)); break;
            case PurificationEsterControlId.Wash:
                choices.SetWash(choices.Wash == WorkupWashChoice.Unset ? WorkupWashChoice.None :
                    choices.Wash == WorkupWashChoice.None ? WorkupWashChoice.Water :
                    choices.Wash == WorkupWashChoice.Water ? WorkupWashChoice.Bicarbonate :
                    choices.Wash == WorkupWashChoice.Bicarbonate ? WorkupWashChoice.Hydroxide : WorkupWashChoice.None);
                break;
            case PurificationEsterControlId.Outlet:
                choices.SetOutlet(choices.Outlet == WorkupOutletChoice.Organic ?
                    WorkupOutletChoice.Aqueous : WorkupOutletChoice.Organic); break;
            case PurificationEsterControlId.Drying:
                choices.SetDrying(Next(choices.Drying)); break;
            case PurificationEsterControlId.Distillation:
                choices.SetDistillation(Next(choices.Distillation)); break;
        }
        Refresh();
        tracks?.RefreshRoute();
        tracks?.SetStatus(ControlName(control) + ": " + CurrentLabel(choices));
    }

    private void Update()
    {
        // RESET changes the bench model rather than addressing each lever.
        if (choiceLabel != null && bench != null)
        {
            string expected = CurrentLabel(bench.WorkupChoices);
            if (choiceLabel.text != expected) choiceLabel.text = expected;
        }
    }

    public void Refresh()
    {
        if (choiceLabel != null && bench?.WorkupChoices != null)
            choiceLabel.text = CurrentLabel(bench.WorkupChoices);
    }

    private string CurrentLabel(PurificationEsterWorkupChoices choices)
    {
        if (choices == null) return "CHOOSE";
        switch (control)
        {
            case PurificationEsterControlId.PreFilter: return UseLabel(choices.PreFilter);
            case PurificationEsterControlId.Wash: return choices.Wash == WorkupWashChoice.Unset
                ? "CHOOSE" : choices.Wash.ToString().ToUpperInvariant();
            case PurificationEsterControlId.Outlet: return choices.Outlet == WorkupOutletChoice.Unset
                ? "CHOOSE" : choices.Outlet.ToString().ToUpperInvariant();
            case PurificationEsterControlId.Drying: return UseLabel(choices.Drying);
            default: return UseLabel(choices.Distillation);
        }
    }
    private static WorkupUseChoice Next(WorkupUseChoice value) =>
        value == WorkupUseChoice.Unset ? WorkupUseChoice.Bypass :
        value == WorkupUseChoice.Bypass ? WorkupUseChoice.Use : WorkupUseChoice.Bypass;
    private static string UseLabel(WorkupUseChoice value) =>
        value == WorkupUseChoice.Unset ? "CHOOSE" :
        value == WorkupUseChoice.Use ? "USE" : "BYPASS";
    public static string ControlName(PurificationEsterControlId id) =>
        id == PurificationEsterControlId.PreFilter ? "pre-filter" :
        id == PurificationEsterControlId.Wash ? "wash" :
        id == PurificationEsterControlId.Outlet ? "funnel outlet" :
        id == PurificationEsterControlId.Drying ? "drying cartridge" : "final distillation";
}
