using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationWorldMethod2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationWorldRoute2D route;
    [SerializeField] private TextMeshPro stateLabel;
    [SerializeField] private PurificationConveyorController2D conveyor;

    public override string PromptText => "E: choose another separation method";

    public void Configure(PurificationBenchController2D owner,
        PurificationWorldRoute2D worldRoute, TextMeshPro label)
    {
        bench = owner;
        route = worldRoute;
        stateLabel = label;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public void Configure(PurificationConveyorController2D choices, TextMeshPro label)
    {
        conveyor = choices;
        bench = choices != null ? choices.Bench : null;
        stateLabel = label;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay || bench.IsCompleted ||
            bench.RunState != PurificationBenchRunState.Editing) return;
        if (!bench.OtherMethodsAvailable)
        {
            interactionUI?.ShowMessage("Try the extraction chain once before comparing other methods.");
            return;
        }
        if (conveyor != null)
        {
            if (!conveyor.CycleMethod()) return;
            route?.RefreshRoute();
            Refresh();
            return;
        }
        var current = bench.Route.SourceMethod;
        var next = current == PurificationSourceMethod.Extraction ? PurificationSourceMethod.Filter :
            current == PurificationSourceMethod.Filter ? PurificationSourceMethod.Distillation :
                PurificationSourceMethod.Extraction;
        bench.SetSourceMethod(next);
        route?.RefreshRoute();
        Refresh();
        interactionUI?.ShowMessage("Selected " + next + ". Use SEND to see its fractions.");
    }

    private void Start() { Refresh(); }
    private void Update() { Refresh(); }

    private void Refresh()
    {
        if (stateLabel == null || bench?.Route == null) return;
        string text = bench.OtherMethodsAvailable
            ? "METHOD\n" + bench.Route.SourceMethod.ToString().ToUpperInvariant()
            : "OTHER METHODS\nTRY EXTRACTION FIRST";
        if (stateLabel.text != text) stateLabel.text = text;
    }
}
