using TMPro;
using UnityEngine;

public enum AspirinTrialFilterSetupAction
{
    MatchingPaper, UndersizedPaper, VacuumHose, CyclePaper, PaperFeedRoute
}

// The paper feeder chooses a visible track into the guarded first filter.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialFilterSetup2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialFilterSetupAction action;
    [SerializeField] private SpriteRenderer switchArt;
    [SerializeField] private TMP_Text stateLabel;
    [SerializeField] private SpriteRenderer fittedPaper;
    [SerializeField] private SpriteRenderer vacuumHose;
    [SerializeField] private SpriteRenderer earlyFittedPaper;
    [SerializeField] private SpriteRenderer earlyVacuumHose;
    [SerializeField] private AspirinTrialRail2D matchingFeedRail;
    [SerializeField] private AspirinTrialRail2D smallFeedRail;
    [SerializeField] private Vector3 fullPaperScale;
    [SerializeField] private Vector3 fullEarlyPaperScale;
    [SerializeField] private Color stationColor = new Color(0.12f, 0.50f, 0.42f);
    private bool focused;

    public void SetStationColor(Color color)
    {
        stationColor = color;
        Refresh();
    }

    public override string PromptText => action == AspirinTrialFilterSetupAction.VacuumHose
        ? "E: connect or disconnect first-filter vacuum line"
        : action == AspirinTrialFilterSetupAction.PaperFeedRoute
            ? "E: choose which paper feed enters the first filter"
        : action == AspirinTrialFilterSetupAction.CyclePaper
            ? "E: change first-filter paper fitting"
            : action == AspirinTrialFilterSetupAction.MatchingPaper
                ? "E: fit matching paper in first filter"
                : "E: fit undersized paper in first filter";

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialFilterSetupAction setupAction, SpriteRenderer visual,
        TMP_Text label, SpriteRenderer paperArt, SpriteRenderer hoseArt,
        SpriteRenderer earlyPaperArt = null, SpriteRenderer earlyHoseArt = null,
        AspirinTrialRail2D matchingRail = null, AspirinTrialRail2D smallRail = null)
    {
        Unsubscribe();
        owner = controller;
        action = setupAction;
        switchArt = visual;
        stateLabel = label;
        fittedPaper = paperArt;
        vacuumHose = hoseArt;
        earlyFittedPaper = earlyPaperArt;
        earlyVacuumHose = earlyHoseArt;
        matchingFeedRail = matchingRail;
        smallFeedRail = smallRail;
        if (fittedPaper != null && fullPaperScale == Vector3.zero)
            fullPaperScale = fittedPaper.transform.localScale;
        if (earlyFittedPaper != null && fullEarlyPaperScale == Vector3.zero)
            fullEarlyPaperScale = earlyFittedPaper.transform.localScale;
        GetComponent<BoxCollider2D>().isTrigger = false;
        Subscribe();
        Refresh();
    }

    private void OnEnable() { Subscribe(); Refresh(); }
    private void OnDisable() { Unsubscribe(); }
    private void Subscribe()
    {
        if (owner == null) return;
        owner.StateChanged -= Refresh;
        owner.StateChanged += Refresh;
    }
    private void Unsubscribe()
    {
        if (owner != null) owner.StateChanged -= Refresh;
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (action == AspirinTrialFilterSetupAction.VacuumHose)
            owner.ToggleFilterVacuum();
        else if (action == AspirinTrialFilterSetupAction.PaperFeedRoute)
            owner.FitFilterPaper(owner.State.FilterPaper == AspirinTrialFilterPaper.Matching
                ? AspirinTrialFilterPaper.Undersized
                : AspirinTrialFilterPaper.Matching);
        else if (action == AspirinTrialFilterSetupAction.CyclePaper)
            owner.FitFilterPaper(owner.State.FilterPaper switch
            {
                AspirinTrialFilterPaper.Unset => AspirinTrialFilterPaper.Matching,
                AspirinTrialFilterPaper.Matching => AspirinTrialFilterPaper.Undersized,
                _ => AspirinTrialFilterPaper.Unset
            });
        else
            owner.FitFilterPaper(action == AspirinTrialFilterSetupAction.MatchingPaper
                ? AspirinTrialFilterPaper.Matching
                : AspirinTrialFilterPaper.Undersized);
        Refresh();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        Refresh();
    }

    public void Refresh()
    {
        if (owner == null) return;
        AspirinTrialState state = owner.State;
        if (action == AspirinTrialFilterSetupAction.PaperFeedRoute)
        {
            matchingFeedRail?.SetSelected(state.FilterPaper == AspirinTrialFilterPaper.Matching);
            smallFeedRail?.SetSelected(state.FilterPaper == AspirinTrialFilterPaper.Undersized);
        }
        bool selected = action == AspirinTrialFilterSetupAction.VacuumHose
            ? state.VacuumConnected
            : action == AspirinTrialFilterSetupAction.PaperFeedRoute
                ? state.FilterPaper != AspirinTrialFilterPaper.Unset
            : action == AspirinTrialFilterSetupAction.CyclePaper
                ? state.FilterPaper != AspirinTrialFilterPaper.Unset
                : action == AspirinTrialFilterSetupAction.MatchingPaper
                    ? state.FilterPaper == AspirinTrialFilterPaper.Matching
                    : state.FilterPaper == AspirinTrialFilterPaper.Undersized;
        if (switchArt != null)
            switchArt.color = focused ? new Color(1f, 0.91f, 0.35f) :
                (action == AspirinTrialFilterSetupAction.CyclePaper ||
                 action == AspirinTrialFilterSetupAction.PaperFeedRoute) &&
                state.FilterPaper == AspirinTrialFilterPaper.Undersized
                    ? new Color(0.93f, 0.56f, 0.30f) :
                stationColor;
        if (stateLabel != null)
            stateLabel.text = action == AspirinTrialFilterSetupAction.VacuumHose
                ? state.VacuumConnected ? "VACUUM COUPLER\nCONNECTED" : "VACUUM COUPLER\nE CONNECT"
                : action == AspirinTrialFilterSetupAction.PaperFeedRoute
                    ? state.FilterPaper == AspirinTrialFilterPaper.Matching
                        ? "PAPER FEED\nFITTING ROUTE"
                        : state.FilterPaper == AspirinTrialFilterPaper.Undersized
                            ? "PAPER FEED\nSMALL ROUTE"
                            : "PAPER FEED\nE CHOOSE"
                : action == AspirinTrialFilterSetupAction.CyclePaper
                    ? state.FilterPaper == AspirinTrialFilterPaper.Matching
                        ? "PAPER FIT: MATCHING\nE TRY SMALL"
                        : state.FilterPaper == AspirinTrialFilterPaper.Undersized
                            ? "PAPER FIT: SMALL\nE REMOVE"
                            : "FILTER PAPER\nE FIT MATCHING"
                : action == AspirinTrialFilterSetupAction.MatchingPaper
                    ? selected ? "FITTING PAPER\nSEATED" : "FITTING PAPER\nE FIT"
                    : selected ? "SMALL PAPER\nSEATED · GAP" : "SMALL PAPER\nE FIT";
        bool earlyRoute = state.Separation == AspirinTrialSeparation.FilterBeforeCooling;
        RefreshPaper(fittedPaper, fullPaperScale, state.FilterPaper, !earlyRoute);
        RefreshPaper(earlyFittedPaper, fullEarlyPaperScale,
            state.FilterPaper, earlyRoute);
        if (vacuumHose != null)
            vacuumHose.enabled = state.VacuumConnected && !earlyRoute;
        if (earlyVacuumHose != null)
            earlyVacuumHose.enabled = state.VacuumConnected && earlyRoute;
    }

    private static void RefreshPaper(SpriteRenderer art, Vector3 fullScale,
        AspirinTrialFilterPaper paper, bool selectedRoute)
    {
        if (art == null) return;
        art.enabled = selectedRoute && paper != AspirinTrialFilterPaper.Unset;
        if (fullScale != Vector3.zero)
            art.transform.localScale = paper == AspirinTrialFilterPaper.Undersized
                ? fullScale * 0.6f : fullScale;
        art.color = paper == AspirinTrialFilterPaper.Undersized
            ? new Color(1f, 0.65f, 0.36f) :
            new Color(0.96f, 0.95f, 0.77f);
    }
}
