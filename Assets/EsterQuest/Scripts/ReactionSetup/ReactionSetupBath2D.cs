using UnityEngine;

// The outer bath socket explains the arrangement and shows the installed bath.
public sealed class ReactionSetupBath2D : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private GameObject installedVisual;
    [SerializeField] private GameObject emptyVisual;

    public bool IsInstalled => controller != null &&
        (controller.Configuration.bathPlaced || controller.Stage == ReactionSetupStage.Complete);
    public string InspectionMessage
    {
        get
        {
            if (controller == null) return "The apparatus support is unavailable.";
            if (!IsInstalled) return "Push the outer warm-water bath to this support. Its water stays outside the reaction vessel.";
            string state = controller.Definition != null && controller.Definition.initialBathPlaced &&
                (controller.Configuration.vesselPrepared || controller.Stage == ReactionSetupStage.Complete)
                ? "The water bath and reaction vessel are already in place. "
                : "The water bath is on the support. ";
            return state + "The heater warms the outer water bath. The bath gently warms the inner reaction vessel. " +
                "Bath water stays outside the reaction vessel during this step.";
        }
    }

    public void Configure(ReactionSetupController owner, GameObject installed, GameObject empty)
    {
        Unsubscribe(); controller = owner; installedVisual = installed; emptyVisual = empty;
        promptText = "Press E to inspect water bath support";
        Subscribe(); Refresh();
    }
    private void OnEnable() { Subscribe(); Refresh(); }
    private void OnDestroy() { Unsubscribe(); }
    private void Subscribe()
    {
        if (controller == null) return;
        controller.ConfigurationChanged -= Refresh; controller.ConfigurationChanged += Refresh;
        controller.AttemptReset -= Refresh; controller.AttemptReset += Refresh;
        controller.StationCompleted -= Refresh; controller.StationCompleted += Refresh;
    }
    private void Unsubscribe()
    {
        if (controller == null) return;
        controller.ConfigurationChanged -= Refresh; controller.AttemptReset -= Refresh;
        controller.StationCompleted -= Refresh;
    }
    public void Refresh()
    {
        if (installedVisual != null) installedVisual.SetActive(IsInstalled);
        if (emptyVisual != null) emptyVisual.SetActive(!IsInstalled);
    }
    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) return;
        ReactionSetupReagent.Show(interactionUI, InspectionMessage);
    }
}
