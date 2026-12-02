using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class Room4InspectionTable2D : InteractableObject
{
    [SerializeField] private Room4OutcomeShelf2D shelf;
    [SerializeField] private NpcInkInteractable chemist;

    public void Configure(Room4OutcomeShelf2D owner, NpcInkInteractable inspector)
    {
        shelf = owner;
        chemist = inspector;
        promptText = "Press E to present selected sample to Senior Chemist C";
        GetComponent<BoxCollider2D>().isTrigger = false;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        Room4OutcomeSample2D sample = PuzzleSelectionManager.Instance != null
            ? PuzzleSelectionManager.Instance.SelectedObject as Room4OutcomeSample2D
            : null;
        string error = sample == null ? "Select an output jar from this run first."
            : !sample.IsCurrent || sample.Shelf != shelf
                ? "That sample is not an output of the current run at this station."
                : null;
        if (error != null)
        {
            if (DialogueBoxUI.Instance != null)
                DialogueBoxUI.Instance.ShowPlayerMonologue(error);
            else interactionUI?.ShowMessage(error);
            return;
        }
        if (chemist != null &&
            Vector2.Distance(chemist.transform.position, transform.position) > 4f)
        {
            if (DialogueBoxUI.Instance != null)
                DialogueBoxUI.Instance.ShowPlayerMonologue(
                    "Wait for Senior Chemist C to reach this checking table.");
            else interactionUI?.ShowMessage(
                "Wait for Senior Chemist C to reach this checking table.");
            return;
        }
        PuzzleSelectionManager.Instance.ClearSelection();
        if (!shelf.RecordInspection(sample)) return;
        JournalManager.Instance?.AddDiscovery("disc_room4_inspection");
        if (InkDialogueController.Instance != null &&
            InkDialogueController.Instance.StartDialogue("Senior Chemist C",
                sample.InspectionKnot, null, chemist))
            return;
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(sample.ChemistExplanation);
        else interactionUI?.ShowMessage(sample.ChemistExplanation);
    }
}
