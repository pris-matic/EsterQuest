using UnityEngine;

public sealed class ReactionSetupVessel2D : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private GameObject installedVisual;
    [SerializeField] private GameObject emptyVisual;
    public bool IsInstalled => controller != null &&
        (controller.Configuration.vesselPrepared || controller.Stage == ReactionSetupStage.Complete);
    public void Configure(ReactionSetupController owner) => Configure(owner, null, null);
    public void Configure(ReactionSetupController owner, GameObject installed, GameObject empty)
    {
        Unsubscribe(); controller = owner; installedVisual = installed; emptyVisual = empty;
        promptText = "Press E to inspect reaction vessel";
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
    public string InspectionMessage
    {
        get
        {
            if (controller == null) return "The reaction vessel is unavailable.";
            if (!controller.Configuration.bathPlaced && controller.Stage != ReactionSetupStage.Complete)
                return "Push the water bath to the support first. The inner reaction vessel must sit inside it.";
            if (!IsInstalled) return "Push the reaction vessel into the marked bath footprint. It holds the proposed mixture; bath water stays outside.";
            if (controller.Stage == ReactionSetupStage.Complete)
                return "The previous model run is complete. The reaction vessel remains seated inside its water bath.";
            return "The inner reaction vessel is seated in the outer water bath. The heater warms the bath from below; bath water stays outside the reaction vessel.";
        }
    }
    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) return;
        ReactionSetupReagent.Show(interactionUI, InspectionMessage);
    }
}
