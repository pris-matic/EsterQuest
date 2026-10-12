using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class NpcPatrol2D : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float waypointTolerance = 0.05f;

    private Rigidbody2D body;
    private FellowLabmateFollower2D collisionSafeMover;
    private readonly RaycastHit2D[] actorBlockHits = new RaycastHit2D[8];
    private Collider2D routeBounds;
    private int targetWaypointIndex;
    private float stalledTime;
    private Vector2 lastPosition;
    private Vector2 recoveryTarget;
    private Vector2 recoveryHeading;
    private int recoveryStage; // 0: patrol, 1: retreat, 2: sidestep, 3: pass
    private bool avoidingActor;

    public bool HasWaypoint => waypoints != null &&
        waypoints.Length > 0 &&
        targetWaypointIndex < waypoints.Length &&
        waypoints[targetWaypointIndex] != null;
    public Vector2 CurrentWaypoint => HasWaypoint
        ? (Vector2)waypoints[targetWaypointIndex].position
        : (Vector2)transform.position;
    public bool IsAvoidingActor => recoveryStage != 0 && avoidingActor;
    public bool IsCurrentMoveBlockedByActor => HasWaypoint && body != null &&
        IsActorBlockingMove(recoveryStage != 0
            ? recoveryTarget : CurrentWaypoint);

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collisionSafeMover = GetComponent<FellowLabmateFollower2D>();
    }

    public void Configure(Transform[] patrolWaypoints, float speed)
    {
        Configure(patrolWaypoints, speed, null);
    }

    public void Configure(Transform[] patrolWaypoints, float speed,
        Collider2D roamingBounds)
    {
        waypoints = patrolWaypoints;
        moveSpeed = speed;
        routeBounds = roamingBounds;
        targetWaypointIndex = 0;
        stalledTime = 0f;
        recoveryStage = 0;
        avoidingActor = false;
        recoveryHeading = Vector2.zero;
        lastPosition = transform.position;
    }

    public void ResetAfterRelocation()
    {
        // Keep targetWaypointIndex: relocation solves the obstruction,
        // not the player's current objective for this patrol leg.
        stalledTime = 0f;
        recoveryStage = 0;
        avoidingActor = false;
        recoveryHeading = Vector2.zero;
        lastPosition = body != null ? body.position : (Vector2)transform.position;
    }

    private void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        if ((collisionSafeMover != null &&
             collisionSafeMover.IsPausedForOwnDialogue) ||
            (InkDialogueController.Instance != null &&
             InkDialogueController.Instance.IsDialogueActive &&
             InkDialogueController.Instance.ActiveNpc ==
                GetComponent<NpcInkInteractable>()))
        {
            return;
        }

        Transform targetWaypoint = waypoints[targetWaypointIndex];

        if (targetWaypoint == null)
        {
            targetWaypointIndex = (targetWaypointIndex + 1) % waypoints.Length;
            return;
        }

        if (recoveryStage == 0 &&
            IsActorBlockingMove(targetWaypoint.position) &&
            !TryStartRecovery(targetWaypoint.position, true))
        {
            stalledTime = 0f;
            lastPosition = body.position;
            return;
        }

        if (Vector2.Distance(body.position, lastPosition) < 0.005f)
        {
            stalledTime += Time.fixedDeltaTime;
        }
        else
        {
            stalledTime = 0f;
        }

        if (stalledTime >= 0.3f)
        {
            if (recoveryStage != 0 ||
                !TryStartRecovery(targetWaypoint.position))
            {
                // A fixed room obstacle can make this waypoint unreachable.
                // The labmate director will choose a collision-free recovery
                // spot. Keep its destination so it cannot loop between this
                // wall and the previous waypoint forever.
                recoveryStage = 0;
                if (GetComponent<FellowLabmateDirector2D>() == null)
                    targetWaypointIndex =
                        (targetWaypointIndex + 1) % waypoints.Length;
            }
            stalledTime = 0f;
        }

        Vector2 targetPosition = recoveryStage != 0
            ? recoveryTarget
            : (Vector2)targetWaypoint.position;
        if (IsActorBlockingMove(targetPosition))
        {
            // Keep this route while another actor occupies it.
            stalledTime = 0f;
            lastPosition = body.position;
            return;
        }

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
            if (recoveryStage == 1)
            {
                if (TryChooseSideTarget(targetWaypoint.position))
                    recoveryStage = 2;
                else
                    ResumeAtOtherWaypoint();
                stalledTime = 0f;
            }
            else if (recoveryStage == 2)
            {
                if (TryChooseForwardTarget(targetWaypoint.position))
                    recoveryStage = 3;
                else
                    ResumeAtOtherWaypoint();
                stalledTime = 0f;
            }
            else if (recoveryStage == 3)
            {
                recoveryStage = 0;
                stalledTime = 0f;
            }
            else
            {
                targetWaypointIndex =
                    (targetWaypointIndex + 1) % waypoints.Length;
            }
        }

        lastPosition = body.position;
    }

    private void ResumeAtOtherWaypoint()
    {
        recoveryStage = 0;
        if (GetComponent<FellowLabmateDirector2D>() == null)
            targetWaypointIndex = (targetWaypointIndex + 1) % waypoints.Length;
    }

    private bool IsActorBlockingMove(Vector2 target)
    {
        Vector2 offset = target - body.position;
        float distance = offset.magnitude;
        if (distance <= 0.001f)
        {
            return false;
        }

        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = false;
        Physics2D.SyncTransforms();
        int count = body.Cast(offset / distance, filter,
            actorBlockHits,
            Mathf.Min(distance, 1.5f));
        Collider2D nearest = null;
        float nearestDistance = float.PositiveInfinity;
        for (int index = 0; index < count; index++)
        {
            RaycastHit2D hit = actorBlockHits[index];
            if (hit.collider != null && hit.distance < nearestDistance)
            {
                nearest = hit.collider;
                nearestDistance = hit.distance;
            }
        }

        return nearest != null &&
            (nearest.GetComponentInParent<PlayerController>() != null ||
             nearest.CompareTag("Player") ||
             nearest.GetComponentInParent<Room3ChemistBDirector>() != null ||
             nearest.GetComponentInParent<NpcPatrol2D>() != null ||
             nearest.GetComponentInParent<FellowLabmateFollower2D>() != null);
    }

    private bool TryStartRecovery(Vector2 waypoint,
        bool actorObstacle = false)
    {
        if (collisionSafeMover == null || routeBounds == null)
        {
            return false;
        }

        Vector2 toward = waypoint - body.position;
        if (toward.sqrMagnitude < 0.001f)
        {
            return false;
        }

        Vector2 retreat = body.position - toward.normalized * 0.25f;
        if (!FitsInsideRoute(retreat))
            return false;

        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = false;
        RaycastHit2D[] hits = new RaycastHit2D[4];
        if (body.Cast((retreat - body.position).normalized,
            filter, hits, Vector2.Distance(body.position, retreat)) > 0)
            return false;

        recoveryTarget = retreat;
        recoveryHeading = toward.normalized;
        recoveryStage = 1;
        avoidingActor = actorObstacle;
        return true;
    }

    private bool TryChooseSideTarget(Vector2 waypoint)
    {
        Vector2 toward = waypoint - body.position;
        if (toward.sqrMagnitude < 0.001f)
            return false;

        Vector2 side = Vector2.Perpendicular(toward.normalized);
        float[] offsets = { 1.3f, 0.8f };
        foreach (float offset in offsets)
        {
            for (int direction = 0; direction < 2; direction++)
            {
                Vector2 candidate = body.position +
                    side * (direction == 0 ? offset : -offset);
                if (!FitsInsideRoute(candidate))
                    continue;

                var filter = new ContactFilter2D();
                filter.SetLayerMask(Physics2D.AllLayers);
                filter.useTriggers = false;
                RaycastHit2D[] hits = new RaycastHit2D[4];
                if (body.Cast((candidate - body.position).normalized,
                    filter, hits, offset) > 0)
                    continue;

                recoveryTarget = candidate;
                return true;
            }
        }
        return false;
    }

    private bool TryChooseForwardTarget(Vector2 waypoint)
    {
        Vector2 toward = waypoint - body.position;
        if (toward.sqrMagnitude < 0.001f || routeBounds == null)
            return false;

        // Keep the heading from the moment the obstacle stopped the patrol.
        // The vector from the sidestep back to the waypoint would cut across
        // the blocker, and waypoint array order need not match entry travel.
        Vector2 direction = recoveryHeading.sqrMagnitude > 0.001f
            ? recoveryHeading : toward.normalized;
        Bounds route = routeBounds.bounds;
        Collider2D solid = GetComponent<Collider2D>();
        Vector3 extent = solid != null
            ? solid.bounds.extents : Vector3.zero;
        Vector2 candidate = body.position + direction * 2.5f;
        candidate.x = Mathf.Clamp(candidate.x,
            route.min.x + extent.x, route.max.x - extent.x);
        candidate.y = Mathf.Clamp(candidate.y,
            route.min.y + extent.y, route.max.y - extent.y);
        float distance = Vector2.Distance(body.position, candidate);
        if (distance < 0.3f)
            return false;

        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = false;
        RaycastHit2D[] hits = new RaycastHit2D[4];
        if (body.Cast((candidate - body.position).normalized,
            filter, hits, distance) > 0)
            return false;

        recoveryTarget = candidate;
        return true;
    }

    private bool FitsInsideRoute(Vector2 center)
    {
        if (routeBounds == null) return false;
        Bounds route = routeBounds.bounds;
        Collider2D solid = GetComponent<Collider2D>();
        Vector3 extent = solid != null
            ? solid.bounds.extents : Vector3.zero;
        return center.x - extent.x >= route.min.x &&
            center.x + extent.x <= route.max.x &&
            center.y - extent.y >= route.min.y &&
            center.y + extent.y <= route.max.y;
    }
}
