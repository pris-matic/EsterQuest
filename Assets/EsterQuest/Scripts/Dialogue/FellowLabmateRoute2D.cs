using UnityEngine;

public class FellowLabmateRoute2D : MonoBehaviour
{
    [SerializeField] private string roomId;
    [SerializeField] private string levelId;
    [SerializeField] private Transform companionEntry;
    [SerializeField] private Collider2D roamingBounds;
    [SerializeField] private Transform[] waypoints;

    public string RoomId => roomId;
    public string LevelId => levelId;
    public Transform CompanionEntry => companionEntry;
    public Collider2D RoamingBounds => roamingBounds;
    public Transform[] Waypoints => waypoints;

    public void Configure(
        string routeRoomId,
        string routeLevelId,
        Transform entry,
        Collider2D bounds,
        Transform[] patrolWaypoints)
    {
        roomId = routeRoomId;
        levelId = routeLevelId;
        companionEntry = entry;
        roamingBounds = bounds;
        waypoints = patrolWaypoints;
    }

    public bool Matches(string candidateRoomId, string candidateLevelId)
    {
        return roomId == candidateRoomId && levelId == candidateLevelId;
    }

    public bool Contains(Vector2 worldPosition)
    {
        return roamingBounds != null &&
            roamingBounds.OverlapPoint(worldPosition);
    }

    public bool Validate(out string message)
    {
        if (string.IsNullOrWhiteSpace(roomId) ||
            string.IsNullOrWhiteSpace(levelId))
        {
            message = "Route room and level IDs are required.";
            return false;
        }

        if (companionEntry == null)
        {
            message = "Route companion entry is required.";
            return false;
        }

        if (roamingBounds == null)
        {
            message = "Route roaming bounds are required.";
            return false;
        }

        if (companionEntry.gameObject.scene != gameObject.scene ||
            roamingBounds.gameObject.scene != gameObject.scene)
        {
            message = "Route entry and bounds must be in the route's scene.";
            return false;
        }

        if (!Contains(companionEntry.position))
        {
            message = "Route companion entry is outside the roaming bounds.";
            return false;
        }

        if (waypoints == null || waypoints.Length < 2)
        {
            message = "Route needs at least two waypoints.";
            return false;
        }

        for (int index = 0; index < waypoints.Length; index++)
        {
            Transform waypoint = waypoints[index];

            if (waypoint == null)
            {
                message = $"Waypoint {index + 1} is missing.";
                return false;
            }

            if (!Contains(waypoint.position))
            {
                message =
                    $"Waypoint {index + 1} is outside the roaming bounds.";
                return false;
            }
        }

        message = string.Empty;
        return true;
    }
}
