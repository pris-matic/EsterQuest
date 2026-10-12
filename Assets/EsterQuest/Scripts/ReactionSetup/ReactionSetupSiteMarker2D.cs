using UnityEngine;

// Records a prediction. The evaluator judges it only when Run is pressed.
public sealed class ReactionSetupSiteMarker2D : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupSite site;
    [SerializeField] private SpriteRenderer markerVisual;
    private string feedbackMessage;

    public ReactionSetupSite Site => site;

    private static readonly Color UnmarkedColor = new Color(0.66f, 0.71f, 0.76f);
    private static readonly Color MarkedColor = new Color(0.96f, 0.77f, 0.27f);

    public string FeedbackMessage => feedbackMessage;

    private string SiteLabel => site == ReactionSetupSite.PhenolicOH
        ? "ring (phenolic) OH" : "carboxyl OH";

    public void Configure(ReactionSetupController owner, ReactionSetupSite candidate,
        SpriteRenderer visual)
    {
        controller = owner;
        site = candidate;
        markerVisual = visual;
        feedbackMessage = string.Empty;
        promptText = "Press E to mark " + SiteLabel;
        Refresh();
    }

    private void Update() { Refresh(); }

    public void Refresh()
    {
        if (markerVisual == null) return;
        markerVisual.color = controller != null &&
            controller.Configuration.markedSite == site
                ? MarkedColor : UnmarkedColor;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) return;
        bool accepted = controller.SetMarkedSite(site);
        Refresh();
        feedbackMessage = accepted
            ? "Prediction marked: " + SiteLabel +
                ". Press Run to check the whole setup."
            : "The prediction cannot change during or after a run.";
        ReactionSetupReagent.Show(interactionUI, feedbackMessage);
    }
}
