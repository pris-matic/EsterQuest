using TMPro;
using UnityEngine;

public sealed class ReactionSetupReagentPort : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupReagentKind kind;
    [SerializeField] private string initialOccupantId;
    [SerializeField] private string occupantId;
    [SerializeField] private TMP_Text occupantLabel;
    [TextArea] [SerializeField] private string structureDescription;
    public string OccupantId => occupantId;
    public ReactionSetupReagentKind Kind => kind;
    public bool IsLocked => controller != null && kind == ReactionSetupReagentKind.StartingMaterial && controller.StartingMaterialLocked;
    private string RoleName => kind == ReactionSetupReagentKind.StartingMaterial ? "starting material" :
        kind == ReactionSetupReagentKind.Catalyst ? "catalyst" :
        controller != null && controller.Definition != null && controller.Definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis ? "alcohol" : "acetyl donor";
    private string ShortRole => kind == ReactionSetupReagentKind.StartingMaterial ? "ACID" :
        kind == ReactionSetupReagentKind.Catalyst ? "CATALYST" :
        controller != null && controller.Definition != null && controller.Definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis ? "ALCOHOL" : "DONOR";
    public string InspectionMessage => "The " + RoleName + " port contains " +
        (string.IsNullOrEmpty(occupantId) ? "nothing" : occupantId.Replace('_', ' ') +
            (IsLocked ? "" : " (unverified candidate)")) + "." +
        (string.IsNullOrWhiteSpace(structureDescription) ? "" : " Structure: " + structureDescription + ".");
    private void Start() { Subscribe(); Refresh(); }
    private void OnDestroy() { Unsubscribe(); }
    public void Configure(ReactionSetupController owner, ReactionSetupReagentKind role, string initialOccupant, TMP_Text label)
    { Configure(owner, role, initialOccupant, label, ""); }
    public void Configure(ReactionSetupController owner, ReactionSetupReagentKind role, string initialOccupant, TMP_Text label, string description)
    {
        Unsubscribe(); controller = owner; kind = role; initialOccupantId = initialOccupant ?? "";
        occupantLabel = label; structureDescription = description ?? "";
        promptText = "Press E to inspect " + RoleName;
        Subscribe(); Refresh();
    }
    private void Subscribe()
    {
        if (controller == null) return;
        controller.ConfigurationChanged -= Refresh; controller.ConfigurationChanged += Refresh;
        controller.AttemptReset -= Refresh; controller.AttemptReset += Refresh;
    }
    private void Unsubscribe()
    {
        if (controller == null) return;
        controller.ConfigurationChanged -= Refresh; controller.AttemptReset -= Refresh;
    }
    private void Refresh()
    {
        if (controller == null) occupantId = initialOccupantId;
        else occupantId = kind == ReactionSetupReagentKind.StartingMaterial ? controller.Configuration.startingMaterialId :
            kind == ReactionSetupReagentKind.Catalyst ? controller.Configuration.catalystId : controller.Configuration.secondReactantId;
        if (occupantLabel != null) occupantLabel.text = ShortRole + "\n" +
            (string.IsNullOrEmpty(occupantId) ? "EMPTY" : occupantId.Replace('_', ' '));
    }
    public override void Interact(InteractionUI interactionUI)
    {
        if (IsLocked) { ReactionSetupReagent.Show(interactionUI, InspectionMessage); return; }
        var reagent = PuzzleSelectionManager.Instance?.SelectedObject as ReactionSetupReagent;
        if (reagent == null) { ReactionSetupReagent.Show(interactionUI, InspectionMessage + " Select a bottle to replace it."); return; }
        if (controller == null) { ReactionSetupReagent.Show(interactionUI, "The model is unavailable."); return; }
        bool placed = kind == ReactionSetupReagentKind.StartingMaterial ? controller.SetStartingMaterial(reagent.ReagentId) :
            kind == ReactionSetupReagentKind.Catalyst ? controller.SetCatalyst(reagent.ReagentId) : controller.SetSecondReactant(reagent.ReagentId);
        if (!placed) { ReactionSetupReagent.Show(interactionUI, "Materials cannot change during warming or after completion."); return; }
        PuzzleSelectionManager.Instance?.ClearSelection(); Refresh();
        ReactionSetupReagent.Show(interactionUI, "Placed " + reagent.DisplayName + " in the " + RoleName + " position.");
    }
}
