using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The trial still owns sample motion and route choices. This component draws each shared
// conveyor surface once, then reads those choices to light and animate it.
public sealed class AspirinTrialBeltArtwork2D : MonoBehaviour
{
    public const string RootName = "Artist Conveyor Artwork";
    private const float BeltPixel = 0.0275f;
    private const float PaperBeltPixel = 0.013f;

    [Serializable]
    private sealed class Part
    {
        public SpriteRenderer renderer;
        public PurificationClip clip;
        public bool animate;
        public bool reverse;
        public AspirinTrialRail2D[] rails;
        public bool[] reverseForRail;
        [NonSerialized] public Sprite[] frames;
        [NonSerialized] public bool wasMoving;
    }

    private sealed class Lane
    {
        internal readonly Vector2 Start;
        internal readonly Vector2 End;
        internal readonly Dictionary<AspirinTrialRail2D, bool> Rails = new();
        internal bool Reverse;

        internal Lane(Vector2 start, Vector2 end, bool reverse)
        { Start = start; End = end; Reverse = reverse; }
    }

    private readonly struct Span
    {
        internal readonly Vector2 Start;
        internal readonly Vector2 End;
        internal readonly AspirinTrialRail2D Rail;
        internal bool Horizontal => Start.y == End.y;

        internal Span(Vector2 start, Vector2 end, AspirinTrialRail2D rail)
        { Start = start; End = end; Rail = rail; }

        internal bool Contains(Vector2 point) =>
            point.x >= Mathf.Min(Start.x, End.x) && point.x <= Mathf.Max(Start.x, End.x) &&
            point.y >= Mathf.Min(Start.y, End.y) && point.y <= Mathf.Max(Start.y, End.y);
    }

    [SerializeField] private AspirinTrialHandoffBelt2D handoff;
    [SerializeField] private List<Part> parts = new();
    private PurificationAnimationArt artwork;
    private static readonly Color ChosenTrack = new Color(0.65f, 1f, 1f);

    public static Transform Build(Transform trial)
    {
        Transform existing = trial.Find(RootName);
        if (existing != null) return existing;
        PurificationAnimationArt art = PurificationAnimationArt.Load();
        if (art == null || !art.HasConveyorArtwork) return null;

        var handoffs = trial.GetComponentsInChildren<AspirinTrialHandoffBelt2D>();
        var rails = trial.GetComponentsInChildren<AspirinTrialRail2D>();
        Transform root = Child(trial, RootName);
        foreach (AspirinTrialHandoffBelt2D belt in handoffs)
        {
            if (belt.Waypoints == null || belt.Waypoints.Length < 2) continue;
            Material material = TrackMaterial(belt.transform);
            var network = Child(root, belt.name).gameObject.AddComponent<AspirinTrialBeltArtwork2D>();
            network.handoff = belt;
            network.AddTracks(Spans(belt.Waypoints, null), art, material, BeltPixel);
            HidePlaceholders(belt.transform);
        }
        AddRouteNetwork("Isolation Tracks", rails.Where(rail => rail.transform.parent?.name == "OneSampleConveyor"), BeltPixel);
        AddRouteNetwork("Paper Feed Tracks", rails.Where(rail => rail.Kind is
            AspirinTrialRailKind.PaperFeedMatching or AspirinTrialRailKind.PaperFeedSmall), PaperBeltPixel);
        return root;

        void AddRouteNetwork(string label, IEnumerable<AspirinTrialRail2D> input, float pixel)
        {
            AspirinTrialRail2D[] paths = input.Where(rail => rail.Waypoints is { Length: >= 2 }).ToArray();
            if (paths.Length == 0) return;
            Material material = TrackMaterial(paths[0].transform);
            var network = Child(root, label).gameObject.AddComponent<AspirinTrialBeltArtwork2D>();
            network.AddTracks(paths.SelectMany(rail => Spans(rail.Waypoints, rail)), art, material, pixel);
            foreach (AspirinTrialRail2D rail in paths) HidePlaceholders(rail.transform);
        }
    }

    private static Transform Child(Transform parent, string label)
    {
        Transform child = new GameObject(label).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static bool IsPlaceholder(SpriteRenderer part) =>
        part.name.StartsWith("Rail", StringComparison.Ordinal) ||
        part.name.StartsWith("Tie_", StringComparison.Ordinal);

    private static Material TrackMaterial(Transform track) => track.GetComponentsInChildren<SpriteRenderer>(true)
        .FirstOrDefault(IsPlaceholder)?.sharedMaterial;

    private static void HidePlaceholders(Transform track)
    {
        foreach (SpriteRenderer renderer in track.GetComponentsInChildren<SpriteRenderer>(true))
            if (IsPlaceholder(renderer)) renderer.enabled = false;
    }

    private static IEnumerable<Span> Spans(Vector2[] points, AspirinTrialRail2D rail)
    {
        for (int i = 1; i < points.Length; i++)
            if (points[i - 1] != points[i]) yield return new Span(points[i - 1], points[i], rail);
    }

    private void AddTracks(IEnumerable<Span> paths, PurificationAnimationArt art, Material material, float pixel)
    {
        Span[] spans = paths.ToArray();
        // Split at every route endpoint and true crossing before merging shared spans.
        var vertices = new HashSet<Vector2>(spans.SelectMany(span => new[] { span.Start, span.End }));
        foreach (Span horizontal in spans.Where(span => span.Horizontal))
        foreach (Span vertical in spans.Where(span => !span.Horizontal))
        {
            var crossing = new Vector2(vertical.Start.x, horizontal.Start.y);
            if (horizontal.Contains(crossing) && vertical.Contains(crossing)) vertices.Add(crossing);
        }

        var lanes = new Dictionary<(Vector2, Vector2), Lane>();
        foreach (Span span in spans)
        {
            bool reverse = span.Horizontal ? span.Start.x > span.End.x : span.Start.y < span.End.y;
            var cuts = vertices.Where(span.Contains).OrderBy(point => span.Horizontal ? point.x : -point.y).ToArray();
            for (int i = 1; i < cuts.Length; i++)
            {
                var key = (cuts[i - 1], cuts[i]);
                if (!lanes.TryGetValue(key, out Lane lane))
                    lanes.Add(key, lane = new Lane(key.Item1, key.Item2, reverse));
                if (span.Rail != null) lane.Rails[span.Rail] = reverse;
            }
        }

        var arms = new Dictionary<Vector2, int>();
        var touching = new Dictionary<Vector2, HashSet<AspirinTrialRail2D>>();
        foreach (Lane lane in lanes.Values)
        {
            bool horizontal = lane.Start.y == lane.End.y;
            Join(lane.Start, horizontal ? 2 : 8, lane);
            Join(lane.End, horizontal ? 1 : 4, lane);
        }
        foreach (var (point, ports) in arms)
        {
            if (!HasJunction(ports)) continue;
            Sprite sprite = art.BeltJoin(ports);
            if (sprite != null)
                AddPart("Belt junction", point, sprite, material, Vector2.one * pixel * sprite.pixelsPerUnit,
                    touching[point].ToArray());
        }
        foreach (Lane lane in lanes.Values)
            AddStraight(lane, arms[lane.Start], arms[lane.End], art, material, pixel);

        void Join(Vector2 point, int port, Lane lane)
        {
            arms.TryGetValue(point, out int existing);
            arms[point] = existing | port;
            if (!touching.TryGetValue(point, out HashSet<AspirinTrialRail2D> routes))
                touching[point] = routes = new HashSet<AspirinTrialRail2D>();
            routes.UnionWith(lane.Rails.Keys);
        }
    }

    private static bool HasJunction(int ports) => (ports & 3) != 0 && (ports & 12) != 0;
    private static bool IsEnd(int ports) => (ports & (ports - 1)) == 0;

    private void AddStraight(Lane lane, int startPorts, int endPorts, PurificationAnimationArt art,
        Material material, float pixel)
    {
        bool horizontal = lane.Start.y == lane.End.y;
        Vector2 direction = horizontal ? Vector2.right : Vector2.down;
        float startCut = HasJunction(startPorts) ? (horizontal ? 14f : 17f) * pixel : 0f;
        float endCut = HasJunction(endPorts) ? (horizontal ? 14f : 11f) * pixel : 0f;
        float length = Vector2.Distance(lane.Start, lane.End) - startCut - endCut;
        if (length < 0.001f) return;
        float startCap = IsEnd(startPorts) ? Mathf.Min(8f * pixel, length * 0.22f) : 0f;
        float endCap = IsEnd(endPorts) ? Mathf.Min(8f * pixel, length * 0.22f) : 0f;
        float middle = length - startCap - endCap;
        int repeat = Mathf.Max(1, Mathf.RoundToInt(middle / (16f * pixel)));
        float at = startCut;
        AspirinTrialRail2D[] rails = lane.Rails.Keys.ToArray();
        bool[] reverse = rails.Select(rail => lane.Rails[rail]).ToArray();
        if (startCap > 0f) Tile(horizontal ? PurificationClip.BeltSideLeft : PurificationClip.BeltFrontTop, startCap);
        for (int i = 0; i < repeat; i++)
            Tile(horizontal ? PurificationClip.BeltSideMiddle : PurificationClip.BeltFrontMiddle, middle / repeat);
        if (endCap > 0f) Tile(horizontal ? PurificationClip.BeltSideRight : PurificationClip.BeltFrontBottom, endCap);

        void Tile(PurificationClip clip, float width)
        {
            Sprite sprite = art.Clip(clip)[0];
            float pixelScale = pixel * sprite.pixelsPerUnit;
            Vector2 scale = horizontal ? new Vector2(width / sprite.bounds.size.x, pixelScale)
                : new Vector2(pixelScale, width / sprite.bounds.size.y);
            Part part = AddPart("Artist belt", lane.Start + direction * (at + width * .5f), sprite, material, scale, rails);
            part.clip = clip;
            part.animate = true;
            part.reverse = lane.Reverse;
            part.reverseForRail = reverse;
            at += width;
        }
    }

    private Part AddPart(string label, Vector2 position, Sprite sprite, Material material,
        Vector2 scale, AspirinTrialRail2D[] rails)
    {
        Transform tile = Child(transform, label);
        tile.position = position;
        tile.localScale = new Vector3(scale.x, scale.y, 1f);
        var renderer = tile.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (material != null) renderer.sharedMaterial = material;
        renderer.sortingOrder = 1;
        var part = new Part { renderer = renderer, rails = rails };
        parts.Add(part);
        return part;
    }

    private void LateUpdate()
    {
        if (artwork == null) artwork = PurificationAnimationArt.Load();
        if (artwork == null) return;
        int tick = Mathf.FloorToInt(Time.unscaledTime * 14f);
        foreach (Part part in parts)
        {
            bool selected = false, moving = handoff != null && handoff.IsInTransit;
            bool reverse = part.reverse;
            for (int index = 0; index < part.rails.Length; index++)
            {
                AspirinTrialRail2D rail = part.rails[index];
                if (rail == null) continue;
                selected |= rail.IsSelected;
                if (!rail.IsMoving) continue;
                moving = true;
                if (part.animate) reverse = part.reverseForRail[index];
            }
            Color tint = selected ? ChosenTrack : Color.white;
            if (part.renderer.color != tint) part.renderer.color = tint;
            if (!part.animate || (!moving && !part.wasMoving)) continue;
            part.wasMoving = moving;
            Sprite[] frames = part.frames ??= artwork.Clip(part.clip);
            int indexInClip = moving ? tick % frames.Length : 0;
            Sprite sprite = frames[moving && reverse ? frames.Length - 1 - indexInClip : indexInClip];
            if (part.renderer.sprite != sprite) part.renderer.sprite = sprite;
        }
    }
}
