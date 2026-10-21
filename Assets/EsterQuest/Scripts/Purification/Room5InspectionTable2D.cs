using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class Room5InspectionTable2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private Room5ChemistDDirector2D director;

    public void Configure(PurificationBenchController2D owner, Room5ChemistDDirector2D inspector)
    {
        bench = owner;
        director = inspector;
        promptText = "E: present selected result jar to Senior Chemist D";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        var selected = PuzzleSelectionManager.Instance?.SelectedObject as PurificationResultSample2D;
        PurificationResultSample sample = selected?.SelectedSample;
        if (sample == null || !sample.IsCurrent || sample.Bench != bench)
        {
            interactionUI?.ShowMessage("Select this bay's current result jar first.");
            return;
        }
        if (director == null || !director.TryPresent(bench, sample))
        {
            interactionUI?.ShowMessage("Wait for Senior Chemist D at this checking table.");
            return;
        }
        PuzzleSelectionManager.Instance?.ClearSelection();
    }
}
