using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ReactionSetupResultInspect2D : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;

    public void Configure(ReactionSetupController owner)
    {
        controller = owner;
        promptText = "Press E to inspect analyzer result";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) return;
        ReactionSetupOutcome outcome = controller.LatestOutcome;
        string message;
        if (controller.IsHeating)
            message = "The model is warming. Wait for its result.";
        else if (outcome == null && controller.Stage == ReactionSetupStage.Complete)
        {
            bool aspirin = controller.Definition.taskMode ==
                ReactionSetupTaskMode.AspirinSynthesis;
            string product = aspirin ? "Aspirin" : "Ethyl benzoate";
            message = "Saved result: " + (aspirin ? "crude " : "") + product +
                "\n" + Room4OutcomeShelf2D.StructureFor(product) +
                "\nCoproduct: " + (aspirin ? "Ethanoic acid" : "Water") + ".";
        }
        else if (outcome == null)
            message = "No completed run is on the analyzer. Compare the target and test a complete setup.";
        else if (string.IsNullOrEmpty(outcome.productName))
            message = "Trial mixture: this modeled run did not identify a target product. " +
                "The analyzer cannot assign a structure to this mixture.";
        else
            message = outcome.productName + "\n" +
                Room4OutcomeShelf2D.StructureFor(outcome.productName) + "\n" +
                "Coproduct: " + outcome.coProductName + ". " +
                (outcome.targetMatched ? "Matches the target." : "Differs from the target.");
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else interactionUI?.ShowMessage(message);
    }
}
