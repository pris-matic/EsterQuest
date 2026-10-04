using UnityEngine;

public enum ReactionSetupControlAction
{
    ElectricHeater,
    OpenFlameDecoy,
    CondenserStopper,
    ColdPreview,
    DryingJar,
    Reset,
    Compare
}

public sealed class ReactionSetupControl : InteractableObject
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupFlowNetwork2D network;
    [SerializeField] private ReactionSetupControlAction action;
    private bool stopperInPlace;
    private bool previewOn;

    public ReactionSetupControlAction Action => action;

    public void Configure(ReactionSetupController owner,
        ReactionSetupFlowNetwork2D flowNetwork, ReactionSetupControlAction kind)
    {
        controller = owner;
        network = flowNetwork;
        action = kind;
        promptText = "Press E to " + kind.ToString().Replace("Decoy", "").Replace("Stopper", " stopper");
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null)
        {
            ReactionSetupReagent.Show(interactionUI, "This model is unavailable.");
            return;
        }

        switch (action)
        {
            case ReactionSetupControlAction.ElectricHeater:
                if (controller.IsHeating)
                {
                    controller.StopHeat();
                    ReactionSetupReagent.Show(interactionUI,
                        "Heater off. An interrupted cycle does not produce a comparison result.");
                    return;
                }
                controller.SetHeaterMode(ReactionSetupHeaterMode.Electric);
                if (network != null)
                    controller.SetRoute(network.ReadSnapshot());
                ReactionSetupValidation result = controller.TryRun();
                ReactionSetupReagent.Show(interactionUI, result.message);
                return;

            case ReactionSetupControlAction.OpenFlameDecoy:
                controller.SetHeaterMode(ReactionSetupHeaterMode.OpenFlame);
                ReactionSetupValidation flame = controller.TryRun();
                ReactionSetupReagent.Show(interactionUI, flame.message);
                controller.SetHeaterMode(ReactionSetupHeaterMode.Off);
                return;

            case ReactionSetupControlAction.CondenserStopper:
                stopperInPlace = !stopperInPlace;
                controller.SetCondenserOpen(!stopperInPlace);
                ReactionSetupReagent.Show(interactionUI, stopperInPlace
                    ? "The condenser is capped. Heating a closed setup is unsafe."
                    : "The condenser is open again.");
                return;

            case ReactionSetupControlAction.ColdPreview:
                previewOn = !previewOn;
                network?.SetPreviewActive(previewOn);
                ReactionSetupReagent.Show(interactionUI, previewOn
                    ? "Cold-flow preview on. Follow both labelled liquid paths."
                    : "Cold-flow preview off.");
                return;

            case ReactionSetupControlAction.DryingJar:
                if (!controller.DryLatestSample())
                    ReactionSetupReagent.Show(interactionUI,
                        "Run a trial first. Drying afterward cannot change the reaction already recorded.");
                return;

            case ReactionSetupControlAction.Reset:
                if (controller.Stage == ReactionSetupComparisonStage.Complete)
                {
                    ReactionSetupReagent.Show(interactionUI,
                        "This comparison is complete. Review the two recorded mixtures.");
                    return;
                }
                controller.ResetAttempt();
                network?.ResetBridges();
                ReactionSetupReagent.Show(interactionUI,
                    "Two fresh, equal charges are ready. The local trials and route were reset.");
                return;

            case ReactionSetupControlAction.Compare:
                if (!controller.CompareResults())
                    ReactionSetupReagent.Show(interactionUI,
                        "Record both equal-charge trials before comparing their crude mixtures.");
                return;
        }
    }
}
