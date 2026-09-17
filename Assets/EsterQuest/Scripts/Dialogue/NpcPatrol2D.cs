using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class NpcPatrol2D : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float waypointTolerance = 0.05f;

    private Rigidbody2D body;
    private FellowLabmateFollower2D collisionSafeMover;
    private int targetWaypointIndex;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collisionSafeMover = GetComponent<FellowLabmateFollower2D>();
    }

    public void Configure(Transform[] patrolWaypoints, float speed)
    {
        waypoints = patrolWaypoints;
        moveSpeed = speed;
        targetWaypointIndex = 0;
    }

    private void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        if (InkDialogueController.Instance != null &&
            InkDialogueController.Instance.IsDialogueActive &&
            InkDialogueController.Instance.ActiveNpc ==
                GetComponent<NpcInkInteractable>())
        {
            return;
        }

        Transform targetWaypoint = waypoints[targetWaypointIndex];

        if (targetWaypoint == null)
        {
            targetWaypointIndex = (targetWaypointIndex + 1) % waypoints.Length;
            return;
        }

        Vector2 targetPosition = targetWaypoint.position;
        bool reachedWaypoint;

        if (collisionSafeMover != null)
        {
            reachedWaypoint = collisionSafeMover.MoveToward(
                targetPosition,
                moveSpeed);
        }
        else
        {
            Vector2 nextPosition = Vector2.MoveTowards(
                body.position,
                targetPosition,
                moveSpeed * Time.fixedDeltaTime);
            body.MovePosition(nextPosition);
            reachedWaypoint = Vector2.Distance(
                nextPosition,
                targetPosition) <= waypointTolerance;
        }

        if (reachedWaypoint)
        {
            targetWaypointIndex = (targetWaypointIndex + 1) % waypoints.Length;
        }
    }
}
