using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialSample2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private bool reaction;
    [SerializeField] private bool polished;
    [SerializeField] private TMP_Text label;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private Vector2 wetWorkupPosition;
    [SerializeField] private Vector2 dryWorkupPosition;
    [SerializeField] private Vector2 wetWorkupLabelPosition;
    [SerializeField] private Vector2 dryWorkupLabelPosition;
    [SerializeField] private bool hasWorkupPositions;
    [SerializeField] private AspirinTrialHandoffBelt2D outgoingBelt;
    private bool focused;

    public bool IsReactionShelf => reaction;
    public Vector2 WetWorkupPosition => wetWorkupPosition;
    public Vector2 DryWorkupPosition => dryWorkupPosition;
    public override string PromptText
    {
        get
        {
            if (owner == null) return "Sample shelf";
            AspirinTrialState state = owner.State;
            if (reaction)
                return state.CurrentReaction == null ? "Reaction vial not ready" :
                    outgoingBelt != null ? "E: send reaction vial to isolation" :
                    "E: take reaction vial";
            if (polished)
            {
                if (state.CurrentPolishedSample == null) return "Filter output empty";
                if (!state.CurrentPolishedSample.IsDry &&
                    state.CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals)
                    return "Wet solid stays on the filter; wash and dry it";
                return state.CurrentPolishedSample.Outcome ==
                    AspirinTrialPolishOutcome.NoCrystals
                    ? "E: take empty collector" : "E: take polished sample";
            }
            if (state.CurrentJar == null) return "Crude collector empty";
            if (outgoingBelt != null)
                return state.CurrentJar.HasRetainedCrystals
                    ? "E: send cold-rinsed crude solid to polishing"
                    : "E: take diagnostic collector";
            return state.CurrentJar.HasRetainedCrystals
                ? "E: take crude first-pass solid" : "E: take diagnostic collector";
        }
    }

    public void Configure(AspirinTrialController2D controller, bool isReaction,
        TMP_Text worldLabel, SpriteRenderer visual)
    {
        owner = controller; reaction = isReaction; polished = false;
        label = worldLabel; art = visual;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }
    public void ConfigurePolished(AspirinTrialController2D controller,
        TMP_Text worldLabel, SpriteRenderer visual)
    {
        owner = controller; reaction = false; polished = true;
        label = worldLabel; art = visual;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }
    public void ConfigureHandoffs(AspirinTrialHandoffBelt2D primary,
        AspirinTrialHandoffBelt2D diagnostic)
    {
        outgoingBelt = primary;
        Refresh();
    }
    public void ConfigureWorkupPositions(Vector2 wet, Vector2 dry,
        Vector2 wetLabel, Vector2 dryLabel)
    {
        wetWorkupPosition = wet;
        dryWorkupPosition = dry;
        wetWorkupLabelPosition = wetLabel;
        dryWorkupLabelPosition = dryLabel;
        hasWorkupPositions = true;
        Refresh();
    }
    public void Refresh()
    {
        if (owner == null) return;
        AspirinTrialState state = owner.State;
        if (polished && hasWorkupPositions)
        {
            bool dryOutput = state.CurrentPolishedSample == null ||
                state.CurrentPolishedSample.IsDry;
            transform.position = dryOutput ? dryWorkupPosition : wetWorkupPosition;
            if (label != null)
                label.transform.position = dryOutput
                    ? dryWorkupLabelPosition : wetWorkupLabelPosition;
        }
        bool ready = reaction ? state.CurrentReaction != null :
            polished ? state.CurrentPolishedSample != null :
            state.CurrentJar != null;
        bool held = reaction ? ReferenceEquals(state.HeldReaction, state.CurrentReaction) && ready :
            polished ? ReferenceEquals(state.HeldPolishedSample, state.CurrentPolishedSample) && ready :
            ReferenceEquals(state.HeldResult, state.CurrentJar) && ready;
        bool loaded = !reaction && !polished && ready &&
            ReferenceEquals(state.FedPolishingJar, state.CurrentJar);
        bool emptyCollector = polished && ready &&
            state.CurrentPolishedSample.Outcome == AspirinTrialPolishOutcome.NoCrystals;
        AspirinTrialHandoffBelt2D activeBelt = polished ||
            !reaction && ready && !state.CurrentJar.HasRetainedCrystals
                ? null : outgoingBelt;
        int version = reaction ? state.RunVersion :
            polished ? state.WorkupVersion : state.SendVersion;
        bool sent = ready && activeBelt != null && activeBelt.HasSeenVersion(version);
        bool wetAtFilter = polished && ready &&
            !state.CurrentPolishedSample.IsDry && !emptyCollector;
        BoxCollider2D reach = GetComponent<BoxCollider2D>();
        if (reach != null) reach.enabled = !wetAtFilter;
        if (art != null)
        {
            art.enabled = !held && !loaded && !sent && !wetAtFilter;
            art.color = focused ? new Color(1f, 0.91f, 0.35f) :
            emptyCollector ? new Color(0.55f, 0.66f, 0.7f) :
            ready && !loaded ? new Color(0.38f, 0.84f, 0.75f) :
            new Color(0.48f, 0.57f, 0.58f);
        }
        if (label != null)
        {
            label.enabled = !wetAtFilter;
            label.text = sent ? "SAMPLE SENT\nFOLLOW THE BELT" : reaction
                ? !ready ? "TRIAL VIAL\nEMPTY" : held ? "TRIAL VIAL\nIN HAND" :
                    owner.State.CurrentReaction.ContainsAspirin
                        ? outgoingBelt != null ? "CRUDE VIAL\nE SEND" : "CRUDE VIAL\nE TAKE"
                        : outgoingBelt != null ? "TRIAL VIAL\nE SEND" : "TRIAL VIAL\nE TAKE"
                : polished ? !ready ? "FILTER OUTPUT\nEMPTY" :
                    emptyCollector ? held
                        ? "EMPTY COLLECTOR\nIN HAND" : "EMPTY COLLECTOR\nE TAKE" :
                    held ? state.CurrentPolishedSample.IsDry
                        ? "DRY SAMPLE\nIN HAND" : "WET SAMPLE\nIN HAND" :
                    owner.State.CurrentPolishedSample.IsDry
                        ? "DRY SAMPLE\nE TAKE" : "WET SAMPLE\nON FILTER"
                : !ready ? "CRUDE COLLECTOR\nEMPTY" :
                    loaded ? "JAR LOADED\nAT POLISHING" :
                    held ? state.CurrentJar.HasRetainedCrystals
                        ? "CRUDE SOLID\nIN HAND" : "DIAGNOSTIC JAR\nIN HAND" :
                    state.CurrentJar.HasRetainedCrystals
                        ? state.CurrentJar.FirstRinse == AspirinTrialRinse.Cold
                            ? outgoingBelt != null ? "CRUDE SOLID\nCOLD-RINSED · E SEND"
                                : "CRUDE SOLID\nCOLD-RINSED · E TAKE"
                            : outgoingBelt != null ? "CRUDE SOLID\nE SEND" : "CRUDE SOLID\nE TAKE"
                        : "NO RETAINED SOLID\nE TAKE FOR CHECK";
        }
    }
    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus; Refresh();
    }
    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        AspirinTrialState state = owner.State;
        if (reaction && state.CurrentReaction == null ||
            polished && state.CurrentPolishedSample == null ||
            !reaction && !polished && state.CurrentJar == null)
        {
            owner.Notice("No result is ready on this shelf yet. Complete the current station first.");
            ui?.ShowMessage(owner.LastNotice);
            Refresh();
            return;
        }
        AspirinTrialHandoffBelt2D route = polished ||
            !reaction && state.CurrentJar?.HasRetainedCrystals == false
                ? null : outgoingBelt;
        if (polished && state.CurrentPolishedSample != null &&
            !state.CurrentPolishedSample.IsDry &&
            state.CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals)
        {
            owner.Notice("The wet solid stays on the suction filter for its final wash and drying step.");
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        if (route != null && (reaction || !polished ||
            state.CurrentPolishedSample?.IsDry == true ||
            state.CurrentPolishedSample?.Outcome == AspirinTrialPolishOutcome.NoCrystals))
        {
            bool appliedFirstRinse = false;
            if (!reaction && !polished && state.CurrentJar?.HasRetainedCrystals == true &&
                state.CurrentJar.FirstRinse == AspirinTrialRinse.Unset)
            {
                if (!owner.RinseCrude(AspirinTrialRinse.Cold))
                {
                    ui?.ShowMessage(owner.LastNotice);
                    return;
                }
                appliedFirstRinse = true;
            }
            int version = reaction ? state.RunVersion :
                polished ? state.WorkupVersion : state.SendVersion;
            bool sent = route.Dispatch(version,
                reaction ? "TRIAL VIAL" : polished ? "POLISHED SAMPLE" :
                    state.CurrentJar.HasRetainedCrystals
                        ? state.CurrentJar.FirstRinse == AspirinTrialRinse.Cold
                            ? "COLD-RINSED CRUDE SOLID" : "CRUDE SOLID"
                        : "DIAGNOSTIC JAR",
                reaction ? new Color(0.47f, 0.8f, 0.94f) :
                    polished ? new Color(0.54f, 0.85f, 0.7f) :
                    new Color(0.8f, 0.72f, 0.53f));
            owner.Notice(sent ? appliedFirstRinse
                ? "A brief cold rinse washed the retained solid; the current crude jar is moving to polishing."
                : "The current sample is moving on the belt. Follow it to the receiving station." :
                "This sample is already on its way, or an upstream choice changed. Make a current result before sending again.");
            if (!sent) ui?.ShowMessage(owner.LastNotice);
            Refresh();
            return;
        }
        bool taken = reaction
            ? owner.HoldReaction(owner.State.CurrentReaction)
            : polished ? owner.HoldPolished(owner.State.CurrentPolishedSample)
            : owner.HoldResult(owner.State.CurrentJar);
        if (taken && reaction)
            owner.Notice(owner.State.CurrentReaction.Observation);
        if (!taken) ui?.ShowMessage(owner.LastNotice);
        Refresh();
    }
}
