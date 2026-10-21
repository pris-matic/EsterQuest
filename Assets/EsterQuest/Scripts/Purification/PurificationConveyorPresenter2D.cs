using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Runs the evaluator's observed streams on the selected world tracks. The
// close-up is reserved for inspecting the finished result.
public sealed class PurificationConveyorPresenter2D : MonoBehaviour, IPurificationSamplePresenter
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationBenchPanel2D resultPanel;
    [SerializeField] private PurificationWorldRoute2D display;
    [SerializeField] private TMP_Text observationLabel;
    [SerializeField] private TMP_Text resultScreenLabel;

    private readonly List<GameObject> markers = new List<GameObject>();
    private readonly List<PurificationConveyorSegment2D> travelling =
        new List<PurificationConveyorSegment2D>();
    private readonly List<PurificationConveyorSegment2D> delivered =
        new List<PurificationConveyorSegment2D>();
    private Coroutine motion;
    private int generation;

    public bool IsPlaying => motion != null;
    public int VisibleMarkerCount => markers.Count;

    public void Configure(PurificationBenchController2D owner,
        PurificationBenchPanel2D panel, PurificationWorldRoute2D routeDisplay)
    {
        Configure(owner, panel, routeDisplay, null);
    }

    public void Configure(PurificationBenchController2D owner,
        PurificationBenchPanel2D panel, PurificationWorldRoute2D routeDisplay,
        TMP_Text caption)
    {
        bench = owner;
        resultPanel = panel;
        display = routeDisplay;
        observationLabel = caption;
        ClearMotion();
        delivered.Clear();
    }

    public void ConfigureWorldScreen(TMP_Text screen)
    {
        resultScreenLabel = screen;
        SetScreen("NO RESULT\nCHOOSE + SEND");
    }

    public void ShowStep(PurificationStep step, Action onShown)
    {
        if (step == null) throw new ArgumentNullException(nameof(step));
        ClearMotion();
        if (!Application.isPlaying || display == null || bench == null)
        {
            SetCaption(step.Caption);
            onShown?.Invoke();
            return;
        }
        int run = generation;
        motion = StartCoroutine(AnimateStep(step, onShown, run));
    }

    // A route with an unset switch is a physical dry run, not a chemistry result.
    // Travel only on the chosen tracks up to that switch, then leave the reason
    // visible in the world while SEND restores the normal camera and controls.
    public void ShowIncomplete(IReadOnlyList<PurificationConveyorSegment2D> path,
        string reason, Vector2? missingSwitchPosition, Action onStopped)
    {
        ClearMotion();
        if (!Application.isPlaying || display == null)
        {
            SetCaption(reason);
            SetScreen("ROUTE STOPPED\nNO RESULT");
            onStopped?.Invoke();
            return;
        }
        int run = generation;
        motion = StartCoroutine(AnimateIncomplete(path, reason, missingSwitchPosition,
            onStopped, run));
    }

    public void RenderCompleted(PurificationChainResult result)
    {
        ClearMotion();
        delivered.Clear();
        display?.ShowResult(result);
        SetScreen("RESULT JAR READY\nTAKE TO D");
        SetCaption("The run is complete. Take its sealed jar to Senior Chemist D for an explanation.");
        Room5ProcessCamera2D.FindOrCreate()?.EndPlayback();
    }

    public void ResetView()
    {
        ClearMotion();
        delivered.Clear();
        display?.ShowResult(null);
        SetScreen("NO RESULT\nCHOOSE + SEND");
        SetCaption(string.Empty);
        resultPanel?.ResetDisplay();
        Room5ProcessCamera2D.FindOrCreate()?.EndPlayback();
    }

    public void ShowWorldInspection()
    {
        if (bench?.LastResult == null) return;
        SetScreen(bench.RunState == PurificationBenchRunState.Completed
            ? "CHECK COMPLETE" : "TAKE RESULT JAR TO D");
        SetCaption("Senior Chemist D checks the result jar at the table.");
    }

    public void ShowWorldNotice(string screen, string explanation)
    {
        SetScreen(screen);
        SetCaption(explanation);
    }

    public void RouteChanged()
    {
        if (bench != null && bench.LastResult != null &&
            bench.RunState == PurificationBenchRunState.Editing)
        {
            SetScreen("PREVIOUS RESULT\nSEND NEW ROUTE");
            SetCaption("Previous run shown. Press SEND to test the changed route.");
        }
    }

    private IEnumerator AnimateStep(PurificationStep step, Action onShown, int run)
    {
        if (delivered.Count == 0)
            yield return new WaitForSecondsRealtime(0.5f);
        if (run != generation) yield break;
        PurificationConveyorSegment2D inbound = FindInbound(step.Station);
        if (inbound != null && !delivered.Contains(inbound))
        {
            var sample = NewMarker("SAMPLE", new Color(0.99f, 0.83f, 0.38f));
            yield return MoveTogether(new[] { new MovingStream(sample, inbound) }, 0.55f);
            RemoveMarker(sample);
        }
        if (run != generation) yield break;
        SetCaption(step.Caption);
        yield return new WaitForSecondsRealtime(0.55f);

        var split = new List<MovingStream>();
        foreach (PurificationStream stream in step.StreamsAfterStep)
        {
            if (!IsOutputOf(step.Station, stream.Outlet)) continue;
            PurificationConveyorSegment2D segment = display.FindSegment(stream.Outlet,
                stream.Destination);
            if (segment == null) continue;
            string name = stream.Phase == PurificationPhase.Aqueous ? "WATER" :
                stream.Phase == PurificationPhase.Organic ? "ORGANIC" :
                stream.Phase == PurificationPhase.RetainedSolid ? "SOLID" :
                stream.Phase == PurificationPhase.Filtrate ? "FILTRATE" : "SAMPLE";
            split.Add(new MovingStream(NewMarker(name, ColorFor(stream.Phase)), segment));
        }
        if (split.Count > 0) yield return MoveTogether(split, 0.62f);
        delivered.Clear();
        foreach (MovingStream stream in split) delivered.Add(stream.Segment);
        foreach (MovingStream stream in split) RemoveMarker(stream.Marker);
        if (run != generation) yield break;
        onShown?.Invoke();
        yield return new WaitForSecondsRealtime(0.25f);
        if (run != generation) yield break;
        motion = null;
        bench.AdvanceRunStep();
    }

    private IEnumerator AnimateIncomplete(IReadOnlyList<PurificationConveyorSegment2D> path,
        string reason, Vector2? missingSwitchPosition, Action onStopped, int run)
    {
        // Let the camera finish opening before the sample starts moving.
        yield return new WaitForSecondsRealtime(0.5f);
        if (run != generation) yield break;
        GameObject sample = NewMarker("SAMPLE", new Color(0.99f, 0.83f, 0.38f));
        if (path != null && path.Count > 0 && path[0] != null)
            sample.transform.position = Position(path[0].Waypoints, 0f);
        else
        {
            Transform source = display.transform.Find("SourceStation");
            if (source != null) sample.transform.position = source.position;
        }
        if (path != null)
            foreach (PurificationConveyorSegment2D segment in path)
            {
                if (segment == null) continue;
                yield return MoveTogether(new[] { new MovingStream(sample, segment) }, 0.48f);
                if (run != generation) yield break;
            }
        GameObject beacon = null;
        if (missingSwitchPosition.HasValue)
        {
            beacon = NewMarker("SET THIS LEVER", new Color(1f, 0.58f, 0.13f));
            beacon.name = "Missing switch beacon";
            beacon.transform.SetParent(bench.transform);
            beacon.transform.position = missingSwitchPosition.Value;
        }
        SetCaption(reason);
        SetScreen("ROUTE STOPPED\nNO RESULT");
        yield return new WaitForSecondsRealtime(0.95f);
        if (run != generation) yield break;
        RemoveMarker(sample);
        RemoveMarker(beacon);
        motion = null;
        onStopped?.Invoke();
    }

    private PurificationConveyorSegment2D FindInbound(PurificationStation station)
    {
        PurificationPortId input;
        switch (station)
        {
            case PurificationStation.Cooling: input = PurificationPortId.CoolIn; break;
            case PurificationStation.Filtering: input = PurificationPortId.FilterIn; break;
            case PurificationStation.DirectReceiver: input = PurificationPortId.DirectReceiverIn; break;
            case PurificationStation.ExtractionPass1: input = PurificationPortId.Extraction1In; break;
            case PurificationStation.ExtractionPass2: input = PurificationPortId.Extraction2In; break;
            case PurificationStation.DiagnosticFilter: input = PurificationPortId.FilterIn; break;
            case PurificationStation.Distillation: input = PurificationPortId.DistillationIn; break;
            case PurificationStation.WorkupPreFilter: input = PurificationPortId.WorkupPreFilterIn; break;
            case PurificationStation.WorkupWash: input = PurificationPortId.WorkupWashIn; break;
            case PurificationStation.WorkupDrying: input = PurificationPortId.WorkupDryerIn; break;
            case PurificationStation.WorkupFinalDistillation: input = PurificationPortId.WorkupDistillIn; break;
            default: return null;
        }
        if (bench?.Route?.Stage == PurificationChainStage.Extraction)
            return display.FindBrightInbound(input);
        if (bench?.Route == null) return null;
        foreach (PurificationLink link in bench.Route.Links)
            if (link.Input == input) return display.FindSegment(link.Output, link.Input);
        return null;
    }

    private static bool IsOutputOf(PurificationStation station, PurificationPortId output)
    {
        switch (station)
        {
            case PurificationStation.Cooling: return output == PurificationPortId.CoolOut;
            case PurificationStation.Filtering:
            case PurificationStation.DiagnosticFilter:
                return output == PurificationPortId.FilterSolidOut || output == PurificationPortId.FilterLiquidOut;
            case PurificationStation.ExtractionPass1:
                return output == PurificationPortId.Extraction1AqueousOut ||
                    output == PurificationPortId.Extraction1OrganicOut;
            case PurificationStation.ExtractionPass2:
                return output == PurificationPortId.Extraction2AqueousOut ||
                    output == PurificationPortId.Extraction2OrganicOut;
            case PurificationStation.WorkupPreFilter:
                return output == PurificationPortId.WorkupPreFilterOut ||
                    output == PurificationPortId.WorkupPreFilterBypassOut;
            case PurificationStation.WorkupWash:
                return output == PurificationPortId.WorkupOrganicOut ||
                    output == PurificationPortId.WorkupAqueousOut;
            case PurificationStation.WorkupDrying:
                return output == PurificationPortId.WorkupDryerOut ||
                    output == PurificationPortId.WorkupDryerBypassOut;
            case PurificationStation.WorkupFinalDistillation:
                return output == PurificationPortId.WorkupDistillOut ||
                    output == PurificationPortId.WorkupDistillBypassOut;
            default: return false;
        }
    }

    private IEnumerator MoveTogether(IReadOnlyList<MovingStream> streams, float seconds)
    {
        foreach (MovingStream stream in streams)
        {
            stream.Segment.SetTravelling(true);
            travelling.Add(stream.Segment);
            stream.Marker.transform.position = Position(stream.Segment.Waypoints, 0f);
        }
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            foreach (MovingStream stream in streams)
                if (stream.Marker != null)
                    stream.Marker.transform.position = Position(stream.Segment.Waypoints, t);
            yield return null;
        }
        foreach (MovingStream stream in streams)
        {
            stream.Segment.SetTravelling(false);
            travelling.Remove(stream.Segment);
        }
    }

    private static Vector3 Position(IReadOnlyList<Vector2> points, float t)
    {
        if (points == null || points.Count == 0) return Vector3.zero;
        if (points.Count == 1) return points[0];
        float total = 0f;
        for (int i = 0; i + 1 < points.Count; i++) total += Vector2.Distance(points[i], points[i + 1]);
        float remaining = total * t;
        for (int i = 0; i + 1 < points.Count; i++)
        {
            float length = Vector2.Distance(points[i], points[i + 1]);
            if (remaining <= length || i + 2 == points.Count)
                return Vector2.Lerp(points[i], points[i + 1], length <= 0f ? 1f : remaining / length);
            remaining -= length;
        }
        return points[points.Count - 1];
    }

    private GameObject NewMarker(string caption, Color color)
    {
        var marker = new GameObject("Moving " + caption);
        marker.transform.SetParent(transform);
        SpriteRenderer visual = marker.AddComponent<SpriteRenderer>();
        visual.sprite = display.LinkSprite;
        visual.sharedMaterial = display.LinkMaterial;
        visual.color = color;
        visual.sortingOrder = 12;
        if (visual.sprite != null)
            marker.transform.localScale = Vector3.one * (0.55f / visual.sprite.bounds.size.x);
        var labelObject = new GameObject("StreamLabel");
        labelObject.transform.SetParent(marker.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.text = caption;
        label.fontSize = 3f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.08f, 0.16f, 0.2f);
        markers.Add(marker);
        return marker;
    }

    private void RemoveMarker(GameObject marker)
    {
        markers.Remove(marker);
        if (marker == null) return;
        if (Application.isPlaying) Destroy(marker); else DestroyImmediate(marker);
    }

    private void ClearMotion()
    {
        generation++;
        if (motion != null) StopCoroutine(motion);
        motion = null;
        foreach (PurificationConveyorSegment2D segment in travelling)
            if (segment != null) segment.SetTravelling(false);
        travelling.Clear();
        for (int i = markers.Count - 1; i >= 0; i--) RemoveMarker(markers[i]);
    }

    private void SetCaption(string caption)
    {
        if (observationLabel != null) observationLabel.text = caption;
        else display?.SetStatus(caption);
    }

    private void SetScreen(string text)
    {
        if (resultScreenLabel != null) resultScreenLabel.text = text;
    }

    private static string ShortOutcome(PurificationOutcome outcome)
    {
        switch (outcome)
        {
            case PurificationOutcome.AspirinIsolated: return "ASPIRIN CRYSTALS";
            case PurificationOutcome.NoCrystalsAtFilter: return "NO CRYSTALS";
            case PurificationOutcome.UnseparatedSlurry: return "CRYSTALS + LIQUID MIXED";
            case PurificationOutcome.UnseparatedLiquid: return "LIQUID NOT SEPARATED";
            case PurificationOutcome.FiltrateCollected: return "FILTRATE COLLECTED";
            case PurificationOutcome.MixedProductCollected: return "CRYSTALS + FILTRATE MIXED";
            case PurificationOutcome.FilterBeforeCooling: return "CRYSTALS FORMED AFTER FILTER";
            case PurificationOutcome.ThreeFractionsRouted: return "THREE FRACTIONS";
            case PurificationOutcome.StrongBaseFirst: return "ACIDS MIXED IN WATER 1";
            case PurificationOutcome.WeakBaseTwice: return "PHENOL STAYED ORGANIC";
            case PurificationOutcome.WrongFractionLabels: return "JARS MISLABELLED";
            case PurificationOutcome.FilterRetainsNothing: return "FILTER RETAINED NOTHING";
            case PurificationOutcome.DistillationLeavesMixedResidue: return "ACIDS REMAIN MIXED";
            default: return "CHECK FRACTIONS";
        }
    }

    private static Color ColorFor(PurificationPhase phase) =>
        phase == PurificationPhase.Aqueous ? new Color(0.36f, 0.74f, 0.95f) :
        phase == PurificationPhase.Organic ? new Color(0.89f, 0.57f, 0.28f) :
        phase == PurificationPhase.RetainedSolid ? new Color(0.95f, 0.82f, 0.38f) :
        new Color(0.7f, 0.82f, 0.81f);

    private void OnDisable()
    {
        ClearMotion();
        delivered.Clear();
        Room5ProcessCamera2D.FindOrCreate()?.EndPlayback();
    }

    private sealed class MovingStream
    {
        public readonly GameObject Marker;
        public readonly PurificationConveyorSegment2D Segment;
        public MovingStream(GameObject marker, PurificationConveyorSegment2D segment)
        { Marker = marker; Segment = segment; }
    }
}
