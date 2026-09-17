using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FellowLabmateFollower2D : MonoBehaviour
{
    [Header("Following")]
    [SerializeField] private Transform player;
    [SerializeField] private float followDistance = 2.2f;
    [SerializeField] private float moveSpeed = 3.6f;
    [SerializeField] private float stopTolerance = 0.08f;

    [Header("Breadcrumbs")]
    [SerializeField] private float recordSpacing = 0.25f;
    [SerializeField] private int maximumRecordedPositions = 100;

    [Header("Collision")]
    [SerializeField] private float collisionSkin = 0.03f;

    private readonly List<Vector2> playerTrail = new List<Vector2>();
    private readonly RaycastHit2D[] castResults = new RaycastHit2D[8];

    private Rigidbody2D body;
    private NpcInkInteractable selfNpc;
    private bool following;
    private int trailTraversalIndex = -1;

    public int RecordedPositionCount => playerTrail.Count;
    public bool IsFollowing => following;
    public Transform Player => player;
    public bool IsPausedForOwnDialogue => ShouldPauseForDialogue(
        InkDialogueController.Instance != null &&
            InkDialogueController.Instance.IsDialogueActive,
        InkDialogueController.Instance != null
            ? InkDialogueController.Instance.ActiveNpc
            : null,
        selfNpc);

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        selfNpc = GetComponent<NpcInkInteractable>();
    }

    private void LateUpdate()
    {
        if (player != null)
        {
            RecordPlayerPosition(player.position);
        }
    }

    private void FixedUpdate()
    {
        if (!following || player == null || body == null ||
            IsPausedForOwnDialogue)
        {
            return;
        }

        MoveAlongTrail(followDistance);
    }

    public void Configure(
        Transform playerTransform,
        float distanceBehind,
        float speed)
    {
        player = playerTransform;
        followDistance = Mathf.Max(0.1f, distanceBehind);
        moveSpeed = Mathf.Max(0.1f, speed);
        ClearHistory();
    }

    public void ConfigureTrail(float spacing, int maximumPositions)
    {
        recordSpacing = Mathf.Max(0.01f, spacing);
        maximumRecordedPositions = Mathf.Max(2, maximumPositions);
        TrimTrail();
    }

    public void SetFollowing(bool shouldFollow)
    {
        if (shouldFollow && !following)
        {
            ResetTraversalProgress();
        }

        following = shouldFollow;

        if (following && playerTrail.Count == 0 && player != null)
        {
            playerTrail.Add(player.position);
        }
    }

    public void ClearHistory()
    {
        playerTrail.Clear();
        ResetTraversalProgress();

        if (player != null)
        {
            playerTrail.Add(player.position);
        }
    }

    public void RecordPlayerPosition(Vector2 position)
    {
        if (playerTrail.Count > 0 &&
            Vector2.Distance(playerTrail[playerTrail.Count - 1], position) <
                recordSpacing)
        {
            return;
        }

        playerTrail.Add(position);
        TrimTrail();
    }

    public bool MoveToward(Vector2 targetPosition)
    {
        return MoveToward(targetPosition, moveSpeed);
    }

    public bool MoveToward(Vector2 targetPosition, float speed)
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        Vector2 offset = targetPosition - body.position;
        float distance = offset.magnitude;

        if (distance <= stopTolerance)
        {
            return true;
        }

        float requestedDistance = Mathf.Min(
            Mathf.Max(0.1f, speed) * Time.fixedDeltaTime,
            distance);
        Vector2 direction = offset / distance;
        float safeDistance = GetSafeMoveDistance(direction, requestedDistance);

        if (safeDistance > 0f)
        {
            body.MovePosition(body.position + direction * safeDistance);
        }

        return distance - safeDistance <= stopTolerance;
    }

    public bool MoveAlongTrail(float distanceBehind)
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        if (playerTrail.Count == 0)
        {
            return false;
        }

        Vector2 target = SelectNextTraversalTarget(
            playerTrail,
            body.position,
            distanceBehind,
            stopTolerance,
            ref trailTraversalIndex);
        return MoveToward(target);
    }

    public void ResetTraversalProgress()
    {
        trailTraversalIndex = -1;
    }

    public void TeleportTo(Vector2 worldPosition)
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        body.position = worldPosition;
        transform.position = worldPosition;
    }

    public static Vector2 SelectTrailTarget(
        IReadOnlyList<Vector2> trail,
        float distanceBehind)
    {
        if (trail == null || trail.Count == 0)
        {
            return Vector2.zero;
        }

        float remaining = Mathf.Max(0f, distanceBehind);
        Vector2 newerPoint = trail[trail.Count - 1];

        for (int index = trail.Count - 2; index >= 0; index--)
        {
            Vector2 olderPoint = trail[index];
            float segmentLength = Vector2.Distance(newerPoint, olderPoint);

            if (segmentLength >= remaining && segmentLength > 0f)
            {
                return Vector2.Lerp(
                    newerPoint,
                    olderPoint,
                    remaining / segmentLength);
            }

            remaining -= segmentLength;
            newerPoint = olderPoint;
        }

        return trail[0];
    }

    public static Vector2 SelectNextTraversalTarget(
        IReadOnlyList<Vector2> trail,
        Vector2 companionPosition,
        float distanceBehind,
        float waypointTolerance)
    {
        int traversalIndex = -1;
        return SelectNextTraversalTarget(
            trail,
            companionPosition,
            distanceBehind,
            waypointTolerance,
            ref traversalIndex);
    }

    public static Vector2 SelectNextTraversalTarget(
        IReadOnlyList<Vector2> trail,
        Vector2 companionPosition,
        float distanceBehind,
        float waypointTolerance,
        ref int traversalIndex)
    {
        if (trail == null || trail.Count == 0)
        {
            traversalIndex = -1;
            return companionPosition;
        }

        if (trail.Count == 1)
        {
            traversalIndex = 0;
            return trail[0];
        }

        float remaining = Mathf.Max(0f, distanceBehind);
        Vector2 newerPoint = trail[trail.Count - 1];
        Vector2 standOffTarget = trail[0];
        int lastFullWaypointIndex = 0;

        for (int index = trail.Count - 2; index >= 0; index--)
        {
            Vector2 olderPoint = trail[index];
            float segmentLength = Vector2.Distance(newerPoint, olderPoint);

            if (segmentLength >= remaining && segmentLength > 0f)
            {
                standOffTarget = Vector2.Lerp(
                    newerPoint,
                    olderPoint,
                    remaining / segmentLength);
                lastFullWaypointIndex = index;
                break;
            }

            remaining -= segmentLength;
            newerPoint = olderPoint;
        }

        if (traversalIndex < 0)
        {
            float closestDistance = float.MaxValue;

            for (int index = 0;
                index <= lastFullWaypointIndex;
                index++)
            {
                float distance = Vector2.Distance(
                    companionPosition,
                    trail[index]);

                // Prefer the later occurrence when the player retraced an
                // identical position before following began.
                if (distance <= closestDistance)
                {
                    closestDistance = distance;
                    traversalIndex = index;
                }
            }
        }

        traversalIndex = Mathf.Clamp(
            traversalIndex,
            0,
            lastFullWaypointIndex + 1);

        if (traversalIndex > lastFullWaypointIndex)
        {
            return standOffTarget;
        }

        bool reachedCurrentWaypoint = Vector2.Distance(
                companionPosition,
                trail[traversalIndex]) <=
            Mathf.Max(0f, waypointTolerance);

        if (reachedCurrentWaypoint &&
            traversalIndex < lastFullWaypointIndex)
        {
            traversalIndex++;
            return trail[traversalIndex];
        }

        if (reachedCurrentWaypoint)
        {
            traversalIndex = lastFullWaypointIndex + 1;
            return standOffTarget;
        }

        return trail[traversalIndex];
    }

    public static bool ShouldPauseForDialogue(
        bool dialogueActive,
        NpcInkInteractable activeNpc,
        NpcInkInteractable self)
    {
        return dialogueActive && self != null && activeNpc == self;
    }

    private float GetSafeMoveDistance(
        Vector2 direction,
        float requestedDistance)
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = false;

        int hitCount = body.Cast(
            direction,
            filter,
            castResults,
            requestedDistance + collisionSkin);
        float safeDistance = requestedDistance;

        for (int index = 0; index < hitCount; index++)
        {
            RaycastHit2D hit = castResults[index];
            if (hit.collider == null)
            {
                continue;
            }

            safeDistance = Mathf.Min(
                safeDistance,
                Mathf.Max(0f, hit.distance - collisionSkin));
        }

        return safeDistance;
    }

    private void TrimTrail()
    {
        int overflow = playerTrail.Count - maximumRecordedPositions;
        if (overflow > 0)
        {
            playerTrail.RemoveRange(0, overflow);

            if (trailTraversalIndex >= 0)
            {
                trailTraversalIndex = trailTraversalIndex < overflow
                    ? -1
                    : trailTraversalIndex - overflow;
            }
        }
    }
}
