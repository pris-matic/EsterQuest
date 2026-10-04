using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ReactionSetupFlowNetwork2D : MonoBehaviour
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupResultPresenter presenter;
    [SerializeField] private ReactionSetupFlowPortAnchor2D[] fixedPorts;
    [SerializeField] private ReactionSetupFlowBridge2D[] bridges;
    [SerializeField] private ReactionSetupFlowLink[] permanentLinks;
    [SerializeField] private LineRenderer[] permanentLinkVisuals;

    private ReactionSetupRouteSnapshot current;
    private string currentSignature;
    private bool previewActive;

    public event Action<ReactionSetupRouteSnapshot> RouteChanged;
    public IReadOnlyList<ReactionSetupFlowBridge2D> Bridges => bridges;
    public bool IsPreviewActive => previewActive;

    public void Configure(ReactionSetupController owner,
        ReactionSetupResultPresenter resultPresenter,
        ReactionSetupFlowPortAnchor2D[] anchors,
        ReactionSetupFlowBridge2D[] movableBridges,
        ReactionSetupFlowLink[] fixedLinks,
        LineRenderer[] drawnLinks = null)
    {
        controller = owner;
        presenter = resultPresenter;
        fixedPorts = anchors;
        bridges = movableBridges;
        permanentLinks = fixedLinks;
        permanentLinkVisuals = drawnLinks;
        Refresh(true);
    }

    private void Start() => Refresh(true);

    private void Update()
    {
        Refresh(false);
        presenter?.Show(controller?.BaselineOutcome,
            controller?.CollectionOutcome,
            controller != null && controller.Stage ==
                ReactionSetupComparisonStage.Complete);
        presenter?.SetHeatState(controller != null && controller.IsHeating,
            controller != null ? controller.HeatProgress01 : 0f);
    }

    public ReactionSetupRouteSnapshot ReadSnapshot()
    {
        return ReactionSetupFlowGraph.Trace(ReadPorts(), ReadLinks());
    }

    public ReactionSetupFlowPort[] ReadPorts()
    {
        var ports = new List<ReactionSetupFlowPort>();
        if (fixedPorts != null)
            foreach (ReactionSetupFlowPortAnchor2D anchor in fixedPorts)
                if (anchor != null) ports.Add(anchor.ReadPort());
        if (bridges != null)
            foreach (ReactionSetupFlowBridge2D bridge in bridges)
                if (bridge != null) ports.AddRange(bridge.ReadPorts());
        return ports.ToArray();
    }

    private ReactionSetupFlowLink[] ReadLinks()
    {
        var links = new List<ReactionSetupFlowLink>();
        if (permanentLinks != null) links.AddRange(permanentLinks);
        if (bridges != null)
            foreach (ReactionSetupFlowBridge2D bridge in bridges)
                if (bridge != null) links.Add(bridge.InternalLink);
        return links.ToArray();
    }

    public void SetPreviewActive(bool active)
    {
        previewActive = active;
        Refresh(true);
    }

    public void ResetBridges()
    {
        if (bridges != null)
            foreach (ReactionSetupFlowBridge2D bridge in bridges)
                bridge?.ResetToAuthoredPosition();
        Refresh(true);
    }

    public void Refresh(bool force)
    {
        ReactionSetupFlowPort[] ports = ReadPorts();
        DrawPermanentLinks(ports);
        ReactionSetupRouteSnapshot route =
            ReactionSetupFlowGraph.Trace(ports, ReadLinks());
        string signature = route.kind + "|" + route.waterRetained + "|" +
            route.organicReturns + "|" + string.Join(",", route.condensatePath) +
            "|" + string.Join(",", route.waterPath) + "|" +
            string.Join(",", route.organicPath);
        if (!force && signature == currentSignature)
        {
            // The logical route is unchanged, but an unjoined bridge may have
            // moved within the gap. Keep its visible endpoint at the real port.
            presenter?.ShowRoute(route, previewActive, ports);
            return;
        }
        current = route;
        currentSignature = signature;
        controller?.SetRoute(current);
        presenter?.ShowRoute(current, previewActive, ports);
        RouteChanged?.Invoke(current);
    }

    private void DrawPermanentLinks(ReactionSetupFlowPort[] ports)
    {
        if (permanentLinkVisuals == null || permanentLinks == null) return;
        var points = new Dictionary<string, Vector2>();
        foreach (ReactionSetupFlowPort port in ports)
            points[port.id] = port.position;
        for (int index = 0; index < permanentLinkVisuals.Length &&
             index < permanentLinks.Length; index++)
        {
            LineRenderer line = permanentLinkVisuals[index];
            if (line == null) continue;
            ReactionSetupFlowLink link = permanentLinks[index];
            if (!points.TryGetValue(link.fromPortId, out Vector2 from) ||
                !points.TryGetValue(link.toPortId, out Vector2 to))
            {
                line.positionCount = 0;
                continue;
            }
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(from.x, from.y, -0.1f));
            line.SetPosition(1, new Vector3(to.x, to.y, -0.1f));
            line.startWidth = line.endWidth = 0.09f;
        }
    }
}
