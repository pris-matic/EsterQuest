using UnityEngine;

// Keeps the south row outside the normal viewport until the player rounds
// the east end of Room 6's guide wall. The scene still has just one camera zone.
public sealed class Room6InteriorViewportLimit2D : MonoBehaviour
{
    [SerializeField] private float wallNorthEdge = -1.1f;
    [SerializeField] private float turnStartX = 24f;
    [SerializeField] private float turnEndX = 33f;

    public void Configure(float northEdge, float startX, float endX)
    {
        wallNorthEdge = northEdge;
        turnStartX = startX;
        turnEndX = Mathf.Max(startX + 0.01f, endX);
    }

    // Returns a minimum CAMERA CENTER Y, not the viewport's bottom edge.
    public float MinimumCameraY(float playerX, float playerY,
        float halfHeight, float fullRoomMinY)
    {
        if (playerY < wallNorthEdge - 0.8f)
            return fullRoomMinY;

        // Show the near half of the 0.8-unit guide wall while keeping the
        // south workstations outside the north-row viewport.
        float northRowMinimum = wallNorthEdge - 0.5f + halfHeight;
        float progress = Mathf.Clamp01((playerX - turnStartX) /
            Mathf.Max(0.01f, turnEndX - turnStartX));
        progress = progress * progress * (3f - 2f * progress);
        return Mathf.Lerp(northRowMinimum, fullRoomMinY, progress);
    }
}
