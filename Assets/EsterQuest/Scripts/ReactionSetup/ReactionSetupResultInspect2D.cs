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
            message = controller.WarmStage == ModeledWarmStage.Cooling
                ? "The parked heater is off, but the vessel remains warm while the bath cools. Lift the vessel to stop now or wait for a trial vial."
                : "The bath is warming. Lift the vessel or push the heater to PARKED to finish this trial.";
        else if (outcome == null && controller.Stage == ReactionSetupStage.Complete)
            message = "A previous run is recorded here. I should bring its jar to C for a closer check.";
        else if (outcome == null)
            message = controller.Definition != null &&
                controller.Definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis
                ? "The target has a two-carbon group attached to the ester oxygen. I'll compare that group with the alcohol choices."
                : "On the target, the ring oxygen carries an acetyl group. The carboxylic acid group is still there.";
        else if (string.IsNullOrEmpty(outcome.productName))
            message = "The readout is unclear. C can help me work out what happened to this sample.";
        else
            message = "There's a result from this run, but I want C to check the jar before I name it.";
        if (DialogueBoxUI.Instance != null)
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        else interactionUI?.ShowMessage(message);
    }
}
