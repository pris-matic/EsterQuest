using UnityEngine;

public enum ReactionSetupControlAction { Run, Reset }
public sealed class ReactionSetupControl : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupControlAction action;
    public ReactionSetupControlAction Action => action;
    public void Configure(ReactionSetupController owner, ReactionSetupControlAction kind)
    { controller = owner; action = kind; promptText = "Press E to " + kind.ToString().ToLowerInvariant(); }
    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) { ReactionSetupReagent.Show(interactionUI, "This model is unavailable."); return; }
        if (action == ReactionSetupControlAction.Run)
        {
            ReactionSetupValidation validation = controller.TryRun();
            ReactionSetupReagent.Show(interactionUI, validation.message);
            return;
        }
        controller.ResetAttempt();
        ReactionSetupReagent.Show(interactionUI, controller.Stage == ReactionSetupStage.Complete
            ? "This station is complete. Review the result in your journal."
            : "The station has returned to its initial setup.");
    }
}
