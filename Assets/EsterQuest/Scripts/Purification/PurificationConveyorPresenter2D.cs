using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Runs the evaluator's observed streams on the selected world tracks. The
// close-up is reserved for inspecting the finished result.
public sealed class PurificationConveyorPresenter2D : MonoBehaviour, IPurificationSamplePresenter
{
    public const string SavedArtworkName = "Scene Apparatus Artwork";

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
    private readonly Dictionary<PurificationConveyorSegment2D, GameObject> parked = new();
    private readonly HashSet<GameObject> returnedCollectionTrays = new();
    private Coroutine motion;
    private int generation;
    private PurificationStationPlayback stationArtwork;
    private int artworkRunVersion = -1;
    private GameObject resultArrival;

    private WorkupWashChoice Wash => bench?.WorkupChoices?.Wash ?? WorkupWashChoice.None;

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

    internal void InstallArtwork()
    {
        if (bench?.Route == null) return;
        BuildArtwork(bench.Route.Stage, refreshNavigation: true);
    }

#if UNITY_EDITOR
    public void BuildArtworkForSceneAuthoring(PurificationChainStage stage)
    {
        BuildArtwork(stage, refreshNavigation: false);
    }
#endif

    private void BuildArtwork(PurificationChainStage stage, bool refreshNavigation)
    {
        if (stationArtwork != null || display == null || bench == null) return;
        var art = PurificationAnimationArt.Load();
        if (art == null) return;
        stationArtwork = new PurificationStationPlayback(bench.transform, art, display.LinkMaterial,
            stage == PurificationChainStage.Extraction);
        var segments = bench.GetComponentsInChildren<PurificationConveyorSegment2D>();
        PurificationConveyorSegment2D.BuildArtworkNetwork(bench.transform, segments, art, display.LinkMaterial);
        if (refreshNavigation && Array.Exists(segments, segment => segment.HasMovedBranch))
            PurificationLabRuntimeUpgrade2D.RefreshCompanionGraph(bench.transform);
        Transform savedArtwork = bench.transform.Find(SavedArtworkName);
        if (savedArtwork != null) savedArtwork.gameObject.SetActive(false);
    }

    public void ShowStep(PurificationStep step, Action onShown)
    {
        if (step == null) throw new ArgumentNullException(nameof(step));
        ClearMotion(keepRunVisuals: artworkRunVersion == bench?.RunVersion);
        if (!Application.isPlaying || display == null || bench == null)
        {
            SetCaption(step.Caption);
            onShown?.Invoke();
            return;
        }
        if (artworkRunVersion != bench.RunVersion)
        {
            artworkRunVersion = bench.RunVersion;
            delivered.Clear();
            stationArtwork?.Reset();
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
        if (resultArrival != null)
        {
            Transform shelf = bench.transform.Find("WorkupResultShelf") ??
                bench.transform.Find("ProductCollectionSlot");
            var resultSample = shelf != null ? shelf.GetComponent<PurificationResultSample2D>() : null;
            if (resultSample != null)
            {
                resultSample.ShowIncomingTray(resultArrival);
                markers.Remove(resultArrival);
            }
            resultArrival = null;
        }
        parked.Clear();
        ClearMotion(keepRunVisuals: true);
        delivered.Clear();
        stationArtwork?.HideCollectorJar();
        display?.ShowResult(result);
        SetScreen("RESULT JAR READY\nTAKE TO D");
        SetCaption("The run is complete. Take its sealed jar to Senior Chemist D for an explanation.");
        Room5ProcessCamera2D.FindOrCreate()?.EndPlayback();
    }

    public void ResetView()
    {
        ClearMotion();
        delivered.Clear();
        artworkRunVersion = -1;
        stationArtwork?.Reset();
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
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }
        if (run != generation) yield break;
        PurificationConveyorSegment2D inbound = FindInbound(step.Station);
        GameObject carrier = null;
        if (inbound != null && !parked.Remove(inbound, out carrier) && !delivered.Contains(inbound))
        {
            bool ester = bench.Route.Stage == PurificationChainStage.Extraction;
            carrier = inbound.Output == PurificationPortId.SourceOut ? stationArtwork?.TakeFeed() : null;
            if (carrier != null) markers.Add(carrier);
            else
            {
                carrier = NewMarker("SAMPLE", ester ? PurificationStationPlayback.OrganicTint :
                    PurificationStationPlayback.CrudeTint, PurificationPhase.DissolvedLiquid);
                carrier.transform.position = Position(inbound.PlaybackWaypoints, 0f);
            }
            yield return MoveTogether(new[] { new MovingStream(carrier, inbound) }, 0.55f, parkAtIntake: true);
        }
        if (run != generation) yield break;
        SetCaption(step.Caption);
        if (stationArtwork != null)
            yield return stationArtwork.Animate(step, Wash, carrier);
        else
            yield return new WaitForSecondsRealtime(0.55f);

        var split = new List<MovingStream>();
        var arrivals = new List<PurificationStream>();
        foreach (PurificationStream stream in step.StreamsAfterStep)
        {
            if (!IsOutputOf(step.Station, stream.Outlet)) continue;
            PurificationConveyorSegment2D segment = display.FindSegment(stream.Outlet,
                stream.Destination);
            if (segment == null || stream.Components == PurificationComponent.None) continue;
            string name = stream.Phase == PurificationPhase.Aqueous ? "WATER" :
                stream.Phase == PurificationPhase.Organic ? "ORGANIC" :
                stream.Phase == PurificationPhase.RetainedSolid ? "SOLID" :
                stream.Phase == PurificationPhase.Filtrate ? "FILTRATE" : "SAMPLE";
            GameObject outgoing;
            if (carrier != null && stationArtwork != null && stationArtwork.KeepsCarrier(step, Wash, stream.Outlet))
            {
                outgoing = carrier;
                carrier = null;
            }
            else
            {
                outgoing = stationArtwork?.TakeOutlet(stream.Outlet);
                if (outgoing != null) markers.Add(outgoing);
                else
                {
                    outgoing = NewMarker(name, PurificationStationPlayback.Tint(stream.Phase, Wash), stream.Phase);
                    outgoing.transform.position = Position(segment.PlaybackWaypoints, 0f);
                }
            }
            float delay = step.Station == PurificationStation.WorkupWash &&
                stream.Outlet == PurificationPortId.WorkupOrganicOut ? 0.25f : 0f;
            split.Add(new MovingStream(outgoing, segment, delay));
            arrivals.Add(stream);
        }
        RemoveMarker(carrier);
        if (split.Count > 0) yield return MoveTogether(split, 0.62f, parkAtIntake: true);
        delivered.Clear();
        for (int i = 0; i < split.Count; i++)
        {
            MovingStream moved = split[i];
            delivered.Add(moved.Segment);
            if (StationIntake(moved.Segment.Input))
                parked[moved.Segment] = moved.Marker;
            else if (moved.Segment.Input == PurificationPortId.WorkupProductIn && stationArtwork != null)
            {
                var result = bench.transform.Find("WorkupResultShelf")?.GetComponent<PurificationResultSample2D>();
                yield return stationArtwork.TransferResult(moved.Marker, result);
                yield return ReturnTray(moved);
            }
            else if (moved.Segment.Input == PurificationPortId.WorkupWasteIn && stationArtwork != null)
            {
                yield return stationArtwork.FillSideReceiver(moved.Marker, arrivals[i].Phase, Wash);
                yield return ReturnTray(moved);
            }
            else if (moved.Segment.Input == PurificationPortId.DirectReceiverIn && stationArtwork != null)
            {
                yield return stationArtwork.Receive(arrivals[i], Wash, moved.Marker);
                RemoveMarker(moved.Marker);
            }
            else if (moved.Segment.Input == PurificationPortId.AspirinProductIn &&
                arrivals[i].Phase != PurificationPhase.RetainedSolid)
                resultArrival = moved.Marker;
            else
            {
                if (stationArtwork != null) yield return stationArtwork.Receive(arrivals[i], Wash, moved.Marker);
                RemoveMarker(moved.Marker);
            }
        }
        if (run != generation) yield break;
        onShown?.Invoke();
        yield return new WaitForSecondsRealtime(0.25f);
        if (run != generation) yield break;
        motion = null;
        bench.AdvanceRunStep();
    }

    private IEnumerator ReturnTray(MovingStream moved)
    {
        if (moved.Marker == null) yield break;
        var path = moved.Segment.PlaybackWaypoints;
        if (path.Count > 1)
        {
            Vector3 start = moved.Marker.transform.position;
            Vector3 end = Vector3.MoveTowards(start, path[^2], 0.75f);
            if ((end - start).sqrMagnitude >= 0.0001f)
            {
                moved.Segment.SetTravelling(true);
                travelling.Add(moved.Segment);
                GameAudioController.Instance?.StartConveyor(this, GameAudioController.Cue.PurificationConveyor);
                yield return PurificationStationPlayback.Tween(0.28f,
                    t => moved.Marker.transform.position = Vector3.Lerp(start, end, t));
                moved.Segment.SetTravelling(false);
                travelling.Remove(moved.Segment);
                GameAudioController.Instance?.StopConveyor(this);
            }
        }
        moved.Marker.name = "Returned collection tray";
        returnedCollectionTrays.Add(moved.Marker);
    }

    private IEnumerator AnimateIncomplete(IReadOnlyList<PurificationConveyorSegment2D> path,
        string reason, Vector2? missingSwitchPosition, Action onStopped, int run)
    {
        // Let the camera finish opening before the sample starts moving.
        yield return new WaitForSecondsRealtime(0.5f);
        if (run != generation) yield break;
        bool ester = bench?.Route?.Stage == PurificationChainStage.Extraction;
        GameObject sample = stationArtwork?.TakeFeed();
        if (sample != null) markers.Add(sample);
        else sample = NewMarker("SAMPLE", ester ? PurificationStationPlayback.OrganicTint :
            PurificationStationPlayback.CrudeTint, PurificationPhase.DissolvedLiquid);
        if (path != null && path.Count > 0 && path[0] != null)
            sample.transform.position = Position(path[0].PlaybackWaypoints, 0f);
        else
        {
            Transform source = display.transform.Find("SourceStation");
            if (source != null) sample.transform.position = source.position;
        }
        if (path != null)
            foreach (PurificationConveyorSegment2D segment in path)
            {
                if (segment == null) continue;
                yield return MoveTogether(new[] { new MovingStream(sample, segment) }, 0.48f,
                    parkAtIntake: true);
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
        stationArtwork?.Reset();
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

    private static bool StationIntake(PurificationPortId port) => port is
        PurificationPortId.CoolIn or PurificationPortId.FilterIn or PurificationPortId.WorkupPreFilterIn or
        PurificationPortId.WorkupWashIn or PurificationPortId.WorkupDryerIn or PurificationPortId.WorkupDistillIn;

    private Vector2? SelectedBypassEntry(PurificationPortId intake)
    {
        PurificationConveyorSegment2D bypass = intake switch
        {
            PurificationPortId.WorkupPreFilterIn => display.FindSegment(
                PurificationPortId.WorkupPreFilterBypassOut, PurificationPortId.WorkupWashIn),
            PurificationPortId.WorkupDryerIn => display.FindSegment(
                PurificationPortId.WorkupDryerBypassOut, PurificationPortId.WorkupDistillIn),
            PurificationPortId.WorkupDistillIn => display.FindSegment(
                PurificationPortId.WorkupDistillBypassOut, PurificationPortId.WorkupProductIn),
            _ => null
        };
        return bypass != null && bypass.IsBright && bypass.HasMovedBranch ? bypass.PlaybackWaypoints[0] : null;
    }

    private IEnumerator MoveTogether(IReadOnlyList<MovingStream> streams, float seconds, bool parkAtIntake = false)
    {
        foreach (MovingStream stream in streams)
        {
            stream.Segment.SetTravelling(true);
            travelling.Add(stream.Segment);
            bool stopAtStation = parkAtIntake && stationArtwork != null &&
                (StationIntake(stream.Segment.Input) || stream.Segment.Input == PurificationPortId.DirectReceiverIn);
            stream.Begin(stopAtStation, stopAtStation ? SelectedBypassEntry(stream.Segment.Input) : null);
        }
        GameAudioController.Instance?.StartConveyor(this, GameAudioController.Cue.PurificationConveyor);
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            stationArtwork?.ParkInsertTreads();
            foreach (MovingStream stream in streams)
            {
                if (stream.Marker != null)
                {
                    Transform carrier = stream.Marker.transform;
                    Vector3 previous = carrier.position;
                    carrier.position = stream.At(t);
                    stationArtwork?.AnimateInsertTread(carrier.position, previous, elapsed);
                }
            }
            yield return null;
        }
        stationArtwork?.ParkInsertTreads();
        foreach (MovingStream stream in streams)
        {
            stream.Segment.SetTravelling(false);
            travelling.Remove(stream.Segment);
        }
        GameAudioController.Instance?.StopConveyor(this);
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

    private GameObject NewMarker(string caption, Color color, PurificationPhase? phase = null)
    {
        var marker = new GameObject("Moving " + caption);
        marker.transform.SetParent(transform);
        markers.Add(marker);
        if (stationArtwork != null && phase.HasValue)
        {
            stationArtwork.DrawCarrier(marker.transform, phase.Value, color);
            return marker;
        }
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
        return marker;
    }

    private void RemoveMarker(GameObject marker)
    {
        if (marker == null) return;
        markers.Remove(marker);
        marker.SetActive(false);
        if (Application.isPlaying) Destroy(marker); else DestroyImmediate(marker);
    }

    private void ClearMotion(bool keepRunVisuals = false)
    {
        generation++;
        if (motion != null) StopCoroutine(motion);
        motion = null;
        stationArtwork?.ParkInsertTreads();
        GameAudioController.Instance?.StopConveyor(this);
        foreach (PurificationConveyorSegment2D segment in travelling)
            if (segment != null) segment.SetTravelling(false);
        travelling.Clear();
        if (!keepRunVisuals)
        {
            parked.Clear();
            returnedCollectionTrays.Clear();
            resultArrival = null;
        }
        for (int i = markers.Count - 1; i >= 0; i--)
            if (markers[i] == null) markers.RemoveAt(i);
            else if (markers[i] != resultArrival && !parked.ContainsValue(markers[i]) &&
                !returnedCollectionTrays.Contains(markers[i])) RemoveMarker(markers[i]);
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
        private readonly float delay;
        public MovingStream(GameObject marker, PurificationConveyorSegment2D segment, float delay = 0f)
        { Marker = marker; Segment = segment; this.delay = delay; }

        private Vector3 start;
        private float startProgress;
        private float stopProgress;
        private float mergeTime;

        public void Begin(bool parkAtIntake, Vector2? bypassEntry)
        {
            start = Marker.transform.position;
            IReadOnlyList<Vector2> path = Segment.PlaybackWaypoints;
            startProgress = 0f;
            stopProgress = 1f;
            mergeTime = 0f;
            if (path.Count < 2) return;
            float length = 0f;
            for (int i = 1; i < path.Count; i++) length += Vector2.Distance(path[i - 1], path[i]);
            if (length < 0.001f) return;
            Vector2 lead = path[1] - path[0];
            float inLine = Mathf.Clamp(Vector2.Dot((Vector2)start - path[0], lead.normalized), 0f, lead.magnitude);
            if (Vector2.Distance(start, path[0] + lead.normalized * inLine) <= 0.05f)
                startProgress = inLine / length;
            else mergeTime = 0.19f;
            if (parkAtIntake)
            {
                float last = Vector2.Distance(path[^2], path[^1]);
                float distance = Segment.Input switch
                {
                    PurificationPortId.CoolIn => -PurificationStationPlayback.CoolingPickupX,
                    PurificationPortId.WorkupWashIn => 0f,
                    PurificationPortId.WorkupDryerIn => 0.63f,
                    PurificationPortId.WorkupDistillIn => 0.81f,
                    _ => 0.96f
                };
                stopProgress = Mathf.Max(startProgress,
                    1f - Mathf.Min(distance, last * 0.8f) / length);
                if (bypassEntry.HasValue)
                {
                    // Prefer the actual switch mouth to the normal machine
                    // intake. This keeps an unprocessed vial on the bypass.
                    float previous = 0f;
                    float closest = float.PositiveInfinity;
                    for (int i = 1; i < path.Count; i++)
                    {
                        Vector2 line = path[i] - path[i - 1];
                        float span = line.magnitude;
                        // Use the final approach when an alternate inlet joins
                        // the main belt just past the bypass switch.
                        if (i == path.Count - 1 ||
                            Mathf.Abs(path[i - 1].y - bypassEntry.Value.y) < 0.01f &&
                            Mathf.Abs(path[i].y - bypassEntry.Value.y) < 0.01f)
                        {
                            float at = Mathf.Clamp(Vector2.Dot(bypassEntry.Value - path[i - 1],
                                line.normalized), 0f, span);
                            float gap = (path[i - 1] + line.normalized * at - bypassEntry.Value).sqrMagnitude;
                            if (gap < closest)
                            {
                                closest = gap;
                                stopProgress = Mathf.Max(startProgress, (previous + at) / length);
                                if (gap < 0.0025f) break;
                            }
                        }
                        previous += span;
                    }
                }
            }
        }

        public Vector3 At(float t)
        {
            var path = Segment.PlaybackWaypoints;
            if (t < delay) return start;
            t = (t - delay) / (1f - delay);
            if (t < mergeTime) return Vector3.Lerp(start, Position(path, 0f), t / mergeTime);
            return Position(path, Mathf.Lerp(startProgress, stopProgress, (t - mergeTime) / (1f - mergeTime)));
        }
    }
}
