using System.Collections;
using UnityEngine;

public enum ReactionSetupControlAction { Run, Reset }
public sealed class ReactionSetupControl : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupControlAction action;
    [SerializeField] private SpriteRenderer buttonArt;
    [SerializeField] private Sprite idleButton;
    [SerializeField] private Sprite pressedButton;
    private Coroutine releaseButton;
    public ReactionSetupControlAction Action => action;
    public void Configure(ReactionSetupController owner, ReactionSetupControlAction kind)
    { controller = owner; action = kind; promptText = "Press E to " + kind.ToString().ToLowerInvariant(); }
    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) { ReactionSetupReagent.Show(interactionUI, "This model is unavailable."); return; }
        if (Application.isPlaying && buttonArt != null && pressedButton != null)
        {
            if (releaseButton != null) StopCoroutine(releaseButton);
            releaseButton = StartCoroutine(PressButton());
            GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
        }
        if (action == ReactionSetupControlAction.Run)
        {
            ReactionSetupValidation validation = controller.TryRun();
            ReactionSetupReagent.Show(interactionUI, validation.message);
            return;
        }
        if (controller.AwaitingOutcomeInspection)
        {
            ReactionSetupReagent.Show(interactionUI,
                "Present the current result to Senior Chemist C before resetting.");
            return;
        }
        controller.ResetAttempt();
        ReactionSetupReagent.Show(interactionUI, controller.Stage == ReactionSetupStage.Complete
            ? "This station is complete. Review the result in your journal."
            : "The station has returned to its initial setup.");
    }

    private IEnumerator PressButton()
    {
        buttonArt.sprite = pressedButton;
        yield return new WaitForSecondsRealtime(0.16f);
        buttonArt.sprite = idleButton;
        releaseButton = null;
    }

    private void OnDisable()
    {
        if (releaseButton != null) StopCoroutine(releaseButton);
        releaseButton = null;
        if (buttonArt != null) buttonArt.sprite = idleButton;
    }
}
