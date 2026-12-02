using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ReactionInputDock2D : MonoBehaviour
{
    private const float CenterTolerance = 0.22f;

    [SerializeField] private ReactionCombinationZone owner;
    [SerializeField] private string slotId;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private Sprite emptySprite;
    [SerializeField] private Sprite occupiedSprite;

    private readonly HashSet<ReactionPushToken> centered = new();
    private BoxCollider2D footprint;

    public string SlotId => slotId;

    public void Configure(ReactionCombinationZone zone, string dockSlotId)
    {
        ClearOccupants();
        owner = zone;
        slotId = dockSlotId;
        footprint = GetComponent<BoxCollider2D>();
        footprint.isTrigger = true;
    }

    public void ConfigureArt(SpriteRenderer renderer, Sprite empty, Sprite occupied)
    {
        art = renderer;
        emptySprite = empty;
        occupiedSprite = occupied;
        RefreshArt();
    }

    private void OnTriggerEnter2D(Collider2D other) => UpdateOccupant(other);
    private void OnTriggerStay2D(Collider2D other) => UpdateOccupant(other);

    private void UpdateOccupant(Collider2D other)
    {
        // The jar's inspection reach is a child trigger. Only the wheels count.
        if (other.isTrigger || !other.TryGetComponent(out ReactionPushToken token) ||
            !token.isActiveAndEnabled) return;
        if (footprint == null) footprint = GetComponent<BoxCollider2D>();
        Bounds pad = footprint.bounds;
        Bounds cart = other.bounds;
        Vector2 delta = cart.center - pad.center;
        bool fits = Mathf.Abs(delta.x) + cart.extents.x <= pad.extents.x &&
            Mathf.Abs(delta.y) + cart.extents.y <= pad.extents.y &&
            delta.sqrMagnitude <= CenterTolerance * CenterTolerance;
        if (!fits)
        {
            Release(token);
            return;
        }
        if (!centered.Add(token)) return;
        token.Unavailable += Release;
        owner?.SetDockOccupant(slotId, token, true);
        RefreshArt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.isTrigger && other.TryGetComponent(out ReactionPushToken token))
            Release(token);
    }

    private void OnDisable()
    {
        ClearOccupants();
    }

    internal void ResetTracking()
    {
        foreach (ReactionPushToken token in centered)
            token.Unavailable -= Release;
        centered.Clear();
        if (art != null) art.sprite = emptySprite;
    }

    private void ClearOccupants()
    {
        foreach (ReactionPushToken token in centered)
            if (token != null) owner?.SetDockOccupant(slotId, token, false);
        ResetTracking();
    }

    private void Release(ReactionPushToken token)
    {
        if (!centered.Remove(token)) return;
        token.Unavailable -= Release;
        owner?.SetDockOccupant(slotId, token, false);
        RefreshArt();
    }

    private void RefreshArt()
    {
        if (art == null) return;
        bool accepted = owner != null && !owner.IsTransformed &&
            owner.TryGetSingleAcceptedDockComponent(slotId, out _);
        art.sprite = accepted && occupiedSprite != null ? occupiedSprite : emptySprite;
    }
}
