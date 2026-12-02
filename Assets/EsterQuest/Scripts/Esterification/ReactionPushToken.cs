using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D),
    typeof(PushableObject))]
public sealed class ReactionPushToken : MonoBehaviour
{
    [SerializeField] private string componentId;
    [SerializeField] private Vector3 homePosition;
    [SerializeField] private bool locked;

    private Rigidbody2D body;
    private PushableObject pushable;

    public string ComponentId => componentId;
    public Vector3 HomePosition => homePosition;
    public bool IsLocked => locked;
    internal event System.Action<ReactionPushToken> Unavailable;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        pushable = GetComponent<PushableObject>();
    }

    private void OnDisable() => Unavailable?.Invoke(this);

    public void Configure(string id, Collider2D movementBounds)
    {
        componentId = id?.Trim() ?? string.Empty;
        homePosition = transform.position;
        if (pushable == null)
        {
            pushable = GetComponent<PushableObject>();
        }

        pushable.ConfigureBounds(movementBounds);
        SetLocked(false);
    }

    public void SetLocked(bool shouldLock)
    {
        locked = shouldLock;
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        if (pushable == null)
        {
            pushable = GetComponent<PushableObject>();
        }

        pushable.SetPushInput(Vector2.zero);
        pushable.enabled = !shouldLock;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.constraints = shouldLock
            ? RigidbodyConstraints2D.FreezeAll
            : RigidbodyConstraints2D.FreezeRotation;
    }

    public void ResetToHome()
    {
        SetLocked(false);
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.position = homePosition;
        transform.position = homePosition;
    }
}
