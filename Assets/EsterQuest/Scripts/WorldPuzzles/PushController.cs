using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PushController : MonoBehaviour
{
    [Header("Push Detection")]
    [Tooltip("How far in front of the player to check for a pushable object.")]
    [SerializeField] private float pushDistance = 0.8f;

    [Tooltip("Layer used by movable puzzle objects.")]
    [SerializeField] private LayerMask pushableLayer;

    private PlayerController playerController;
    private Collider2D playerCollider;
    private PushableObject currentPushable;
    private readonly RaycastHit2D[] pushHits = new RaycastHit2D[16];

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerCollider = GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        if (playerController == null || !playerController.isActiveAndEnabled ||
            (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen))
        {
            StopCurrentPush();
            return;
        }

        Vector2 moveInput = playerController.MovementInput;

        // The player must be actively moving to push anything.
        if (moveInput == Vector2.zero)
        {
            StopCurrentPush();
            return;
        }

        Vector2 facingDirection = playerController.FacingDirection;

        if (facingDirection == Vector2.zero)
        {
            facingDirection = moveInput.normalized;
        }

        var filter = new ContactFilter2D();
        filter.SetLayerMask(pushableLayer);
        filter.useTriggers = false;
        int hitCount = Physics2D.Raycast(transform.position,
            facingDirection, filter, pushHits, pushDistance);
        PushableObject detectedPushable = null;
        Collider2D pushCollider = null;
        float nearestDistance = float.PositiveInfinity;
        for (int index = 0; index < hitCount; index++)
        {
            Collider2D candidateCollider = pushHits[index].collider;
            if (candidateCollider == null ||
                candidateCollider.transform.IsChildOf(transform))
                continue;

            PushableObject candidate =
                candidateCollider.GetComponentInParent<PushableObject>();
            if (candidate == null || pushHits[index].distance >= nearestDistance)
                continue;

            detectedPushable = candidate;
            pushCollider = candidateCollider;
            nearestDistance = pushHits[index].distance;
        }

        // No valid pushable object is directly in front of the player.
        if (detectedPushable == null)
        {
            StopCurrentPush();
            return;
        }

        if (playerCollider == null)
        {
            StopCurrentPush();
            return;
        }

        ColliderDistance2D contact = playerCollider.Distance(pushCollider);
        if (!contact.isOverlapped && contact.distance > 0.03f)
        {
            StopCurrentPush();
            return;
        }

        Vector2 directionToObject =
            ((Vector2)detectedPushable.transform.position - (Vector2)transform.position).normalized;

        float movingTowardObject =
            Vector2.Dot(moveInput.normalized, directionToObject);

        // The player must be walking toward the object, not merely facing it.
        if (movingTowardObject <= 0.5f)
        {
            StopCurrentPush();
            return;
        }

        // If the player was pushing another object, stop that one first.
        if (currentPushable != null && currentPushable != detectedPushable)
        {
            currentPushable.SetPushInput(Vector2.zero);
        }

        currentPushable = detectedPushable;
        currentPushable.SetPushInput(moveInput.normalized);
    }

    private void StopCurrentPush()
    {
        if (currentPushable == null)
        {
            return;
        }

        currentPushable.SetPushInput(Vector2.zero);
        currentPushable = null;
    }

    public void StopPushing()
    {
        StopCurrentPush();
    }

    private void OnDisable()
    {
        StopCurrentPush();
    }
}
