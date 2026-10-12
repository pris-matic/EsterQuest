using UnityEngine;

public enum ReactionSetupReagentKind { StartingMaterial, SecondReactant, Catalyst, AcetylDonor = SecondReactant }

// A labelled bottle is selected like the samples in the Functional Group Hall.
// Place bottles into the marked material roles; only the heater carriage is pushed.
public sealed class ReactionSetupReagent : InteractableObject
{
    [SerializeField] private string reagentId;
    [SerializeField] private string displayName;
    [SerializeField] private string formula;
    [TextArea] [SerializeField] private string structureDescription;
    [SerializeField] private ReactionSetupReagentKind kind;

    public string ReagentId => reagentId;
    public string DisplayName => displayName;
    public string Formula => formula;
    public string StructureDescription => structureDescription;
    public ReactionSetupReagentKind Kind => kind;
    public string SelectionMessage => "Selected " + displayName +
        (string.IsNullOrWhiteSpace(formula) ? "." : " (" + formula + ").") +
        (string.IsNullOrWhiteSpace(structureDescription) ? string.Empty :
            "\nStructure: " + structureDescription + ".") +
        "\nChoose a labelled, editable port.";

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
        promptText = "Press E to select " + displayName;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (PuzzleSelectionManager.Instance == null)
        {
            Show(interactionUI, "The reagent shelf is unavailable.");
            return;
        }

        PuzzleSelectionManager.Instance.SelectObject(this);
        Show(interactionUI, SelectionMessage);
    }

    internal static void Show(InteractionUI interactionUI, string message)
    {
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else
            interactionUI?.ShowMessage(message);
    }
}
