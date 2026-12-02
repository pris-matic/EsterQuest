using UnityEngine;

public class PushableObject : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("How fast the object moves when pushed.")]
    [SerializeField] private float pushSpeed = 3f;

    [Tooltip("If true, restrict movement to a single axis (X or Y).")]
    [SerializeField] private bool lockToAxis = false;

    [Tooltip("Choose which axis to lock to if lockToAxis is true.")]
    [SerializeField] private AxisLock axisLock = AxisLock.None;

    [Header("Boundaries")]
    [Tooltip("Optional collider that defines the allowed movement area.")]
    [SerializeField] private Collider2D movementBounds;

    private Rigidbody2D rb;
    private Vector2 previousBodyPosition;
    private Vector2 pushInput;
    public bool IsBeingPushed => pushInput != Vector2.zero;

    private enum AxisLock
    {
        None,
        XOnly,
        YOnly
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) previousBodyPosition = rb.position;
        if (rb == null)
        {
            Debug.LogError($"PushableObject on {gameObject.name} requires a Rigidbody2D component.");
        }
    }

    private void StopMoving()
    {
        if (rb == null)
        {
            return;
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    private void FixedUpdate()
    {
        if (rb != null)
        {
            if (pushInput != Vector2.zero &&
                Vector2.Distance(rb.position, previousBodyPosition) > 0.002f)
                GameAudioController.PlayCue(GameAudioController.Cue.SoftObjectPush);
            previousBodyPosition = rb.position;
        }
        if (pushInput == Vector2.zero)
        {
            StopMoving();
            return;
        }

        StopMoving();

        Vector2 move = pushInput;

        if (lockToAxis)
        {
            move = axisLock switch
            {
                AxisLock.XOnly => new Vector2(move.x, 0f),
                AxisLock.YOnly => new Vector2(0f, move.y),
                _ => move
            };
        }

        Vector2 desiredPosition =
            rb.position + move * pushSpeed * Time.fixedDeltaTime;

        if (movementBounds != null)
        {
            desiredPosition = ClampToBounds(desiredPosition);
        }

        rb.MovePosition(desiredPosition);
    }

    public void SetPushInput(Vector2 input)
    {
        pushInput = input;

        if (pushInput == Vector2.zero && rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        StopMoving();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        StopMoving();
    }

    public void ConfigureBounds(Collider2D bounds)
    {
        movementBounds = bounds;
    }

    public void RestrictToHorizontalRail()
    {
        lockToAxis = true;
        axisLock = AxisLock.XOnly;
    }

    private Vector2 ClampToBounds(Vector2 position)
    {
        if (movementBounds == null) return position;

        Bounds b = movementBounds.bounds;
        float minX = b.min.x;
        float maxX = b.max.x;
        float minY = b.min.y;
        float maxY = b.max.y;

        // Assume object has a Collider2D for its own size
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Bounds objBounds = col.bounds;
            float halfW = objBounds.extents.x;
            float halfH = objBounds.extents.y;

            position.x = Mathf.Clamp(position.x, minX + halfW, maxX - halfW);
            position.y = Mathf.Clamp(position.y, minY + halfH, maxY - halfH);
        }
        else
        {
            position.x = Mathf.Clamp(position.x, minX, maxX);
            position.y = Mathf.Clamp(position.y, minY, maxY);
        }

        return position;
    }
}
