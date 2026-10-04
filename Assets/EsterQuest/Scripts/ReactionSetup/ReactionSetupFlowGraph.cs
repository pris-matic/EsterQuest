using System;
using System.Collections.Generic;
using UnityEngine;

public enum ReactionSetupPortRole
{
    CondenserSource,
    Channel,
    TrapInlet,
    TrapOrganicOverflow,
    TrapWaterStore,
    FlaskReturn,
    Waste,
    Capped
}

public enum ReactionSetupRouteKind
{
    ReturnAll,
    CollectWaterReturnOrganic,
    Disconnected,
    LosesMaterial,
    Invalid
}

[Serializable]
public struct ReactionSetupFlowPort
{
    public string id;
    public string nodeId;
    public ReactionSetupPortRole role;
    public Vector2 position;
    public Vector2 normal;
    public bool isOutput;

    public ReactionSetupFlowPort(string id, string nodeId,
        ReactionSetupPortRole role, Vector2 position, Vector2 normal,
        bool isOutput)
    {
        this.id = id;
        this.nodeId = nodeId;
        this.role = role;
        this.position = position;
        this.normal = normal;
        this.isOutput = isOutput;
    }
}

[Serializable]
public struct ReactionSetupFlowLink
{
    public string fromPortId;
    public string toPortId;

    public ReactionSetupFlowLink(string fromPortId, string toPortId)
    {
        this.fromPortId = fromPortId;
        this.toPortId = toPortId;
    }
}

public sealed class ReactionSetupRouteSnapshot
{
    private readonly string[] tracedCondensate;
    private readonly string[] tracedWater;
    private readonly string[] tracedOrganic;

    internal ReactionSetupRouteSnapshot(ReactionSetupRouteKind kind,
        bool waterRetained, bool organicReturns, string mistakeKey,
        string diagnostic, string[] condensatePath, string[] waterPath,
        string[] organicPath)
    {
        this.kind = kind;
        this.waterRetained = waterRetained;
        this.organicReturns = organicReturns;
        this.mistakeKey = mistakeKey ?? string.Empty;
        this.diagnostic = diagnostic ?? string.Empty;
        tracedCondensate = Clone(condensatePath);
        tracedWater = Clone(waterPath);
        tracedOrganic = Clone(organicPath);
    }

    public ReactionSetupRouteKind kind { get; }
    public bool waterRetained { get; }
    public bool organicReturns { get; }
    public string mistakeKey { get; }
    public string diagnostic { get; }
    public string[] condensatePath => Clone(tracedCondensate);
    public string[] waterPath => Clone(tracedWater);
    public string[] organicPath => Clone(tracedOrganic);

    private static string[] Clone(string[] path)
    {
        return path == null ? Array.Empty<string>() : (string[])path.Clone();
    }
}

public static class ReactionSetupFlowGraph
{
    private const float JointDistance = 0.1f;
    private const float PositionEpsilon = 0.00001f;
    private const float OpposingNormalDot = -0.99f;

    private enum WalkEnd { Return, Trap, Waste, Gap, Invalid }

    private sealed class WalkResult
    {
        public WalkEnd end;
        public List<string> path;
        public string diagnostic;
    }

    public static ReactionSetupRouteSnapshot Trace(
        ReactionSetupFlowPort[] ports, ReactionSetupFlowLink[] internalLinks)
    {
        if (ports == null || ports.Length == 0)
            return Invalid("No condenser source is present.");

        var byId = new Dictionary<string, ReactionSetupFlowPort>(
            StringComparer.Ordinal);
        string sourceId = null;
        foreach (ReactionSetupFlowPort port in ports)
        {
            if (string.IsNullOrWhiteSpace(port.id) ||
                string.IsNullOrWhiteSpace(port.nodeId) ||
                !Enum.IsDefined(typeof(ReactionSetupPortRole), port.role) ||
                port.normal.sqrMagnitude < 0.000001f ||
                !DirectionMatchesRole(port))
                return Invalid("A flow port has an incomplete identity, normal, or direction.");
            if (byId.ContainsKey(port.id))
                return Invalid("Two flow ports share the same ID: " + port.id);
            byId.Add(port.id, port);
            if (port.role != ReactionSetupPortRole.CondenserSource)
                continue;
            if (sourceId != null)
                return Invalid("The flow graph has multiple condenser sources.");
            sourceId = port.id;
        }

        if (sourceId == null)
            return Invalid("The flow graph has no condenser source.");

        var next = new Dictionary<string, string>(StringComparer.Ordinal);
        var previous = new Dictionary<string, string>(StringComparer.Ordinal);
        if (internalLinks != null)
        {
            foreach (ReactionSetupFlowLink link in internalLinks)
            {
                if (!byId.TryGetValue(link.fromPortId ?? string.Empty,
                        out ReactionSetupFlowPort from) ||
                    !byId.TryGetValue(link.toPortId ?? string.Empty,
                        out ReactionSetupFlowPort to))
                    return Invalid("An internal channel references a missing port.");

                // The trap separates the two streams by its authored roles and
                // shared node. Drawn trap branches may also be supplied as links.
                if (from.role == ReactionSetupPortRole.TrapInlet &&
                    (to.role == ReactionSetupPortRole.TrapWaterStore ||
                     to.role == ReactionSetupPortRole.TrapOrganicOverflow) &&
                    from.nodeId == to.nodeId)
                    continue;

                if (IsTerminal(from.role) ||
                    to.role == ReactionSetupPortRole.CondenserSource ||
                    to.role == ReactionSetupPortRole.TrapOrganicOverflow ||
                    to.role == ReactionSetupPortRole.TrapWaterStore ||
                    !AddEdge(next, previous, from.id, to.id))
                    return Invalid("An internal channel branches, doubles back, or bypasses the trap.");
            }
        }

        foreach (ReactionSetupFlowPort output in ports)
        {
            if (!output.isOutput ||
                output.role == ReactionSetupPortRole.TrapWaterStore)
                continue;

            foreach (ReactionSetupFlowPort input in ports)
            {
                if (input.isOutput || output.nodeId == input.nodeId ||
                    Vector2.Distance(output.position, input.position) >
                        JointDistance + PositionEpsilon ||
                    Vector2.Dot(output.normal.normalized,
                        input.normal.normalized) > OpposingNormalDot)
                    continue;

                if (!AddEdge(next, previous, output.id, input.id))
                    return Invalid("A joint has multiple or duplicate connections.");
            }
        }

        WalkResult incoming = Walk(sourceId, null, false, next, byId);
        string[] firstPath = incoming.path.ToArray();
        switch (incoming.end)
        {
            case WalkEnd.Return:
                return Snapshot(ReactionSetupRouteKind.ReturnAll, false, true,
                    string.Empty, string.Empty, firstPath, firstPath, firstPath);
            case WalkEnd.Waste:
                return Snapshot(ReactionSetupRouteKind.LosesMaterial, false, false,
                    "material_loss", "Condensate drains to waste.",
                    firstPath, firstPath, firstPath);
            case WalkEnd.Gap:
                return Snapshot(ReactionSetupRouteKind.Disconnected, false, false,
                    "unjoined_route", "Condensate stops at an unjoined port.",
                    firstPath, firstPath, firstPath);
            case WalkEnd.Invalid:
                return Snapshot(ReactionSetupRouteKind.Invalid, false, false,
                    "invalid_layout", incoming.diagnostic,
                    firstPath, firstPath, firstPath);
        }

        ReactionSetupFlowPort inlet = byId[firstPath[firstPath.Length - 1]];
        ReactionSetupFlowPort water = default;
        ReactionSetupFlowPort overflow = default;
        int waterCount = 0, overflowCount = 0;
        foreach (ReactionSetupFlowPort port in ports)
        {
            if (port.nodeId != inlet.nodeId) continue;
            if (port.role == ReactionSetupPortRole.TrapWaterStore)
            {
                water = port;
                waterCount++;
            }
            else if (port.role == ReactionSetupPortRole.TrapOrganicOverflow)
            {
                overflow = port;
                overflowCount++;
            }
        }

        if (waterCount != 1 || overflowCount != 1)
            return Snapshot(ReactionSetupRouteKind.Invalid, false, false,
                "invalid_layout", "The trap lacks one distinct water store or organic overflow.",
                firstPath, firstPath, firstPath);

        string[] waterPath = Append(firstPath, water.id);
        WalkResult organic = Walk(overflow.id, incoming.path, true, next, byId);
        string[] organicPath = organic.path.ToArray();
        switch (organic.end)
        {
            case WalkEnd.Return:
                return Snapshot(ReactionSetupRouteKind.CollectWaterReturnOrganic,
                    true, true, string.Empty, string.Empty,
                    firstPath, waterPath, organicPath);
            case WalkEnd.Waste:
                return Snapshot(ReactionSetupRouteKind.LosesMaterial,
                    true, false, "material_loss", "Organic condensate drains to waste.",
                    firstPath, waterPath, organicPath);
            case WalkEnd.Gap:
                return Snapshot(ReactionSetupRouteKind.Disconnected,
                    true, false, "missing_organic_return",
                    "The trap holds water, but organic liquid cannot return.",
                    firstPath, waterPath, organicPath);
            default:
                return Snapshot(ReactionSetupRouteKind.Invalid,
                    true, false, "invalid_layout", organic.diagnostic,
                    firstPath, waterPath, organicPath);
        }
    }

    private static WalkResult Walk(string startId, List<string> prefix,
        bool afterTrap, Dictionary<string, string> next,
        Dictionary<string, ReactionSetupFlowPort> byId)
    {
        var path = prefix == null
            ? new List<string>() : new List<string>(prefix);
        var visited = new HashSet<string>(path, StringComparer.Ordinal);
        string id = startId;
        while (true)
        {
            if (!visited.Add(id))
                return End(WalkEnd.Invalid, path, "A liquid route loops back on itself.");
            path.Add(id);
            ReactionSetupFlowPort port = byId[id];
            switch (port.role)
            {
                case ReactionSetupPortRole.FlaskReturn:
                    return End(WalkEnd.Return, path);
                case ReactionSetupPortRole.Waste:
                    return End(WalkEnd.Waste, path);
                case ReactionSetupPortRole.TrapInlet:
                    return afterTrap
                        ? End(WalkEnd.Invalid, path,
                            "Organic liquid loops into a second trap inlet.")
                        : End(WalkEnd.Trap, path);
                case ReactionSetupPortRole.Capped:
                case ReactionSetupPortRole.TrapWaterStore:
                    return End(WalkEnd.Invalid, path,
                        "The flow ends at an incompatible port.");
                case ReactionSetupPortRole.TrapOrganicOverflow:
                    if (!afterTrap)
                        return End(WalkEnd.Invalid, path,
                            "Organic overflow was reached without a trap inlet.");
                    break;
            }

            if (!next.TryGetValue(id, out string nextId))
                return End(WalkEnd.Gap, path);
            id = nextId;
        }
    }

    private static WalkResult End(WalkEnd end, List<string> path,
        string diagnostic = "")
    {
        return new WalkResult
        {
            end = end, path = path, diagnostic = diagnostic
        };
    }

    private static bool AddEdge(Dictionary<string, string> next,
        Dictionary<string, string> previous, string from, string to)
    {
        if (next.ContainsKey(from) || previous.ContainsKey(to))
            return false;
        next.Add(from, to);
        previous.Add(to, from);
        return true;
    }

    private static bool IsTerminal(ReactionSetupPortRole role)
    {
        return role == ReactionSetupPortRole.FlaskReturn ||
            role == ReactionSetupPortRole.Waste ||
            role == ReactionSetupPortRole.Capped ||
            role == ReactionSetupPortRole.TrapWaterStore ||
            role == ReactionSetupPortRole.TrapInlet;
    }

    private static bool DirectionMatchesRole(ReactionSetupFlowPort port)
    {
        switch (port.role)
        {
            case ReactionSetupPortRole.CondenserSource:
            case ReactionSetupPortRole.TrapOrganicOverflow:
            case ReactionSetupPortRole.TrapWaterStore:
                return port.isOutput;
            case ReactionSetupPortRole.TrapInlet:
            case ReactionSetupPortRole.FlaskReturn:
            case ReactionSetupPortRole.Waste:
            case ReactionSetupPortRole.Capped:
                return !port.isOutput;
            default:
                return true;
        }
    }

    private static string[] Append(string[] path, string id)
    {
        var result = new string[path.Length + 1];
        Array.Copy(path, result, path.Length);
        result[path.Length] = id;
        return result;
    }

    private static ReactionSetupRouteSnapshot Invalid(string diagnostic)
    {
        return Snapshot(ReactionSetupRouteKind.Invalid, false, false,
            "invalid_layout", diagnostic, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
    }

    private static ReactionSetupRouteSnapshot Snapshot(ReactionSetupRouteKind kind,
        bool waterRetained, bool organicReturns, string mistakeKey,
        string diagnostic, string[] condensate, string[] water,
        string[] organic)
    {
        return new ReactionSetupRouteSnapshot(kind, waterRetained,
            organicReturns, mistakeKey, diagnostic,
            condensate, water, organic);
    }
}
