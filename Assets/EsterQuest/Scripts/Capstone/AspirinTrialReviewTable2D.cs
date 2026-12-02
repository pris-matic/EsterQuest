using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialReviewTable2D : InteractableObject
{
    [SerializeField] private AspirinTrialNarrative2D narrative;
    [SerializeField] private SpriteRenderer focusArt;
    [SerializeField] private AspirinTrialController2D owner;
    public override string PromptText => narrative != null &&
        narrative.CanReplayCompletedReview
            ? "E: review completed trial with Mentor"
            : HasCurrentCarriedSample()
                ? "E: present carried sample to Mentor"
                : "Bring the current result to Mentor";

    public void Configure(AspirinTrialNarrative2D story, SpriteRenderer focus)
    {
        narrative = story; focusArt = focus;
        GetComponent<BoxCollider2D>().isTrigger = true;
        SetInteractionFocus(false);
    }
    public void ConfigureManualHandoff(AspirinTrialController2D controller)
    {
        owner = controller;
    }
    public override void SetInteractionFocus(bool hasFocus)
    {
        if (focusArt != null) focusArt.enabled = hasFocus;
    }
    public override void Interact(InteractionUI ui)
    {
        if (owner != null && narrative != null &&
            !narrative.CanReplayCompletedReview && !HasCurrentCarriedSample())
        {
            owner.Notice("Take the current result from its shelf and carry it to Mentor before asking for a check.");
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        AspirinTrialReview review = narrative?.Present();
        if (review != null && owner != null) owner.RefreshHandoffObjective();
        if (review == null) ui?.ShowMessage("Mentor is waiting for the current trial sample.");
    }

    private bool HasCurrentCarriedSample()
    {
        if (owner == null) return false;
        AspirinTrialState state = owner.State;
        return state.HeldPolishedSample != null &&
                ReferenceEquals(state.HeldPolishedSample, state.CurrentPolishedSample) ||
            state.HeldResult != null &&
                ReferenceEquals(state.HeldResult, state.CurrentJar);
    }
}
