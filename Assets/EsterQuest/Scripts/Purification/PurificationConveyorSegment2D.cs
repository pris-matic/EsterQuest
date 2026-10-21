using System;
using System.Collections.Generic;
using UnityEngine;

// One fixed physical track between two apparatus ports. The paired rails and
// repeated crossbars make the placeholder read as a conveyor/track in play.
public sealed class PurificationConveyorSegment2D : MonoBehaviour
{
    [SerializeField] private PurificationPortId output;
    [SerializeField] private PurificationPortId input;
    [SerializeField] private Vector2[] waypoints = Array.Empty<Vector2>();
    [SerializeField] private Sprite trackSprite;
    [SerializeField] private Material trackMaterial;
    [SerializeField] private bool isBright;

    private readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>();
    private static readonly Color DimColor = new Color(0.35f, 0.49f, 0.52f, 0.13f);
    private static readonly Color BrightColor = new Color(0.07f, 0.68f, 0.79f, 1f);
    private static readonly Color TravelColor = new Color(0.98f, 0.81f, 0.27f, 1f);
    private bool travelling;

    public PurificationPortId Output => output;
    public PurificationPortId Input => input;
    public IReadOnlyList<Vector2> Waypoints => waypoints;
    public bool IsBright => isBright;

    public void Configure(PurificationPortId from, PurificationPortId to, Vector2[] points)
    {
        if (points == null || points.Length < 2)
            throw new ArgumentException("A conveyor segment needs two or more waypoints.", nameof(points));
        output = from;
        input = to;
        waypoints = (Vector2[])points.Clone();
        RebuildVisual();
    }

    public void SetStyle(Sprite sprite, Material material)
    {
        trackSprite = sprite;
        trackMaterial = material;
        RebuildVisual();
    }

    public void SetBright(bool bright)
    {
        isBright = bright;
        ApplyColor();
    }

    public void SetTravelling(bool active)
    {
        travelling = active;
        ApplyColor();
    }

    private void Awake()
    {
        CachePieces();
        ApplyColor();
    }

    private void CachePieces()
    {
        pieces.Clear();
        foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true))
            pieces.Add(renderer);
    }

    private void RebuildVisual()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }
        pieces.Clear();
        if (trackSprite == null || waypoints == null || waypoints.Length < 2) return;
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
        ApplyColor();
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
        foreach (SpriteRenderer renderer in pieces)
        {
            if (renderer == null) continue;
            Color color = travelling ? TravelColor : isBright ? BrightColor : DimColor;
            if (renderer.name.StartsWith("Bed_"))
                color = travelling ? new Color(0.42f, 0.36f, 0.2f, 1f) :
                    isBright ? new Color(0.12f, 0.4f, 0.46f, 1f) :
                    new Color(0.34f, 0.44f, 0.45f, 0.08f);
            else if (renderer.name.StartsWith("Tie_"))
                color = travelling ? new Color(1f, 0.87f, 0.44f, 1f) :
                    isBright ? new Color(0.27f, 0.78f, 0.82f, 1f) : DimColor;
            renderer.color = color;
        }
    }
}
