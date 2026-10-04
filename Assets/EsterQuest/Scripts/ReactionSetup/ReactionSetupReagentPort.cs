using TMPro;
using UnityEngine;

public sealed class ReactionSetupReagentPort : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private bool acidPort;
    [SerializeField] private string occupantId;
    [SerializeField] private TMP_Text occupantLabel;

    public string OccupantId => occupantId;
    public bool IsAcidPort => acidPort;

    private void Start()
    {
        // Editor-time Configure runs before scene serialization; the model's
        // transient configuration is rebuilt from these visible filled ports.
        if (controller == null || string.IsNullOrWhiteSpace(occupantId)) return;
        if (acidPort) controller.SetAcid(occupantId);
        else controller.SetAlcohol(occupantId);
        RefreshLabel();
    }

    public void Configure(ReactionSetupController owner, bool isAcid,
        string initialOccupant, TMP_Text label)
    {
        controller = owner;
        acidPort = isAcid;
        occupantId = initialOccupant ?? string.Empty;
        occupantLabel = label;
        promptText = isAcid ? "Press E to place acid" :
            "Press E to place alcohol";
        RefreshLabel();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        ReactionSetupReagent reagent = PuzzleSelectionManager.Instance?.SelectedObject
            as ReactionSetupReagent;
        if (reagent == null)
        {
            ReactionSetupReagent.Show(interactionUI,
                string.IsNullOrEmpty(occupantId)
                    ? "Select a reagent from the shelf first."
                    : "This port currently contains " + occupantId +
                      ". Select a reagent to replace it.");
            return;
        }

        if (controller == null)
        {
            ReactionSetupReagent.Show(interactionUI, "The model is unavailable.");
            return;
        }

        bool accepted = acidPort
            ? controller.SetAcid(reagent.ReagentId)
            : controller.SetAlcohol(reagent.ReagentId);
        if (!accepted)
        {
            ReactionSetupReagent.Show(interactionUI,
                "The pair is fixed for these two trials. Reset with fresh charges to change reagents.");
            return;
        }

        occupantId = reagent.ReagentId;
        PuzzleSelectionManager.Instance.ClearSelection();
        RefreshLabel();
        ReactionSetupReagent.Show(interactionUI,
            "Placed " + reagent.DisplayName + " in the " +
            (acidPort ? "acid" : "alcohol") + " port.");
    }

    private void RefreshLabel()
    {
        if (occupantLabel != null)
            occupantLabel.text = string.IsNullOrEmpty(occupantId)
                ? (acidPort ? "ACID — EMPTY" : "ALCOHOL — EMPTY")
                : (acidPort ? "ACID: " : "ALCOHOL: ") + occupantId.Replace('_', ' ');
    }
}
