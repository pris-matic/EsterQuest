using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A fixed route between apparatus ports. Saved beds supply the collision
// footprint while the artist sprites show the route and its playback.
public sealed class PurificationConveyorSegment2D : MonoBehaviour
{
    [SerializeField] private PurificationPortId output;
    [SerializeField] private PurificationPortId input;
    [SerializeField] private Vector2[] waypoints = Array.Empty<Vector2>();
    [SerializeField] private Sprite trackSprite;
    [SerializeField] private Material trackMaterial;
    [SerializeField] private bool isBright;
    private bool isPreviewPending;
    private bool showSwitchSignal;

    private readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>();
    private const float BeltPixelSize = 0.030f;
    private readonly List<(SpriteRenderer Renderer, Sprite[] Frames, bool Reverse)> artwork = new();
    private PurificationAnimationArt animationArt;
    private SortingGroup artworkGroup;
    private Transform selectedSignal;
    private Transform blockedSignal;
    private Transform pendingSignal;
    private Vector2[] fittedWaypoints;
    private Vector2[] artworkWaypoints;
    private (float Left, float Right, float Y)[] conveyorOpenings =
        Array.Empty<(float Left, float Right, float Y)>();
    private Transform artworkBay;
    private Dictionary<Vector2, int> artworkJoins;
    private static readonly Color TravellingArtwork = new Color(1f, 0.93f, 0.69f, 1f);
    private static readonly Color DimColor = new Color(0.35f, 0.49f, 0.52f, 0.13f);
    private static readonly Color BrightColor = new Color(0.07f, 0.68f, 0.79f, 1f);
    private static readonly Color TravelColor = new Color(0.98f, 0.81f, 0.27f, 1f);
    private bool travelling;

    public PurificationPortId Output => output;
    public PurificationPortId Input => input;
    public IReadOnlyList<Vector2> Waypoints => waypoints;
    internal IReadOnlyList<Vector2> PlaybackWaypoints => fittedWaypoints ?? waypoints;
    internal bool HasMovedBranch { get; private set; }
    public bool IsBright => isBright;
    public bool IsPreviewPending => isPreviewPending;
    private bool CapsCoolingInfeed => artworkBay != null && output == PurificationPortId.SourceOut &&
        input == PurificationPortId.CoolIn;
    private bool CapsCoolingOutfeed => artworkBay != null && output == PurificationPortId.CoolOut &&
        input == PurificationPortId.FilterIn;

    public void Configure(PurificationPortId from, PurificationPortId to, Vector2[] points)
    {
        if (points == null || points.Length < 2)
            throw new ArgumentException("A conveyor segment needs two or more waypoints.", nameof(points));
        output = from;
        input = to;
        waypoints = (Vector2[])points.Clone();
        fittedWaypoints = null;
        artworkWaypoints = null;
        RebuildVisual();
    }

    public void SetStyle(Sprite sprite, Material material)
    {
        trackSprite = sprite;
        trackMaterial = material;
        RebuildVisual();
    }

    internal void ApplyArtwork(PurificationAnimationArt art, Transform bay = null)
    {
        if (artworkGroup != null || art == null || !art.HasConveyorArtwork ||
            waypoints == null || waypoints.Length < 2) return;
        animationArt = art;
        if (bay != null) artworkBay = bay;
        FitArtworkPath();
        Vector2[] path = artworkWaypoints ?? waypoints;
        CachePieces();
        var root = new GameObject("Conveyor Artwork");
        root.transform.SetParent(transform, false);
        artworkGroup = root.AddComponent<SortingGroup>();

        if (artworkJoins != null && artworkJoins.Count > 0)
            BuildJoinedTrack(path);
        else
            BuildStandaloneTrack(path, art);

        if (artwork.Count == 0) return;
        if (HasMovedBranch) ReplaceFootprint(path);
        BuildSwitchSignal(art, path);
        foreach (var renderer in pieces) renderer.enabled = false;
        ApplyArtworkState();
    }

    private void FitArtworkPath()
    {
        HasMovedBranch = artworkBay != null &&
            PurificationConveyorClearance.TryFit(artworkBay, output, input, out artworkWaypoints, out fittedWaypoints);
        if (!HasMovedBranch)
            artworkWaypoints = fittedWaypoints = artworkBay != null ? FitTrack(artworkBay) : null;
        if (artworkWaypoints == null || (!CapsCoolingInfeed && !CapsCoolingOutfeed)) return;

        // Cooling is a crane handoff. Only the rendered belt stops at the bath;
        // the route's station endpoints and the saved collision footprint stay put.
        artworkWaypoints = (Vector2[])artworkWaypoints.Clone();
        if (CapsCoolingInfeed) artworkWaypoints[^1].x -= PurificationStationPlayback.CoolingGapHalfWidth;
        else artworkWaypoints[0].x += PurificationStationPlayback.CoolingGapHalfWidth;
    }

    private void BuildStandaloneTrack(Vector2[] path, PurificationAnimationArt art)
    {
        var bends = new bool[path.Length];
        for (int i = 1; i + 1 < path.Length; i++)
        {
            Vector2 incoming = (path[i - 1] - path[i]).normalized;
            Vector2 outgoing = (path[i + 1] - path[i]).normalized;
            bool horizontalIn = Mathf.Abs(incoming.x) > 0.999f;
            bool verticalIn = Mathf.Abs(incoming.y) > 0.999f;
            bool horizontalOut = Mathf.Abs(outgoing.x) > 0.999f;
            bool verticalOut = Mathf.Abs(outgoing.y) > 0.999f;
            if (!(horizontalIn && verticalOut || verticalIn && horizontalOut)) continue;

            bends[i] = true;
            var corner = AddArtworkTile("Corner", art.Clip(PurificationClip.BeltCorner),
                path[i], reverse: horizontalIn, order: 1);
            corner.flipX = incoming.x > 0.5f || outgoing.x > 0.5f;
            corner.flipY = incoming.y < -0.5f || outgoing.y < -0.5f;
        }

        for (int i = 0; i + 1 < path.Length; i++)
        {
            Vector2 start = path[i];
            Vector2 delta = path[i + 1] - start;
            float length = delta.magnitude;
            if (length < 0.01f) continue;
            bool horizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            Vector2 direction = delta / length;
            // Leave one pixel underneath the corner for a clean join.
            float inset = (horizontal ? 11f : 10f) * BeltPixelSize;
            float startInset = bends[i] ? inset : 0f;
            float endInset = bends[i + 1] ? inset : 0f;
            if (length <= startInset + endInset) continue;
            BuildStraight(start + direction * startInset,
                path[i + 1] - direction * endInset, horizontal,
                capAtStart: (fittedWaypoints == null || CapsCoolingOutfeed) && i == 0,
                capAtEnd: (fittedWaypoints == null || CapsCoolingInfeed) && i == path.Length - 2,
                coolingCap: CapsCoolingOutfeed && i == 0 || CapsCoolingInfeed && i == path.Length - 2);
        }

    }

    private Vector2[] FitTrack(Transform bay)
    {
        Transform source = FindStation(bay, output);
        Transform destination = FindStation(bay, input);
        if (source == null || destination == null) return null;

        Vector2 start = source.position;
        Vector2 end = destination.position;
        var path = new List<Vector2>(waypoints);
        if (output == PurificationPortId.SourceOut &&
            (input == PurificationPortId.CoolIn || input == PurificationPortId.WorkupPreFilterIn) &&
            path.Count == 2)
        {
            // The two saved lead-ins sit half a tile below the first machine.
            return new[] { new Vector2(start.x, end.y), end };
        }
        if (output == PurificationPortId.SourceOut)
            start.y += PurificationStationPlayback.FeedDeckLift;

        if (output == PurificationPortId.WorkupOrganicOut &&
            input == PurificationPortId.WorkupWasteIn && path.Count == 4 &&
            Mathf.Abs(path[0].y - path[1].y) < 0.01f)
        {
            // Give the leftmost funnel branch its own exit. It used to cross
            // the center outlet as soon as it left the funnel.
            path[0] = new Vector2(path[0].x, start.y);
            path.Insert(1, new Vector2(path[0].x, path[1].y));
        }

        JoinStation(path, start);
        path.Reverse();
        bool centerReceiver = input is PurificationPortId.DirectReceiverIn or
            PurificationPortId.AspirinProductIn or PurificationPortId.WorkupProductIn or
            PurificationPortId.WorkupWasteIn;
        JoinStation(path, end, centerReceiver);
        path.Reverse();
        return path.ToArray();
    }

    // Continue straight into the machine. An offset side approach turns only
    // underneath the apparatus, and a top/bottom approach keeps its lane.
    private static void JoinStation(List<Vector2> path, Vector2 station, bool centerReceiver = false)
    {
        Vector2 port = path[0];
        Vector2 direction = path[1] - port;
        if (Mathf.Abs(direction.x) < Mathf.Abs(direction.y))
        {
            if (centerReceiver && path.Count > 2 &&
                Mathf.Abs(path[1].y - path[2].y) < 0.01f)
            {
                path[0] = station;
                path[1] = new Vector2(station.x, path[1].y);
            }
            else
                path[0] = new Vector2(port.x, station.y);
            return;
        }
        if (Mathf.Abs(port.y - station.y) < 0.01f)
        {
            path[0] = station;
            return;
        }
        if (Mathf.Abs(port.y - station.y) <= 0.55f &&
            path.Count > 2 && Mathf.Abs(path[1].x - path[2].x) < 0.01f)
        {
            path[1] = new Vector2(path[1].x, station.y);
            path[0] = station;
            return;
        }
        path[0] = new Vector2(station.x, port.y);
        if ((path[0] - station).sqrMagnitude > 0.0001f) path.Insert(0, station);
    }

    private static Transform FindStation(Transform bay, PurificationPortId port)
    {
        string station = port switch
        {
            PurificationPortId.SourceOut => "SourceStation",
            PurificationPortId.CoolIn or PurificationPortId.CoolOut => "CoolingStation",
            PurificationPortId.FilterIn or PurificationPortId.FilterSolidOut or
                PurificationPortId.FilterLiquidOut => "FilterStation",
            PurificationPortId.DirectReceiverIn => "DirectReceiver",
            PurificationPortId.AspirinProductIn => "ProductCollectionSlot",
            PurificationPortId.WorkupPreFilterIn or PurificationPortId.WorkupPreFilterOut or
                PurificationPortId.WorkupPreFilterBypassOut => "WorkupPreFilter",
            PurificationPortId.WorkupWashIn or PurificationPortId.WorkupOrganicOut or
                PurificationPortId.WorkupAqueousOut => "WorkupFunnel",
            PurificationPortId.WorkupDryerIn or PurificationPortId.WorkupDryerOut or
                PurificationPortId.WorkupDryerBypassOut => "WorkupDryer",
            PurificationPortId.WorkupDistillIn or PurificationPortId.WorkupDistillOut or
                PurificationPortId.WorkupDistillBypassOut => "WorkupDistillation",
            PurificationPortId.WorkupProductIn => "WorkupResultShelf",
            PurificationPortId.WorkupWasteIn => "AqueousWasteReceiver",
            _ => null
        };
        return station != null ? bay.Find(station) : null;
    }

    internal static void BuildArtworkNetwork(Transform bay, PurificationConveyorSegment2D[] segments,
        PurificationAnimationArt art, Material material)
    {
        if (!art.HasConveyorArtwork) return;
        var vertices = new HashSet<Vector2>();
        var openings = PurificationStationPlayback.FindConveyorOpenings(bay);
        foreach (var segment in segments)
        {
            segment.artworkBay = bay;
            segment.conveyorOpenings = openings;
            segment.FitArtworkPath();
            vertices.UnionWith(segment.artworkWaypoints ?? segment.waypoints);
        }

        // Only build joins at physical route vertices. Through tracks contribute both
        // arms when a bypass meets the middle of a straight.
        var joins = new Dictionary<Vector2, int>();
        foreach (Vector2 point in vertices)
        {
            int arms = 0;
            foreach (var segment in segments)
            {
                Vector2[] path = segment.artworkWaypoints ?? segment.waypoints;
                for (int i = 1; i < path.Length; i++)
                {
                    if (!IsOnSpan(point, path[i - 1], path[i])) continue;
                    arms |= Arm(point, path[i - 1]) | Arm(point, path[i]);
                }
            }
            if ((arms & 3) != 0 && (arms & 12) != 0 && art.BeltJoin(arms) != null)
                joins.Add(point, arms);
        }

        foreach (var segment in segments)
        {
            segment.artworkJoins = joins;
            segment.ApplyArtwork(art, bay);
        }

        var root = new GameObject("Conveyor Junctions").transform;
        root.SetParent(bay, false);
        foreach (var (point, arms) in joins)
        {
            var join = new GameObject("Belt join").transform;
            join.SetParent(root, false);
            join.position = new Vector3(point.x, point.y, bay.position.z);
            Sprite sprite = art.BeltJoin(arms);
            join.localScale = Vector3.one * (BeltPixelSize * sprite.pixelsPerUnit);
            var renderer = join.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 2;
        }
    }

    private void BuildJoinedTrack(Vector2[] path)
    {
        for (int i = 1; i < path.Length; i++)
        {
            Vector2 start = path[i - 1];
            Vector2 end = path[i];
            Vector2 direction = (end - start).normalized;
            if (direction == Vector2.zero) continue;

            var cuts = new List<float>();
            foreach (Vector2 junction in artworkJoins.Keys)
                if (IsOnSpan(junction, start, end))
                    cuts.Add(Vector2.Dot(junction - start, direction));
            cuts.Sort();

            float length = Vector2.Distance(start, end);
            float cursor = 0f;
            bool horizontal = Mathf.Abs(direction.x) > 0.5f;
            float before = (horizontal ? 14f : direction.y > 0f ? 17f : 11f) * BeltPixelSize;
            float after = (horizontal ? 14f : direction.y > 0f ? 11f : 17f) * BeltPixelSize;
            foreach (float cut in cuts)
            {
                DrawSpan(cursor, cut - before);
                cursor = cut + after;
            }
            DrawSpan(cursor, length);

            void DrawSpan(float from, float to)
            {
                if (to - from < 0.01f) return;
                bool capAtStart = CapsCoolingOutfeed && i == 1 && from == 0f;
                bool capAtEnd = CapsCoolingInfeed && i == path.Length - 1 && to == length;
                BuildStraight(start + direction * from, start + direction * to, horizontal,
                    capAtStart, capAtEnd, coolingCap: capAtStart || capAtEnd);
            }
        }
    }

    private static bool IsOnSpan(Vector2 point, Vector2 start, Vector2 end)
    {
        const float tolerance = 0.001f;
        Vector2 delta = end - start;
        if (delta.sqrMagnitude < tolerance * tolerance ||
            Mathf.Abs(delta.x) > tolerance && Mathf.Abs(delta.y) > tolerance)
            return false;
        float along = Vector2.Dot(point - start, delta) / delta.sqrMagnitude;
        return along >= -tolerance && along <= 1f + tolerance &&
            (point - (start + delta * along)).sqrMagnitude < tolerance * tolerance;
    }

    private static int Arm(Vector2 center, Vector2 end)
    {
        Vector2 delta = end - center;
        if (delta.x < -0.001f) return 1;
        if (delta.x > 0.001f) return 2;
        if (delta.y > 0.001f) return 4;
        return delta.y < -0.001f ? 8 : 0;
    }

    private void ReplaceFootprint(Vector2[] path)
    {
        int layer = gameObject.layer;
        foreach (Transform child in transform)
        {
            if (!child.name.StartsWith("Bed_", StringComparison.Ordinal)) continue;
            if (child.TryGetComponent(out BoxCollider2D old))
            {
                layer = child.gameObject.layer;
                old.enabled = false;
            }
        }
        var footprint = new GameObject("Fitted belt footprint") { layer = layer };
        footprint.transform.SetParent(transform, false);
        for (int i = 1; i < path.Length; i++)
        {
            Vector2 delta = path[i] - path[i - 1];
            if (delta.sqrMagnitude < 0.0001f) continue;
            Vector2 mid = (path[i] + path[i - 1]) * 0.5f;
            var box = footprint.AddComponent<BoxCollider2D>();
            box.offset = footprint.transform.InverseTransformPoint(mid);
            box.size = new Vector2(Mathf.Abs(delta.x) + 0.58f, Mathf.Abs(delta.y) + 0.58f);
        }
    }

    private void BuildSwitchSignal(PurificationAnimationArt art, Vector2[] path)
    {
        // Use the first exposed span. Short internal elbows are beneath the machine.
        int span = 0;
        while (span + 2 < path.Length && (path[span + 1] - path[span]).sqrMagnitude < 2.89f)
            span++;
        Vector2 delta = path[span + 1] - path[span];
        Vector2 direction = delta.normalized;
        float clearance = direction.y > 0.5f &&
            (output == PurificationPortId.WorkupOrganicOut || output == PurificationPortId.WorkupAqueousOut ||
             output == PurificationPortId.WorkupDistillOut) ? 3.15f : 1.9f;
        Vector2 position = path[span] + direction *
            Mathf.Clamp(span == 0 ? clearance : 0.55f, delta.magnitude * 0.5f,
                Mathf.Max(delta.magnitude * 0.5f, delta.magnitude - 0.46f));
        if (fittedWaypoints == null)
            position = path[span] + delta * 0.45f;

        selectedSignal = Signal("Open switch arrow");
        blockedSignal = Signal("Closed switch gate");
        pendingSignal = Signal("Undecided switch light");
        Color rim = new Color32(38, 34, 31, 255);
        Color green = new Color32(164, 238, 133, 255);
        Color red = new Color32(216, 87, 70, 255);
        Color cream = new Color32(255, 219, 163, 255);
        Stripe(selectedSignal, new Vector2(-0.05f, 0f), 0.33f, 0.15f, 0f, rim);
        Stripe(selectedSignal, new Vector2(0.05f, 0.074f), 0.24f, 0.13f, -45f, rim);
        Stripe(selectedSignal, new Vector2(0.05f, -0.074f), 0.24f, 0.13f, 45f, rim);
        Stripe(selectedSignal, new Vector2(-0.05f, 0f), 0.33f, 0.075f, 0f, green);
        Stripe(selectedSignal, new Vector2(0.05f, 0.074f), 0.20f, 0.075f, -45f, green);
        Stripe(selectedSignal, new Vector2(0.05f, -0.074f), 0.20f, 0.075f, 45f, green);
        Stripe(blockedSignal, Vector2.zero, 0.17f, 0.54f, 0f, rim);
        Stripe(blockedSignal, Vector2.zero, 0.10f, 0.47f, 0f, red);
        Stripe(blockedSignal, new Vector2(0f, -0.13f), 0.10f, 0.076f, 0f, cream);
        Stripe(blockedSignal, new Vector2(0f, 0.13f), 0.10f, 0.076f, 0f, cream);
        Stripe(pendingSignal, Vector2.zero, 0.25f, 0.25f, 45f, rim);
        Stripe(pendingSignal, Vector2.zero, 0.16f, 0.16f, 45f, new Color32(248, 194, 94, 255));

        Transform Signal(string name)
        {
            var signal = new GameObject(name).transform;
            signal.SetParent(transform, false);
            signal.position = new Vector3(position.x, position.y, transform.position.z);
            signal.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));
            return signal;
        }

        void Stripe(Transform signal, Vector2 center, float width, float height, float angle, Color tint)
        {
            var stripe = new GameObject("Signal stripe").transform;
            stripe.SetParent(signal, false);
            stripe.localRotation = Quaternion.Euler(0f, 0f, angle);
            stripe.localPosition = center - (Vector2)(stripe.localRotation * Vector3.up) * (height * 0.5f);
            var renderer = stripe.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = art.Fill;
            renderer.sharedMaterial = trackMaterial;
            renderer.color = tint;
            renderer.sortingOrder = tint == rim ? 6 : tint == cream ? 8 : 7;
            Vector2 size = art.Fill.bounds.size;
            stripe.localScale = new Vector3(width / size.x, height / size.y, 1f);
        }
    }

    private void BuildStraight(Vector2 start, Vector2 end, bool horizontal,
        bool capAtStart, bool capAtEnd, bool coolingCap = false)
    {
        if (!horizontal || conveyorOpenings.Length == 0)
        {
            DrawStraight(start, end, horizontal, capAtStart, capAtEnd, coolingCap);
            return;
        }

        // Cut only the artwork. The carrier path and colliders continue through each insert.
        bool rightward = end.x > start.x;
        float left = Mathf.Min(start.x, end.x);
        float right = Mathf.Max(start.x, end.x);
        float cursor = left;
        foreach (var opening in conveyorOpenings)
        {
            if (Mathf.Abs(start.y - opening.Y) > 0.001f ||
                Mathf.Abs(end.y - opening.Y) > 0.001f ||
                opening.Right <= cursor || opening.Left >= right) continue;
            DrawSpan(cursor, opening.Left);
            cursor = opening.Right;
        }
        DrawSpan(cursor, right);

        void DrawSpan(float low, float high)
        {
            if (high - low < 0.001f) return;
            Vector2 from = new(rightward ? low : high, start.y);
            Vector2 to = new(rightward ? high : low, end.y);
            DrawStraight(from, to, true, capAtStart && from == start, capAtEnd && to == end, coolingCap);
        }
    }

    private void DrawStraight(Vector2 start, Vector2 end, bool horizontal,
        bool capAtStart, bool capAtEnd, bool coolingCap)
    {
        Vector2 sheetDirection = horizontal ? Vector2.right : Vector2.down;
        bool reverse = Vector2.Dot(end - start, sheetDirection) < 0f;
        if (reverse)
        {
            (start, end) = (end, start);
            (capAtStart, capAtEnd) = (capAtEnd, capAtStart);
        }

        Vector2 delta = end - start;
        float length = delta.magnitude;
        Vector2 direction = delta / length;
        Quaternion rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(sheetDirection, direction));
        float capLength = Mathf.Min(8f * BeltPixelSize, length * (coolingCap ? 0.4f : 0.22f));
        float offset = 0f;
        if (capAtStart)
            Draw(horizontal ? PurificationClip.BeltSideLeft : PurificationClip.BeltFrontTop,
                capLength, "End cap");

        float middleLength = length - offset - (capAtEnd ? capLength : 0f);
        int count = Mathf.Max(1, Mathf.RoundToInt(middleLength / ((coolingCap ? 13f : 16f) * BeltPixelSize)));
        for (int tile = 0; tile < count; tile++)
            Draw(horizontal ? PurificationClip.BeltSideMiddle : PurificationClip.BeltFrontMiddle,
                middleLength / count, "Belt middle");
        if (capAtEnd)
            Draw(horizontal ? PurificationClip.BeltSideRight : PurificationClip.BeltFrontBottom,
                capLength, "End cap");

        void Draw(PurificationClip clip, float tileLength, string label)
        {
            Sprite[] frames = animationArt.Clip(clip);
            var renderer = AddArtworkTile(label, frames,
                start + direction * (offset + tileLength * 0.5f), reverse);
            renderer.transform.rotation = rotation;
            Vector2 bounds = frames[0].bounds.size;
            Vector3 scale = renderer.transform.localScale;
            if (horizontal) scale.x = tileLength / bounds.x;
            else scale.y = tileLength / bounds.y;
            renderer.transform.localScale = scale;
            offset += tileLength;
        }
    }

    private SpriteRenderer AddArtworkTile(string label, Sprite[] frames, Vector2 position,
        bool reverse, int order = 0)
    {
        var tile = new GameObject(label);
        tile.transform.SetParent(artworkGroup.transform, false);
        tile.transform.position = new Vector3(position.x, position.y, transform.position.z);
        float scale = BeltPixelSize * frames[0].pixelsPerUnit;
        tile.transform.localScale = new Vector3(scale, scale, 1f);
        var renderer = tile.AddComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        if (trackMaterial != null) renderer.sharedMaterial = trackMaterial;
        renderer.sortingOrder = order;
        artwork.Add((renderer, frames, reverse));
        return renderer;
    }

    public void SetBright(bool bright)
    {
        isBright = bright;
        ApplyColor();
    }

    public void SetPreviewPending(bool pending)
    {
        isPreviewPending = pending;
        ApplyColor();
    }

    internal void SetSwitchSignal(bool visible)
    {
        showSwitchSignal = visible;
        UpdateSwitchSignal();
    }

    public void SetTravelling(bool active)
    {
        travelling = active;
        ApplyColor();
    }

    public void EnsureSolidFootprint()
    {
        foreach (Transform piece in transform)
        {
            if (!piece.gameObject.activeSelf || !piece.name.StartsWith("Bed_")) continue;
            SpriteRenderer renderer = piece.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) continue;
            BoxCollider2D solid = piece.GetComponent<BoxCollider2D>();
            if (solid == null) solid = piece.gameObject.AddComponent<BoxCollider2D>();
            solid.isTrigger = false;
            solid.size = renderer.sprite.bounds.size;
        }
    }

    private void Awake()
    {
        CachePieces();
        ApplyColor();
    }

    private void CachePieces()
    {
        pieces.Clear();
        foreach (Transform child in transform)
            if (child.gameObject.activeSelf && child.TryGetComponent(out SpriteRenderer renderer))
                pieces.Add(renderer);
    }

    private void RebuildVisual()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                child.SetActive(false);
                Destroy(child);
            }
            else DestroyImmediate(child);
        }
        pieces.Clear();
        artwork.Clear();
        artworkGroup = null;
        selectedSignal = blockedSignal = pendingSignal = null;
        if (trackSprite != null && waypoints != null) BuildSavedTrack();
        if (animationArt != null) ApplyArtwork(animationArt);
        ApplyColor();
    }

    private void BuildSavedTrack()
    {
        for (int i = 0; i + 1 < waypoints.Length; i++)
        {
            Vector2 start = waypoints[i];
            Vector2 end = waypoints[i + 1];
            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.01f) continue;
            Vector2 direction = delta / length;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            Vector2 middle = (start + end) * 0.5f;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            AddPiece("Bed_" + i, middle, angle, length, 0.58f, 2);
            int tieCount = Mathf.Max(1, Mathf.CeilToInt(length / 0.8f));
            for (int tie = 0; tie < tieCount; tie++)
                AddPiece("Tie_" + i + "_" + tie,
                    start + direction * (length * (tie + 0.5f) / tieCount),
                    angle, 0.13f, 0.68f, 3);
            AddPiece("Rail_Left_" + i, middle + normal * 0.21f,
                angle, length, 0.075f, 4);
            AddPiece("Rail_Right_" + i, middle - normal * 0.21f,
                angle, length, 0.075f, 4);
        }
        EnsureSolidFootprint();
    }

    private void AddPiece(string name, Vector2 position, float angle,
        float width, float height, int order)
    {
        var piece = new GameObject(name);
        piece.transform.SetParent(transform);
        piece.transform.position = position;
        piece.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        piece.transform.localScale = new Vector3(width / trackSprite.bounds.size.x,
            height / trackSprite.bounds.size.y, 1f);
        SpriteRenderer renderer = piece.AddComponent<SpriteRenderer>();
        renderer.sprite = trackSprite;
        renderer.sharedMaterial = trackMaterial;
        renderer.sortingOrder = order;
        pieces.Add(renderer);
    }

    private void ApplyColor()
    {
        if (artwork.Count > 0)
        {
            ApplyArtworkState();
            return;
        }
        foreach (SpriteRenderer renderer in pieces)
        {
            if (renderer == null) continue;
            Color color = travelling ? TravelColor : isBright ? BrightColor :
                isPreviewPending ? new Color(0.91f, 0.61f, 0.17f, 0.66f) : DimColor;
            if (renderer.name.StartsWith("Bed_"))
                color = travelling ? new Color(0.42f, 0.36f, 0.2f, 1f) :
                    isBright ? new Color(0.12f, 0.4f, 0.46f, 1f) :
                    isPreviewPending ? new Color(0.48f, 0.36f, 0.18f, 0.42f) :
                    new Color(0.34f, 0.44f, 0.45f, 0.08f);
            else if (renderer.name.StartsWith("Tie_"))
                color = travelling ? new Color(1f, 0.87f, 0.44f, 1f) :
                    isBright ? new Color(0.27f, 0.78f, 0.82f, 1f) :
                    isPreviewPending ? new Color(0.95f, 0.68f, 0.23f, 0.72f) : DimColor;
            renderer.color = color;
        }
    }

    private void ApplyArtworkState()
    {
        // Keep route priority separate from the ordering of tiles within a belt.
        artworkGroup.sortingOrder = travelling || isBright ? 4 : isPreviewPending ? 3 : 2;
        Color color = travelling ? TravellingArtwork : Color.white;
        foreach (var tile in artwork)
        {
            if (tile.Renderer == null) continue;
            tile.Renderer.color = color;
            if (!travelling) tile.Renderer.sprite = tile.Frames[0];
        }
        UpdateSwitchSignal();
    }

    private void UpdateSwitchSignal()
    {
        if (selectedSignal == null || blockedSignal == null) return;
        selectedSignal.gameObject.SetActive(showSwitchSignal && isBright);
        blockedSignal.gameObject.SetActive(showSwitchSignal && !isBright);
        pendingSignal.gameObject.SetActive(!showSwitchSignal && isPreviewPending);
    }

    private void Update()
    {
        if (!travelling) return;
        int beat = Mathf.FloorToInt(Time.unscaledTime * 12f);
        foreach (var tile in artwork)
        {
            if (tile.Renderer == null) continue;
            int index = beat % tile.Frames.Length;
            if (tile.Reverse && index != 0) index = tile.Frames.Length - index;
            tile.Renderer.sprite = tile.Frames[index];
        }
    }
}
