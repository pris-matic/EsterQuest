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
    private PushableObject currentPushable;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }

    private void FixedUpdate()
    {
        if (playerController == null)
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

        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            facingDirection,
            pushDistance,
            pushableLayer
        );

        PushableObject detectedPushable = null;

        if (hit.collider != null)
        {
            detectedPushable = hit.collider.GetComponentInParent<PushableObject>();
        }

        // No valid pushable object is directly in front of the player.
        if (detectedPushable == null)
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

    private void OnDisable()
    {
        StopCurrentPush();
    }
}