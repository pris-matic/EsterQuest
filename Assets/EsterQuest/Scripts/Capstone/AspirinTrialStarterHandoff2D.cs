using TMPro;
using UnityEngine;

public enum AspirinTrialStarterHandoffKind
{
    DispatchShelf, AnalyzerFeed, DiagnosedShelf, SynthesisLoad
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialStarterHandoff2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialStarterHandoffKind kind;
    [SerializeField] private TMP_Text label;
    [SerializeField] private SpriteRenderer art;
    private bool focused;

    public AspirinTrialStarterHandoffKind Kind => kind;
    public override string PromptText => kind == AspirinTrialStarterHandoffKind.DispatchShelf
        ? "E: take selected starter" :
        kind == AspirinTrialStarterHandoffKind.AnalyzerFeed
            ? "E: feed starter to analyzer" :
        kind == AspirinTrialStarterHandoffKind.DiagnosedShelf
            ? "E: take diagnosed starter" : "E: load starter into rig";

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialStarterHandoffKind handoff, TMP_Text worldLabel,
        SpriteRenderer visual)
    {
        owner = controller; kind = handoff; label = worldLabel; art = visual;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        bool okay;
        switch (kind)
        {
            case AspirinTrialStarterHandoffKind.DispatchShelf:
                okay = owner.HoldStarterCarrier(owner.State.CurrentStarterCarrier);
                break;
            case AspirinTrialStarterHandoffKind.AnalyzerFeed:
                okay = owner.FeedAnalyzer();
                break;
            case AspirinTrialStarterHandoffKind.DiagnosedShelf:
                okay = owner.HoldDiagnosedCarrier();
                break;
            default:
                okay = owner.LoadSynthesis();
                break;
        }
        if (!okay) ui?.ShowMessage(owner.LastNotice);
        Refresh();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        Refresh();
    }

    private void Update() { if (owner != null) Refresh(); }

    public void Refresh()
    {
        if (owner == null) return;
        AspirinTrialState s = owner.State;
        bool ready = kind == AspirinTrialStarterHandoffKind.DispatchShelf
            ? s.CurrentStarterCarrier != null &&
              !ReferenceEquals(s.HeldStarterCarrier, s.CurrentStarterCarrier) &&
              !ReferenceEquals(s.FedAnalyzerCarrier, s.CurrentStarterCarrier)
            : kind == AspirinTrialStarterHandoffKind.AnalyzerFeed
                ? s.FedAnalyzerCarrier != null
                : kind == AspirinTrialStarterHandoffKind.DiagnosedShelf
                    ? s.CurrentDiagnosis != null &&
                      !ReferenceEquals(s.HeldDiagnosedCarrier, s.CurrentStarterCarrier) &&
                      !ReferenceEquals(s.LoadedSynthesisCarrier, s.CurrentStarterCarrier)
                    : s.LoadedSynthesisCarrier != null;
        if (art != null)
            art.color = focused ? new Color(1f, 0.91f, 0.36f) :
                ready ? new Color(0.38f, 0.82f, 0.71f) :
                new Color(0.44f, 0.55f, 0.57f);
        if (label != null)
        {
            string next = kind == AspirinTrialStarterHandoffKind.DispatchShelf
                ? ready ? "STARTER CARRIER\nE TAKE" : "STARTER CARRIER\nEMPTY"
                : kind == AspirinTrialStarterHandoffKind.AnalyzerFeed
                    ? ready ? "ANALYZER FEED\nLOADED" : "ANALYZER FEED\nE LOAD"
                    : kind == AspirinTrialStarterHandoffKind.DiagnosedShelf
                        ? ready ? "DIAGNOSED STARTER\nE TAKE" :
                            "DIAGNOSED STARTER\nEMPTY"
                        : ready ? "SYNTHESIS INPUT\nLOADED" :
                            "SYNTHESIS INPUT\nE LOAD";
            if (label.text != next) label.text = next;
        }
    }
}
