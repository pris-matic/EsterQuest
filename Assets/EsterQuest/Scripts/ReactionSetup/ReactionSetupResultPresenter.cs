using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Display only: the controller and topology tracer own all reaction rules.
public sealed class ReactionSetupResultPresenter : MonoBehaviour
{
    [SerializeField] private TMP_Text routeStatusLabel;
    [SerializeField] private TMP_Text baselineLabel;
    [SerializeField] private TMP_Text collectionLabel;
    [SerializeField] private TMP_Text waterStoreLabel;
    [SerializeField] private LineRenderer condensateLine;
    [SerializeField] private LineRenderer waterLine;
    [SerializeField] private LineRenderer organicLine;
    [SerializeField] private SpriteRenderer heaterGlow;
    [SerializeField] private SpriteRenderer bubbles;
    [SerializeField] private SpriteRenderer trapFill;
    [SerializeField] private Transform waterMarker;
    [SerializeField] private Transform organicMarker;

    private ReactionSetupRouteSnapshot currentRoute;
    private readonly Dictionary<string, Vector2> portPositions =
        new Dictionary<string, Vector2>();
    private bool previewActive;
    private bool heating;
    private bool collectedRunCompleted;
    private Vector3 trapFillFullScale = Vector3.one;

    public void Configure(TMP_Text routeStatus, TMP_Text baseline,
        TMP_Text collection, TMP_Text waterStore,
        LineRenderer condensate, LineRenderer water,
        LineRenderer organic)
    {
        routeStatusLabel = routeStatus;
        baselineLabel = baseline;
        collectionLabel = collection;
        waterStoreLabel = waterStore;
        condensateLine = condensate;
        waterLine = water;
        organicLine = organic;
        Show(null, null);
    }

    public void ConfigureEffects(SpriteRenderer heater,
        SpriteRenderer bubbleEffect, SpriteRenderer collectedWater,
        Transform waterGhost, Transform organicGhost)
    {
        heaterGlow = heater;
        bubbles = bubbleEffect;
        trapFill = collectedWater;
        if (trapFill != null)
            trapFillFullScale = trapFill.transform.localScale;
        waterMarker = waterGhost;
        organicMarker = organicGhost;
        SetHeatState(false, 0f);
    }

    public void SetHeatState(bool active, float progress)
    {
        bool changed = heating != active;
        heating = active;
        if (heaterGlow != null) heaterGlow.enabled = active;
        if (bubbles != null) bubbles.enabled = active;
        if (trapFill != null)
        {
            bool collecting = currentRoute != null &&
                currentRoute.waterRetained;
            trapFill.enabled = collectedRunCompleted ||
                (active && collecting);
            if (trapFill.enabled)
                trapFill.transform.localScale = new Vector3(
                    trapFillFullScale.x,
                    trapFillFullScale.y * (collectedRunCompleted ? 1f :
                        Mathf.Max(0.05f, Mathf.Clamp01(progress))),
                    trapFillFullScale.z);
        }
        if (changed) RefreshVisiblePaths();
    }

    private void Update()
    {
        bool showMarkers = previewActive || heating;
        if (waterMarker != null)
            waterMarker.gameObject.SetActive(showMarkers);
        if (organicMarker != null)
            organicMarker.gameObject.SetActive(showMarkers);
        if (!showMarkers || currentRoute == null) return;
        float phase = Mathf.Repeat(Time.time * 0.55f, 1f);
        MoveMarker(waterMarker, currentRoute.waterPath,
            phase, portPositions);
        MoveMarker(organicMarker, currentRoute.organicPath,
            Mathf.Repeat(phase + 0.4f, 1f), portPositions);
        if (bubbles != null && bubbles.enabled)
            bubbles.color = new Color(0.65f, 0.88f, 0.98f,
                0.4f + 0.35f * Mathf.Sin(Time.time * 7f));
    }

    public void Show(ReactionSetupOutcome baseline,
        ReactionSetupOutcome collection, bool completed = false)
    {
        collectedRunCompleted = collection != null && collection.waterCollected;
        if (baselineLabel != null)
            baselineLabel.text = completed && baseline == null
                ? "BASELINE\nComparison completed; see journal"
                : Describe("BASELINE", baseline);
        if (collectionLabel != null)
            collectionLabel.text = completed && collection == null
                ? "WATER COLLECTED\nComparison completed; see journal"
                : Describe("WATER COLLECTED", collection);
    }

    public void ShowRoute(ReactionSetupRouteSnapshot route, bool isPreview)
    {
        ShowRoute(route, isPreview, null);
    }

    public void ShowRoute(ReactionSetupRouteSnapshot route, bool isPreview,
        ReactionSetupFlowPort[] ports)
    {
        currentRoute = route;
        previewActive = isPreview;
        portPositions.Clear();
        if (ports != null)
            foreach (ReactionSetupFlowPort port in ports)
                portPositions[port.id] = port.position;
        if (routeStatusLabel != null)
        {
            routeStatusLabel.text = !isPreview ? "COLD PREVIEW OFF" :
                route == null ? "NO ROUTE" :
                route.kind == ReactionSetupRouteKind.ReturnAll
                    ? "COLD FLOW: water + organic return to flask" :
                route.kind == ReactionSetupRouteKind.CollectWaterReturnOrganic
                    ? "COLD FLOW: water stays; organic returns" :
                route.kind == ReactionSetupRouteKind.LosesMaterial
                    ? "COLD FLOW: useful liquid reaches waste" :
                route.waterRetained && !route.organicReturns
                    ? "COLD FLOW: water stays; upper organic stops at a gap" :
                "COLD FLOW: stopped at a channel gap";
        }

        if (waterStoreLabel != null)
            waterStoreLabel.text = isPreview && route != null &&
                route.waterRetained ? "TRAP: WATER HELD BELOW" :
                "TRAP: NO WATER COLLECTED";

        RefreshVisiblePaths();
    }

    private void RefreshVisiblePaths()
    {
        bool active = previewActive || heating;
        Draw(condensateLine, active ? currentRoute?.condensatePath : null,
            portPositions, new Color(0.2f, 0.7f, 0.95f));
        Draw(waterLine, active ? currentRoute?.waterPath : null,
            portPositions, new Color(0.2f, 0.55f, 0.95f));
        Draw(organicLine, active ? currentRoute?.organicPath : null,
            portPositions, new Color(0.95f, 0.65f, 0.25f));
    }

    private static string Describe(string heading, ReactionSetupOutcome outcome)
    {
        if (outcome == null) return heading + "\nAwaiting trial";
        string mixture = outcome.esterLevel.ToString().Replace('_', ' ');
        string water = outcome.waterCollected ?
            "water held in trap" : "water returned with condensate";
        string remainder = outcome.reactantsRemain ?
            "some reactants remain" : "starting reactants not shown";
        string drying = outcome.sampleWaterReducedByDrying
            ? " Sample water reduced after the run; ester unchanged."
            : string.Empty;
        return heading + "\n" + outcome.productName + " — " + mixture +
            "\n" + water + "; " + remainder + "." + drying;
    }

    private static void Draw(LineRenderer line, string[] path,
        Dictionary<string, Vector2> positions, Color color)
    {
        if (line == null) return;
        var points = new List<Vector3>();
        if (path != null)
            foreach (string id in path)
                if (positions.TryGetValue(id, out Vector2 point))
                    points.Add(new Vector3(point.x, point.y, -0.2f));
        line.positionCount = points.Count;
        line.startColor = color;
        line.endColor = color;
        line.startWidth = line.endWidth = 0.11f;
        for (int index = 0; index < points.Count; index++)
            line.SetPosition(index, points[index]);
    }

    private static void MoveMarker(Transform marker, string[] path,
        float phase, Dictionary<string, Vector2> positions)
    {
        if (marker == null || path == null || path.Length == 0) return;
        var points = new List<Vector2>();
        foreach (string id in path)
            if (positions.TryGetValue(id, out Vector2 point)) points.Add(point);
        if (points.Count == 0) return;
        if (points.Count == 1)
        {
            marker.position = points[0];
            return;
        }
        float travel = phase * (points.Count - 1);
        int segment = Mathf.Min((int)travel, points.Count - 2);
        marker.position = Vector2.Lerp(points[segment],
            points[segment + 1], travel - segment);
    }
}
