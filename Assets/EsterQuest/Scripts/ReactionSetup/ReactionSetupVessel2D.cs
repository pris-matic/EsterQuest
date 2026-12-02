using UnityEngine;

public sealed class ReactionSetupVessel2D : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private GameObject installedVisual;
    [SerializeField] private GameObject emptyVisual;
    [SerializeField] private ReactionSetupJarCarry2D jarCarry;
    [SerializeField] private SpriteRenderer contentsVisual;
    [SerializeField] private SpriteRenderer transferVisual;
    [SerializeField] private SpriteRenderer vesselArt;
    [SerializeField] private Sprite emptyVesselArt;
    [SerializeField] private Sprite filledVesselArt;
    private float transferUntil;
    public override string PromptText => controller != null && controller.IsHeating
        ? "Press E to LIFT VESSEL and stop warming"
        : jarCarry != null && jarCarry.HeldSource != null
            ? "Press E to add " + jarCarry.HeldSource.DisplayName + " to vessel"
            : "Press E to inspect reaction vessel";
    public bool IsInstalled => controller != null &&
        (controller.Configuration.vesselPrepared || controller.Stage == ReactionSetupStage.Complete);
    public void Configure(ReactionSetupController owner) => Configure(owner, null, null);
    public void Configure(ReactionSetupController owner, GameObject installed, GameObject empty)
    {
        Unsubscribe(); controller = owner; installedVisual = installed; emptyVisual = empty;
        promptText = "Press E to inspect reaction vessel";
        Subscribe(); Refresh();
    }
    public void BindJarCarry(ReactionSetupJarCarry2D carry,
        SpriteRenderer contents, SpriteRenderer transfer)
    {
        jarCarry = carry;
        contentsVisual = contents;
        transferVisual = transfer;
        Refresh();
    }
    private void Update()
    {
        if (transferVisual != null && transferVisual.enabled &&
            Time.time >= transferUntil)
            transferVisual.enabled = false;
    }
    private void OnEnable() { Subscribe(); Refresh(); }
    private void OnDestroy() { Unsubscribe(); }
    private void Subscribe()
    {
        if (controller == null) return;
        controller.ConfigurationChanged -= Refresh; controller.ConfigurationChanged += Refresh;
        controller.AttemptReset -= Refresh; controller.AttemptReset += Refresh;
        controller.StationCompleted -= Refresh; controller.StationCompleted += Refresh;
        controller.HeatingChanged -= OnHeatingChanged;
        controller.HeatingChanged += OnHeatingChanged;
    }
    private void Unsubscribe()
    {
        if (controller == null) return;
        controller.ConfigurationChanged -= Refresh; controller.AttemptReset -= Refresh;
        controller.StationCompleted -= Refresh;
        controller.HeatingChanged -= OnHeatingChanged;
    }
    private void OnHeatingChanged(bool _) => Refresh();
    public void Refresh()
    {
        bool lifted = controller != null && controller.VesselLifted;
        if (installedVisual != null) installedVisual.SetActive(IsInstalled && !lifted);
        if (emptyVisual != null) emptyVisual.SetActive(!IsInstalled || lifted);
        if (contentsVisual != null)
        {
            bool hasStart = controller != null &&
                !string.IsNullOrEmpty(controller.Configuration.startingMaterialId);
            bool hasPartner = controller != null &&
                !string.IsNullOrEmpty(controller.Configuration.secondReactantId);
            bool dosed = controller != null && controller.CatalystDropCount > 0;
            bool filled = hasStart || hasPartner || dosed;
            contentsVisual.enabled = vesselArt == null && IsInstalled && !lifted && filled;
            if (vesselArt != null)
                vesselArt.sprite = filled ? filledVesselArt : emptyVesselArt;
            contentsVisual.color = dosed
                ? controller.ChargedCatalystId == "water"
                    ? new Color(0.5f, 0.8f, 0.9f)
                    : new Color(0.94f, 0.7f, 0.42f)
                : hasStart && hasPartner
                    ? new Color(0.76f, 0.75f, 0.58f)
                    : hasStart ? new Color(0.8f, 0.82f, 0.71f)
                        : new Color(0.64f, 0.82f, 0.78f);
        }
    }
    public string InspectionMessage
    {
        get
        {
            if (controller == null) return "The reaction vessel is unavailable.";
            if (!controller.Configuration.bathPlaced && controller.Stage != ReactionSetupStage.Complete)
                return "Push the water bath to the support first. The inner reaction vessel must sit inside it.";
            if (!IsInstalled) return "Push the reaction vessel into the marked bath footprint. It holds the proposed mixture; bath water stays outside.";
            if (controller.IsHeating)
                return "The inner vessel is in the warm bath. Lifting it ends exposure immediately, even if the heater has already been parked.";
            if (controller.VesselLifted)
                return "The vessel was lifted from the bath. Its trial sample is now on the output shelf.";
            if (controller.Stage == ReactionSetupStage.Complete)
                return "The previous model run is complete. The reaction vessel remains seated inside its water bath.";
            return "The inner reaction vessel is seated in the outer water bath. The heater warms the bath from below; bath water stays outside the reaction vessel.";
        }
    }
    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null) return;
        if (controller.IsHeating)
        {
            controller.TryStopWarm(ModeledWarmStopMethod.VesselLift,
                out _, out string reason);
            ReactionSetupReagent.Show(interactionUI, reason);
            return;
        }
        if (jarCarry != null && jarCarry.HeldSource != null)
        {
            if (jarCarry.TryAddAtVessel(out string reason) && transferVisual != null)
            {
                transferVisual.color = contentsVisual != null ? contentsVisual.color : Color.white;
                transferVisual.enabled = true;
                transferUntil = Time.time + 0.55f;
            }
            Refresh();
            ReactionSetupReagent.Show(interactionUI, reason);
            return;
        }
        ReactionSetupReagent.Show(interactionUI, InspectionMessage);
    }
}
