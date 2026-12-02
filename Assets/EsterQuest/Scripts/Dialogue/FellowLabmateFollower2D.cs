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
    private FellowLabmateAStarNavigator2D navigator;
    private InkDialogueController subscribedDialogue;
    private bool following;
    private bool positionedForFinalMentorDialogue;
    private int trailTraversalIndex = -1;

    public int RecordedPositionCount => playerTrail.Count;
    public bool IsFollowing => following;
    public Transform Player => player;
    public bool IsPausedForOwnDialogue
    {
        get
        {
            InkDialogueController dialogue = InkDialogueController.Instance;
            ProgressionState state = LevelProgressionManager.Instance != null
                ? LevelProgressionManager.Instance.State : null;
            bool active = dialogue != null && dialogue.IsDialogueActive;
            NpcInkInteractable activeNpc = dialogue != null
                ? dialogue.ActiveNpc : null;
            return ShouldPauseForDialogue(active, activeNpc, selfNpc) ||
                ShouldPauseForFinalMentorDialogue(active,
                    state != null ? state.currentRoomId : null,
                    state != null ? state.currentLevelId : null,
                    activeNpc);
        }
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        selfNpc = GetComponent<NpcInkInteractable>();
        navigator = GetComponent<FellowLabmateAStarNavigator2D>();
    }

    private void LateUpdate()
    {
        BindDialogue();
        if (player != null)
        {
            RecordPlayerPosition(player.position);
        }
    }

    private void OnEnable()
    {
        BindDialogue();
    }

    private void OnDisable()
    {
        if (subscribedDialogue != null)
        {
            subscribedDialogue.DialogueStarted -= HandleDialogueStarted;
            subscribedDialogue = null;
        }
    }

    private void BindDialogue()
    {
        InkDialogueController current = InkDialogueController.Instance;
        if (subscribedDialogue == current)
        {
            return;
        }

        if (subscribedDialogue != null)
        {
            subscribedDialogue.DialogueStarted -= HandleDialogueStarted;
        }

        subscribedDialogue = current;
        if (subscribedDialogue != null)
        {
            subscribedDialogue.DialogueStarted += HandleDialogueStarted;
        }
    }

    private void HandleDialogueStarted()
    {
        if (IsPausedForOwnDialogue)
        {
            navigator?.SetMovementEnabled(false);
        }

        if (IsFinalMentorDialogueActive() &&
            !positionedForFinalMentorDialogue)
        {
            TryStandBesidePlayer();
            positionedForFinalMentorDialogue = true;
        }
    }

    private void FixedUpdate()
    {
        if (IsFinalMentorDialogueActive())
        {
            navigator?.SetMovementEnabled(false);
            if (!positionedForFinalMentorDialogue)
            {
                TryStandBesidePlayer();
                positionedForFinalMentorDialogue = true;
            }
            return;
        }

        positionedForFinalMentorDialogue = false;
        if (!following || player == null)
        {
            return;
        }

        if (navigator == null)
        {
            navigator = GetComponent<FellowLabmateAStarNavigator2D>();
        }

        if (navigator != null)
        {
            if (IsPausedForOwnDialogue)
            {
                navigator.SetMovementEnabled(false);
                return;
            }
            navigator.SetMovementEnabled(true);
            navigator.SetDestination(SelectCurrentTrailTarget());
        }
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

    public Vector2 SelectCurrentTrailTarget()
    {
        return SelectTrailTarget(playerTrail, followDistance);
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
        navigator?.SyncToBody();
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

    public static bool ShouldPauseForFinalMentorDialogue(
        bool dialogueActive,
        string roomId,
        string levelId,
        NpcInkInteractable activeNpc)
    {
        if (!dialogueActive || activeNpc == null) return false;
        return (roomId == "room3" && levelId == "room3_level3" &&
                activeNpc.name == "Mentor_Esterification_Final") ||
            (roomId == "room4" && levelId == "room4_level2" &&
                activeNpc.name == "Mentor_ReactionSetup_Final") ||
            (roomId == "room5" && levelId == "room5_level2" &&
                activeNpc.name == "Mentor_Purification_Final");
    }

    private bool IsFinalMentorDialogueActive()
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        ProgressionState state = LevelProgressionManager.Instance != null
            ? LevelProgressionManager.Instance.State : null;
        return ShouldPauseForFinalMentorDialogue(
            dialogue != null && dialogue.IsDialogueActive,
            state != null ? state.currentRoomId : null,
            state != null ? state.currentLevelId : null,
            dialogue != null ? dialogue.ActiveNpc : null);
    }

    private bool TryStandBesidePlayer()
    {
        if (player == null || body == null)
        {
            return false;
        }

        Collider2D solid = GetComponent<Collider2D>();
        Collider2D playerSolid = player.GetComponent<Collider2D>();
        if (solid == null || playerSolid == null)
        {
            return false;
        }

        Physics2D.SyncTransforms();
        if (Vector2.Distance(body.position, player.position) <= 1.7f &&
            !solid.Distance(playerSolid).isOverlapped)
        {
            return true;
        }

        float spacing = Mathf.Max(
            solid.bounds.extents.x + playerSolid.bounds.extents.x,
            solid.bounds.extents.y + playerSolid.bounds.extents.y) + 0.15f;
        Vector2[] offsets = {
            Vector2.left, Vector2.right, Vector2.down, Vector2.up,
            new Vector2(-1f, -1f), new Vector2(-1f, 1f),
            new Vector2(1f, -1f), new Vector2(1f, 1f)
        };
        Vector2 best = body.position;
        float bestDistance = float.PositiveInfinity;
        foreach (Vector2 offset in offsets)
        {
            Vector2 candidate = (Vector2)player.position + offset * spacing;
            bool occupied = false;
            foreach (Collider2D overlap in Physics2D.OverlapBoxAll(
                candidate,
                (Vector2)solid.bounds.size +
                    Vector2.one * (collisionSkin * 2f),
                0f))
            {
                if (overlap != null && !overlap.isTrigger &&
                    !overlap.transform.IsChildOf(transform))
                {
                    occupied = true;
                    break;
                }
            }

            float distance = Vector2.Distance(body.position, candidate);
            if (!occupied && distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        if (float.IsPositiveInfinity(bestDistance))
        {
            return false;
        }

        TeleportTo(best);
        return true;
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
