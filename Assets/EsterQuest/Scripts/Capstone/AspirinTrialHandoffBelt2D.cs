using TMPro;
using UnityEngine;

public enum AspirinTrialHandoffBeltKind
{
    StarterToPreparation,
    PreparedChargeToSynthesis,
    ReactionToIsolation,
    JarToPolishing,
    DiagnosticToMentor,
    PolishedToMentor
}

// The belt only shows where the current artifact is. The trial state owns it.
public sealed class AspirinTrialHandoffBelt2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialHandoffBeltKind kind;
    [SerializeField] private Transform inputEnd;
    [SerializeField] private Transform receivingEnd;
    [SerializeField] private SpriteRenderer movingArt;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private float travelSeconds = 1.2f;
    [SerializeField] private Vector2[] waypoints;

    private int artifactVersion;
    private bool hasSeenVersion;
    private bool inTransit;
    private bool arrived;
    private bool consumed;
    private float elapsed;
    private string artifactLabel = string.Empty;
    private Color artifactColor = Color.white;
    private AspirinTrialPolishedSample dispatchedPolished;
    private AspirinTrialController2D subscribedOwner;

    public AspirinTrialHandoffBeltKind Kind => kind;
    public bool IsInTransit => inTransit;
    public Vector2[] Waypoints => waypoints;
    public float TravelFraction => inTransit
        ? Mathf.Clamp01(elapsed / Mathf.Max(0.1f, travelSeconds))
        : arrived ? 1f : 0f;

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialHandoffBeltKind route, Transform input, Transform output,
        SpriteRenderer sampleArt, TMP_Text status, float duration = 1.2f)
    {
        Unsubscribe();
        owner = controller;
        kind = route;
        inputEnd = input;
        receivingEnd = output;
        movingArt = sampleArt;
        statusLabel = status;
        travelSeconds = Mathf.Max(0.1f, duration);
        waypoints = null;
        hasSeenVersion = false;
        Invalidate();
        Subscribe();
    }

    public void ConfigureWaypoints(params Vector2[] points)
    {
        if (points == null || points.Length < 2)
            throw new System.ArgumentException("A handoff needs two track points.");
        for (int i = 1; i < points.Length; i++)
            if (Mathf.Abs(points[i].x - points[i - 1].x) > 0.001f &&
                Mathf.Abs(points[i].y - points[i - 1].y) > 0.001f)
                throw new System.ArgumentException("Handoff tracks need 90-degree corners.");
        waypoints = points;
    }

    // A second dispatch of the same version must not make a duplicate sample.
    public bool HasSeenVersion(int versionToken) =>
        hasSeenVersion && artifactVersion == versionToken;

    public bool Dispatch(int versionToken, string label, Color color)
    {
        if (owner == null || inputEnd == null || receivingEnd == null ||
            !owner.IsActiveRoom || HasSeenVersion(versionToken) ||
            !IsCurrentLineage(versionToken, false)) return false;

        artifactVersion = versionToken;
        hasSeenVersion = true;
        inTransit = true;
        arrived = false;
        consumed = false;
        elapsed = 0f;
        artifactLabel = string.IsNullOrWhiteSpace(label) ? "SAMPLE" : label;
        artifactColor = color;
        dispatchedPolished = kind == AspirinTrialHandoffBeltKind.PolishedToMentor
            ? owner.State.CurrentPolishedSample : null;
        if (movingArt != null)
        {
            movingArt.transform.position = PositionOnTrack(0f);
            movingArt.color = artifactColor;
            movingArt.enabled = true;
        }
        Refresh();
        owner.RefreshHandoffObjective();
        GameAudioController.PlayCue(kind switch
        {
            AspirinTrialHandoffBeltKind.StarterToPreparation => GameAudioController.Cue.HandoffStarter,
            AspirinTrialHandoffBeltKind.PreparedChargeToSynthesis => GameAudioController.Cue.HandoffCharge,
            AspirinTrialHandoffBeltKind.ReactionToIsolation => GameAudioController.Cue.HandoffReaction,
            AspirinTrialHandoffBeltKind.JarToPolishing => GameAudioController.Cue.HandoffJar,
            AspirinTrialHandoffBeltKind.DiagnosticToMentor => GameAudioController.Cue.HandoffDiagnostic,
            AspirinTrialHandoffBeltKind.PolishedToMentor => GameAudioController.Cue.HandoffPolished,
            _ => GameAudioController.Cue.HandoffStarter
        });
        return true;
    }

    public bool HasArrived(int currentVersionToken) =>
        arrived && !consumed && artifactVersion == currentVersionToken &&
        owner != null && owner.IsActiveRoom &&
        IsCurrentLineage(currentVersionToken);

    public bool TryConsume(int currentVersionToken)
    {
        // The receiver may advance the state version before acknowledging
        // pickup, so this only checks the version that arrived at the end.
        if (!arrived || consumed || artifactVersion != currentVersionToken)
            return false;
        consumed = true;
        arrived = false;
        inTransit = false;
        if (movingArt != null) movingArt.enabled = false;
        Refresh();
        return true;
    }

    public void Invalidate()
    {
        inTransit = false;
        arrived = false;
        consumed = false;
        elapsed = 0f;
        artifactLabel = string.Empty;
        dispatchedPolished = null;
        if (movingArt != null) movingArt.enabled = false;
        Refresh();
    }

    private void Update()
    {
        if (kind == AspirinTrialHandoffBeltKind.StarterToPreparation &&
            owner != null && owner.IsActiveRoom &&
            owner.State.CurrentStarterCarrier is AspirinTrialStarterCarrier carrier &&
            !HasSeenVersion(carrier.SelectionVersion))
            OnStarterDispatched(carrier);

        if ((inTransit || arrived) && !IsCurrentLineage(artifactVersion))
        {
            Invalidate();
            return;
        }
        if (!inTransit || owner == null || !owner.IsActiveRoom) return;

        elapsed += Time.deltaTime;
        float fraction = Mathf.Clamp01(elapsed / travelSeconds);
        if (movingArt != null)
            movingArt.transform.position = PositionOnTrack(fraction);
        if (fraction >= 1f)
        {
            inTransit = false;
            arrived = true;
            Refresh();
            if (kind == AspirinTrialHandoffBeltKind.ReactionToIsolation &&
                owner.ReceiveReactionAtIsolation(artifactVersion))
                TryConsume(artifactVersion);
            owner.RefreshHandoffObjective();
        }
    }

    private bool IsCurrentLineage(int versionToken,
        bool requireDispatchedIdentity = true)
    {
        if (owner == null) return false;
        AspirinTrialState state = owner.State;
        switch (kind)
        {
            case AspirinTrialHandoffBeltKind.StarterToPreparation:
                return state.CurrentStarterCarrier != null &&
                    state.SelectionVersion == versionToken &&
                    state.CurrentStarterCarrier.SelectionVersion == versionToken;
            case AspirinTrialHandoffBeltKind.PreparedChargeToSynthesis:
                return state.CurrentPreparedCharge != null &&
                    state.PreparationVersion == versionToken &&
                    state.CurrentPreparedCharge.PreparationVersion == versionToken;
            case AspirinTrialHandoffBeltKind.ReactionToIsolation:
                return state.CurrentReaction != null &&
                    state.RunVersion == versionToken &&
                    state.CurrentReaction.RunVersion == versionToken;
            case AspirinTrialHandoffBeltKind.JarToPolishing:
            case AspirinTrialHandoffBeltKind.DiagnosticToMentor:
                return state.CurrentJar != null &&
                    state.SendVersion == versionToken &&
                    state.CurrentJar.SendVersion == versionToken &&
                    state.CurrentJar.HasRetainedCrystals ==
                    (kind == AspirinTrialHandoffBeltKind.JarToPolishing);
            case AspirinTrialHandoffBeltKind.PolishedToMentor:
                return state.CurrentPolishedSample != null &&
                    (!requireDispatchedIdentity ||
                     ReferenceEquals(state.CurrentPolishedSample, dispatchedPolished)) &&
                    state.WorkupVersion == versionToken &&
                    (state.CurrentPolishedSample.IsDry ||
                     state.CurrentPolishedSample.Outcome ==
                     AspirinTrialPolishOutcome.NoCrystals);
            default: return false;
        }
    }

    private Vector2 PositionOnTrack(float progress)
    {
        if (waypoints == null || waypoints.Length < 2)
            return Vector2.Lerp(inputEnd.position, receivingEnd.position,
                Mathf.Clamp01(progress));
        float length = 0f;
        for (int i = 1; i < waypoints.Length; i++)
            length += Vector2.Distance(waypoints[i - 1], waypoints[i]);
        float remaining = Mathf.Clamp01(progress) * length;
        for (int i = 1; i < waypoints.Length; i++)
        {
            float segment = Vector2.Distance(waypoints[i - 1], waypoints[i]);
            if (remaining <= segment || i == waypoints.Length - 1)
                return Vector2.Lerp(waypoints[i - 1], waypoints[i],
                    segment <= 0f ? 1f : remaining / segment);
            remaining -= segment;
        }
        return waypoints[waypoints.Length - 1];
    }

    private void OnEnable()
    {
        Subscribe();
        if (movingArt != null)
            movingArt.enabled = inTransit || arrived;
    }

    private void OnDisable()
    {
        Unsubscribe();
        if (movingArt != null) movingArt.enabled = false;
    }

    private void Subscribe()
    {
        if (owner == null || subscribedOwner == owner) return;
        Unsubscribe();
        owner.StateChanged += OnStateChanged;
        if (kind == AspirinTrialHandoffBeltKind.StarterToPreparation)
            owner.StarterDispatched += OnStarterDispatched;
        subscribedOwner = owner;
    }

    private void Unsubscribe()
    {
        if (subscribedOwner == null) return;
        subscribedOwner.StateChanged -= OnStateChanged;
        subscribedOwner.StarterDispatched -= OnStarterDispatched;
        subscribedOwner = null;
    }

    private void OnStateChanged()
    {
        if ((inTransit || arrived) && !IsCurrentLineage(artifactVersion))
            Invalidate();
    }

    private void OnStarterDispatched(AspirinTrialStarterCarrier carrier)
    {
        if (carrier == null) return;
        string name = carrier.Starter == AspirinTrialStarter.SalicylicAcid
            ? "SALICYLIC ACID" :
            carrier.Starter == AspirinTrialStarter.BenzoicAcid
                ? "BENZOIC ACID" :
            carrier.Starter == AspirinTrialStarter.MethylSalicylate
                ? "METHYL SALICYLATE" : "PHENOL";
        Dispatch(carrier.SelectionVersion, name,
            new Color(0.4f, 0.7f, 0.85f));
    }

    private void Refresh()
    {
        if (statusLabel == null) return;
        string next = inTransit ? artifactLabel + "\nMOVING TO INTAKE" :
            arrived ? artifactLabel + "\nAT RECEIVING END" :
            "RECEIVING END\nEMPTY";
        if (statusLabel.text != next) statusLabel.text = next;
    }
}
