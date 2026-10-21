using TMPro;
using UnityEngine;

// One sealed jar belongs to exactly one bench run. Its label deliberately
// withholds the chemical verdict until D checks it.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationResultSample2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private SpriteRenderer jarVisual;
    [SerializeField] private TMP_Text jarLabel;
    public PurificationResultSample SelectedSample { get; private set; }

    public void Configure(PurificationBenchController2D owner, SpriteRenderer visual, TMP_Text label)
    {
        bench = owner;
        jarVisual = visual;
        jarLabel = label;
        promptText = "E: take result jar to Senior Chemist D";
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    private void Update() { Refresh(); }

    private void Refresh()
    {
        if (bench == null) return;
        bool ready = bench.CurrentSample != null && bench.CurrentSample.IsCurrent &&
            (bench.RunState == PurificationBenchRunState.AwaitingInspection ||
             bench.RunState == PurificationBenchRunState.AwaitingPresentation);
        if (jarVisual != null) jarVisual.enabled = ready;
        if (jarLabel != null) jarLabel.text = ready ? "RESULT JAR\nE: TAKE TO D" : "RESULT SHELF";
        var reach = GetComponent<BoxCollider2D>();
        if (reach != null) reach.enabled = ready;
        if (SelectedSample != null && !SelectedSample.IsCurrent)
        {
            if (PuzzleSelectionManager.Instance?.SelectedObject == this)
                PuzzleSelectionManager.Instance.ClearSelection();
            SelectedSample = null;
        }
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.TryPickUp(out PurificationResultSample sample)) return;
        SelectedSample = sample;
        PuzzleSelectionManager.Instance?.SelectObject(this);
        interactionUI?.ShowMessage("Take this sealed result jar to Senior Chemist D's checking table.");
    }
}
