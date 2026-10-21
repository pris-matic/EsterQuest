using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationWorldWash2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private int pass;
    [SerializeField] private TextMeshPro stateLabel;
    [SerializeField] private PurificationConveyorController2D conveyor;

    public override string PromptText => "E: change pass " + pass + " wash";

    public void Configure(PurificationBenchController2D owner, int passNumber, TextMeshPro label)
    {
        bench = owner;
        pass = passNumber;
        stateLabel = label;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public void Configure(PurificationConveyorController2D choices, int passNumber, TextMeshPro label)
    {
        conveyor = choices;
        bench = choices != null ? choices.Bench : null;
        pass = passNumber;
        stateLabel = label;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay || bench.IsCompleted ||
            bench.RunState != PurificationBenchRunState.Editing) return;
        if (conveyor != null)
        {
            conveyor.Cycle(pass == 1 ? PurificationConveyorControlId.Wash1 :
                PurificationConveyorControlId.Wash2);
            Refresh();
            return;
        }
        PurificationWash current = pass == 1 ? bench.Route.FirstWash : bench.Route.SecondWash;
        PurificationWash next = current == PurificationWash.None
            ? PurificationWash.Bicarbonate : current == PurificationWash.Bicarbonate
                ? PurificationWash.Hydroxide : PurificationWash.Bicarbonate;
        bench.SetWash(pass, next);
        Refresh();
        interactionUI?.ShowMessage("Pass " + pass + " uses " + LabelFor(next) + ".");
    }

    private void Start() { Refresh(); }

    private void Update() { Refresh(); }

    private void Refresh()
    {
        if (stateLabel == null || bench?.Route == null) return;
        PurificationWash current = pass == 1 ? bench.Route.FirstWash : bench.Route.SecondWash;
        string next = LabelFor(current);
        string text = "WASH " + pass + "\n" + next;
        if (stateLabel.text != text) stateLabel.text = text;
    }

    private static string LabelFor(PurificationWash wash)
    {
        return wash == PurificationWash.Bicarbonate ? "BICARBONATE" :
            wash == PurificationWash.Hydroxide ? "HYDROXIDE" : "CHOOSE";
    }
}
