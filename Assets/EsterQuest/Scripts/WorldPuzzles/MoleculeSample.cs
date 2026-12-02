using UnityEngine;

public class MoleculeSample : InteractableObject
{
    [Header("Sample Data")]
    [SerializeField] private string sampleId;
    [SerializeField] private string sampleDisplayName;

    public string SampleId => sampleId;
    public string SampleDisplayName => sampleDisplayName;

    public override void Interact(InteractionUI interactionUI)
    {
        if (PuzzleSelectionManager.Instance == null)
        {
            Debug.LogWarning(
                "PuzzleSelectionManager is missing. " +
                "Cannot select this sample."
            );

            base.Interact(interactionUI);
            return;
        }

        PuzzleSelectionManager.Instance.SelectObject(this);
        GameAudioController.PlayCue(GameAudioController.Cue.Interaction);

        string selectionMessage =
            $"{sampleDisplayName} selected.\n\n" +
            "Bring this sample to the Functional Group Analyzer.";

        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowDialogue(selectionMessage);
        }
        else
        {
            interactionUI.ShowMessage(selectionMessage);
        }

        Debug.Log($"Selected sample: {sampleId}");
    }
}
