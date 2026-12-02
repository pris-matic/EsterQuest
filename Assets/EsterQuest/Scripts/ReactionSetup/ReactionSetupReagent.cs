using UnityEngine;

public enum ReactionSetupReagentKind { StartingMaterial, SecondReactant, Catalyst, AcetylDonor = SecondReactant }

// Main reagents are carried to the vessel; catalysts still charge the dropper.
public sealed class ReactionSetupReagent : InteractableObject
{
    [SerializeField] private string reagentId;
    [SerializeField] private string displayName;
    [SerializeField] private string formula;
    [TextArea] [SerializeField] private string structureDescription;
    [SerializeField] private ReactionSetupReagentKind kind;
    [SerializeField] private ReactionSetupController catalystSourceOwner;
    [SerializeField] private ReactionSetupJarCarry2D jarCarry;
    [SerializeField] private Sprite tabletopArt;
    [SerializeField] private Sprite inspectionArt;

    public string ReagentId => reagentId;
    public string DisplayName => displayName;
    public string Formula => formula;
    public string StructureDescription => structureDescription;
    public ReactionSetupReagentKind Kind => kind;
    public Sprite TabletopArt => tabletopArt;
    public string SelectionMessage => "Selected " + displayName +
        (string.IsNullOrWhiteSpace(formula) ? "." : " (" + formula + ").") +
        (string.IsNullOrWhiteSpace(structureDescription) ? string.Empty :
            "\nStructure: " + structureDescription + ".") +
        "\nCarry this jar to the seated vessel and press E there to add it.";

    public void Configure(string id, string label)
    {
        Configure(id, label, ReactionSetupReagentKind.StartingMaterial);
    }

    public void Configure(string id, string label, ReactionSetupReagentKind role)
    {
        Configure(id, label, role, string.Empty);
    }

    public void Configure(string id, string label, ReactionSetupReagentKind role,
        string chemicalFormula)
    {
        Configure(id, label, role, chemicalFormula, string.Empty);
    }

    public void Configure(string id, string label, ReactionSetupReagentKind role,
        string chemicalFormula, string neutralStructureDescription)
    {
        reagentId = id;
        displayName = label;
        formula = chemicalFormula ?? string.Empty;
        structureDescription = neutralStructureDescription ?? string.Empty;
        kind = role;
        promptText = "Press E to pick up " + displayName;
    }

    public void BindJarCarry(ReactionSetupJarCarry2D carry) => jarCarry = carry;

    public void BindCatalystSource(ReactionSetupController owner)
    {
        catalystSourceOwner = owner;
        if (kind == ReactionSetupReagentKind.Catalyst)
            promptText = "Press E to choose " + displayName + " for the dropper";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (kind == ReactionSetupReagentKind.Catalyst && catalystSourceOwner != null)
        {
            bool chosen = catalystSourceOwner.SelectCatalystSource(reagentId);
            ShowJar(interactionUI, chosen
                ? "Selected " + displayName + ". Charge the separate dropper tray, then dose the vessel."
                : catalystSourceOwner.CatalystDropCount > 0
                    ? "Catalyst drops are already in the vessel. Press RESET before changing the source."
                    : "This catalyst source cannot be changed during the current trial.", chosen);
            return;
        }
        if (jarCarry == null)
        {
            Show(interactionUI, "The reagent shelf is unavailable.");
            return;
        }
        bool pickedUp = jarCarry.TryPickUp(this, out string reason);
        ShowJar(interactionUI, reason, pickedUp);
    }

    private void ShowJar(InteractionUI interactionUI, string message, bool inspect)
    {
        if (inspect && inspectionArt != null && DialogueBoxUI.Instance != null)
        {
            string thought = displayName + (string.IsNullOrEmpty(formula) ? "." : " · " + formula);
            DialogueBoxUI.Instance.ShowPlayerInspection(inspectionArt, thought + "\n" + message,
                dimBackground: true);
            return;
        }
        Show(interactionUI, message);
    }

    internal static void Show(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else
            interactionUI?.ShowMessage(message);
    }
}
