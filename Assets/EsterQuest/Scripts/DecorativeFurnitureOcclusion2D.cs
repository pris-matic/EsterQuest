using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class DecorativeFurnitureOcclusion2D
{
    private readonly List<Furniture> pieces = new List<Furniture>();
    private Scene room;
    private int playerLayer;

    public void Update(Scene currentRoom, Collider2D body, SpriteRenderer visual)
    {
        if (body == null || !body.isActiveAndEnabled ||
            visual == null || !visual.enabled || !visual.gameObject.activeInHierarchy)
        {
            Clear();
            return;
        }

        if (currentRoom != room || visual.sortingLayerID != playerLayer)
        {
            Clear();
            room = currentRoom;
            playerLayer = visual.sortingLayerID;
            if (room.IsValid() && room.isLoaded)
                CacheRoomFurniture();
        }

        float feetY = body.bounds.min.y;
        Bounds playerArt = visual.bounds;
        foreach (Furniture piece in pieces)
        {
            // The front of the solid footprint is the depth reference, independent of the walk frame.
            bool coversPlayer = feetY > piece.Footprint.min.y && piece.Overlaps(playerArt);
            piece.SetSortingOffset(coversPlayer ? visual.sortingOrder + 1 - piece.BaseOrder : 0);
        }
    }

    public void Clear()
    {
        foreach (Furniture piece in pieces)
            piece.SetSortingOffset(0);
        pieces.Clear();
        room = default;
    }

    private void CacheRoomFurniture()
    {
        GameObject[] roots = room.GetRootGameObjects();
        GameObject decor = roots.FirstOrDefault(root => root.name == "RoomDecor");
        var looseArt = new List<SpriteRenderer>();
        if (decor != null)
        {
            foreach (Transform cluster in decor.transform)
            {
                SpriteRenderer[] art = GetFurnitureArt(cluster);
                if (!TryCacheFurniture(cluster, art))
                    looseArt.AddRange(art);
            }
        }

        var markedTables = roots.Where(root => root != decor)
            .SelectMany(root => root.GetComponentsInChildren<FurnitureOccluder2D>());
        foreach (FurnitureOccluder2D table in markedTables)
        {
            if (table.isActiveAndEnabled)
                TryCacheFurniture(table.transform, GetFurnitureArt(table.transform));
        }

        // Some tabletop items are authored as a separate cluster above the furniture base.
        foreach (SpriteRenderer detail in looseArt)
        {
            Furniture surface = pieces.FirstOrDefault(piece => piece.Supports(detail));
            surface?.Include(detail);
        }
    }

    private SpriteRenderer[] GetFurnitureArt(Transform cluster)
    {
        return cluster.GetComponentsInChildren<SpriteRenderer>()
            .Where(part => part.enabled && part.sprite != null && part.sortingLayerID == playerLayer)
            .ToArray();
    }

    private bool TryCacheFurniture(Transform cluster, SpriteRenderer[] art)
    {
        if (art.Length == 0 || !cluster.TryGetComponent(out BoxCollider2D hitbox) ||
            !hitbox.isActiveAndEnabled || hitbox.isTrigger)
            return false;

        pieces.Add(new Furniture(hitbox.bounds, art));
        return true;
    }

    private sealed class Furniture
    {
        public readonly Bounds Footprint;
        public readonly int BaseOrder;
        private readonly List<(SpriteRenderer Renderer, int Order)> art =
            new List<(SpriteRenderer, int)>();
        private readonly Bounds surfaceBounds;
        private Bounds artworkBounds;
        private int sortingOffset;

        public Furniture(Bounds footprint, SpriteRenderer[] renderers)
        {
            Footprint = footprint;
            SpriteRenderer baseArt = renderers.OrderBy(renderer => renderer.sortingOrder).First();
            BaseOrder = baseArt.sortingOrder;
            surfaceBounds = baseArt.bounds;
            artworkBounds = surfaceBounds;
            foreach (SpriteRenderer renderer in renderers)
                Include(renderer);
        }

        public void Include(SpriteRenderer renderer)
        {
            art.Add((renderer, renderer.sortingOrder));
            artworkBounds.Encapsulate(renderer.bounds);
        }

        public bool Supports(SpriteRenderer detail)
        {
            Vector3 center = detail.bounds.center;
            center.z = surfaceBounds.center.z;
            return detail.sortingOrder > BaseOrder && surfaceBounds.Contains(center);
        }

        public bool Overlaps(Bounds playerArt)
        {
            Vector3 min = artworkBounds.min;
            Vector3 max = artworkBounds.max;
            Vector3 playerMin = playerArt.min;
            Vector3 playerMax = playerArt.max;
            return min.x < playerMax.x && max.x > playerMin.x &&
                   min.y < playerMax.y && max.y > playerMin.y;
        }

        public void SetSortingOffset(int offset)
        {
            if (offset == sortingOffset) return;
            foreach (var part in art)
            {
                if (part.Renderer != null)
                    part.Renderer.sortingOrder = part.Order + offset;
            }
            sortingOffset = offset;
        }
    }
}
