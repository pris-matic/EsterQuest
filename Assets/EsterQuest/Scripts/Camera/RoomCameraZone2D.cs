using UnityEngine;

public sealed class RoomCameraZone2D : MonoBehaviour
{
    [SerializeField] private string zoneId;
    [SerializeField] private Collider2D activationRegion;
    [SerializeField] private PolygonCollider2D visibleWallBounds;
    public string ZoneId => zoneId;
    public Collider2D ActivationRegion => activationRegion;
    public PolygonCollider2D VisibleWallBounds => visibleWallBounds;
    public void Configure(string id, Collider2D activation, PolygonCollider2D walls)
    {
        zoneId = id; activationRegion = activation; visibleWallBounds = walls;
        if (activation != null) { activation.isTrigger = true; activation.gameObject.layer = 2; }
        if (walls != null) { walls.isTrigger = true; walls.gameObject.layer = 2; }
        gameObject.layer = 2;
    }
    public bool Contains(Vector2 point) => activationRegion != null && activationRegion.enabled && activationRegion.OverlapPoint(point);
}
