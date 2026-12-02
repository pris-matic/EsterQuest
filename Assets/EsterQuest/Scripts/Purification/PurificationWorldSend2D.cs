using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationWorldSend2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationBenchPanel2D panel;
    [SerializeField] private PurificationWorldRoute2D route;
    [SerializeField] private PurificationConveyorController2D conveyor;

    public void Configure(PurificationBenchController2D owner,
        PurificationBenchPanel2D closeUp, PurificationWorldRoute2D worldRoute)
    {
        bench = owner;
        panel = closeUp;
        route = worldRoute;
        promptText = "E: SEND sample through the conveyor";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public void Configure(PurificationBenchController2D owner,
        PurificationConveyorController2D choices, PurificationWorldRoute2D worldRoute)
    {
        bench = owner;
        conveyor = choices;
        route = worldRoute;
        panel = null;
        promptText = "E: SEND sample through the conveyor";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.IsActiveBay) return;
        Room5ProcessCamera2D processCamera = Room5ProcessCamera2D.FindOrCreate();
        if (processCamera != null && processCamera.IsBusy) return;
        PurificationActionButton2D.Play(gameObject);
        // Secure the overview and input lock before TrySend starts the presenter.
        // An unavailable camera must never leave a live sample run controllable.
        if (Application.isPlaying && bench.CanRun &&
            bench.RunState == PurificationBenchRunState.Editing && !bench.IsCompleted &&
            (processCamera == null || !processCamera.BeginPlayback(bench.transform)))
        {
            route?.SetStatus("Process view unavailable. SEND did not start; try again.");
            return;
        }
        if (bench.CanRun && bench.RunState == PurificationBenchRunState.Editing &&
            conveyor?.FirstMissing() is PurificationConveyorControlId missing)
        {
            route?.HighlightMissing(missing);
            string stopReason = "Choose " +
                PurificationConveyorController2D.ControlName(missing) + " before SEND.";
            if (!PlayIncomplete(processCamera, AspirinPathTo(missing), stopReason,
                    MissingSwitchPosition(missing)))
                route?.SetStatus(stopReason);
            return;
        }
        if (!bench.TrySend(out string reason, out PurificationPortId missingOutput))
        {
            if (bench.CanRun && bench.RunState == PurificationBenchRunState.Editing &&
                bench.WorkupChoices?.FirstMissing is PurificationEsterControlId workupMissing)
            {
                reason = "Choose " + PurificationEsterWorkupControl2D.ControlName(workupMissing) +
                    " before SEND.";
                if (PlayIncomplete(processCamera, WorkupPathTo(workupMissing), reason,
                        MissingSwitchPosition(workupMissing))) return;
            }
            processCamera?.EndPlayback();
            route?.SetStatus(reason);
            if (conveyor != null && conveyor.FirstMissing() is PurificationConveyorControlId control)
                route?.HighlightMissing(control);
            return;
        }
        route?.SetStatus("Sample travelling through the selected apparatus...");
        route?.RefreshRoute();
    }

    private bool PlayIncomplete(Room5ProcessCamera2D camera,
        IReadOnlyList<PurificationConveyorSegment2D> path, string reason,
        Vector2? missingSwitchPosition)
    {
        if (!Application.isPlaying || camera == null || !camera.IsBusy)
            return false;
        var presenter = bench.GetComponentInChildren<PurificationConveyorPresenter2D>();
        if (presenter == null)
        {
            camera.EndPlayback();
            return false;
        }
        route?.SetStatus("Sample travelling to the first unset switch...");
        presenter.ShowIncomplete(path, reason, missingSwitchPosition, () =>
        {
            route?.SetStatus(reason);
            camera.EndPlayback();
        });
        return true;
    }

    private Vector2? MissingSwitchPosition(PurificationConveyorControlId missing)
    {
        foreach (PurificationWorldSelector2D selector in
                 bench.GetComponentsInChildren<PurificationWorldSelector2D>(true))
            if (selector.ControlId == missing) return selector.transform.position;
        return null;
    }

    private Vector2? MissingSwitchPosition(PurificationEsterControlId missing)
    {
        foreach (PurificationEsterWorkupControl2D selector in
                 bench.GetComponentsInChildren<PurificationEsterWorkupControl2D>(true))
            if (selector.ControlId == missing) return selector.transform.position;
        return null;
    }

    private List<PurificationConveyorSegment2D> AspirinPathTo(
        PurificationConveyorControlId missing)
    {
        var path = new List<PurificationConveyorSegment2D>();
        if (conveyor == null || missing == PurificationConveyorControlId.Feed) return path;
        switch (conveyor.Choices.Feed)
        {
            case AspirinFeedChoice.Cool:
                Add(path, PurificationPortId.SourceOut, PurificationPortId.CoolIn);
                if (missing == PurificationConveyorControlId.FilterOutlet)
                    Add(path, PurificationPortId.CoolOut, PurificationPortId.FilterIn);
                break;
            case AspirinFeedChoice.Filter:
                Add(path, PurificationPortId.SourceOut, PurificationPortId.FilterIn);
                break;
            case AspirinFeedChoice.Direct:
                Add(path, PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
                break;
        }
        return path;
    }

    private List<PurificationConveyorSegment2D> WorkupPathTo(
        PurificationEsterControlId missing)
    {
        var path = new List<PurificationConveyorSegment2D>();
        if (bench.WorkupChoices == null) return path;
        Add(path, PurificationPortId.SourceOut, PurificationPortId.WorkupPreFilterIn);
        if (missing == PurificationEsterControlId.PreFilter) return path;
        Add(path, bench.WorkupChoices.PreFilter == WorkupUseChoice.Use
                ? PurificationPortId.WorkupPreFilterOut
                : PurificationPortId.WorkupPreFilterBypassOut,
            PurificationPortId.WorkupWashIn);
        if (missing == PurificationEsterControlId.Wash ||
            missing == PurificationEsterControlId.Outlet) return path;
        Add(path, bench.WorkupChoices.Outlet == WorkupOutletChoice.Aqueous
                ? PurificationPortId.WorkupAqueousOut
                : PurificationPortId.WorkupOrganicOut,
            PurificationPortId.WorkupDryerIn);
        if (missing == PurificationEsterControlId.Drying) return path;
        Add(path, bench.WorkupChoices.Drying == WorkupUseChoice.Use
                ? PurificationPortId.WorkupDryerOut
                : PurificationPortId.WorkupDryerBypassOut,
            PurificationPortId.WorkupDistillIn);
        return path;
    }

    private void Add(List<PurificationConveyorSegment2D> path,
        PurificationPortId output, PurificationPortId input)
    {
        PurificationConveyorSegment2D segment = route?.FindSegment(output, input);
        if (segment != null) path.Add(segment);
    }
}
