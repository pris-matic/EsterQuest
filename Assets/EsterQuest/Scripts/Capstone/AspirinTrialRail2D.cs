using System;
using UnityEngine;

public enum AspirinTrialRailKind
{
    Feed, Aqueous, Cooling, BypassCooling, FilterAfterCooling,
    FilterBeforeCooling, Distillation, RetainedSolid, Filtrate, Distillate,
    PaperFeedMatching, PaperFeedSmall
}

// Carries the route centerline and its selection state for the conveyor artwork.
public sealed class AspirinTrialRail2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialRailKind kind;
    [SerializeField] private Vector2[] waypoints;
    [SerializeField] private SpriteRenderer[] pieces;
    public AspirinTrialRailKind Kind => kind;
    public Vector2[] Waypoints => waypoints;
    internal bool IsSelected { get; private set; }
    internal bool IsMoving { get; set; }

    public void Configure(AspirinTrialRailKind route, Vector2[] points,
        SpriteRenderer[] visuals)
    {
        if (points == null || points.Length < 2)
            throw new ArgumentException("A rail needs at least two endpoints.");
        for (int i = 1; i < points.Length; i++)
            if (Mathf.Abs(points[i].x - points[i - 1].x) > 0.001f &&
                Mathf.Abs(points[i].y - points[i - 1].y) > 0.001f)
                throw new ArgumentException("All train track corners must be 90 degrees.");
        kind = route; waypoints = points; pieces = visuals;
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        IsSelected = selected;
        if (pieces == null) return;
        Color color = selected ? new Color(0.15f, 0.86f, 0.97f, 0.95f)
            : new Color(0.45f, 0.56f, 0.57f, 0.4f);
        foreach (SpriteRenderer piece in pieces)
            if (piece != null)
            {
                piece.color = color;
                piece.sortingOrder = selected ? 2 : 1;
            }
    }

    public Vector2 Position(float progress)
    {
        if (waypoints == null || waypoints.Length == 0) return transform.position;
        if (waypoints.Length == 1) return waypoints[0];
        float length = 0f;
        for (int i = 1; i < waypoints.Length; i++)
            length += Vector2.Distance(waypoints[i - 1], waypoints[i]);
        float remaining = Mathf.Clamp01(progress) * length;
        for (int i = 1; i < waypoints.Length; i++)
        {
            float edge = Vector2.Distance(waypoints[i - 1], waypoints[i]);
            if (remaining <= edge || i == waypoints.Length - 1)
                return Vector2.Lerp(waypoints[i - 1], waypoints[i],
                    edge <= 0f ? 1f : remaining / edge);
            remaining -= edge;
        }
        return waypoints[waypoints.Length - 1];
    }
}
