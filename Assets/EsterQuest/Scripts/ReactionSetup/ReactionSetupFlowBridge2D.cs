using UnityEngine;

// The player pushes this attached channel; it is never an inventory object.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PushableObject))]
public sealed class ReactionSetupFlowBridge2D : MonoBehaviour
{
    [SerializeField] private string bridgeId;
    [SerializeField] private Transform inlet;
    [SerializeField] private Transform outlet;
    [SerializeField] private Collider2D railBounds;
    [SerializeField] private Vector3 authoredPosition;

    private Rigidbody2D body;
    private PushableObject pushable;
    [SerializeField] private ReactionSetupController controller;
    private bool manuallyLocked;
    private bool effectiveLock;

    public string BridgeId => bridgeId;
    public bool IsLocked => effectiveLock;
    public Vector3 AuthoredPosition => authoredPosition;
    public Collider2D RailBounds => railBounds;

    public void Configure(string id, Transform inletPort, Transform outletPort,
        Collider2D bounds, ReactionSetupController owner)
    {
        bridgeId = id;
        inlet = inletPort;
        outlet = outletPort;
        railBounds = bounds;
        authoredPosition = transform.position;
        controller = owner;
        CacheComponents();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.useFullKinematicContacts = true;
        GetComponent<BoxCollider2D>().isTrigger = false;
        pushable.ConfigureBounds(bounds);
        pushable.RestrictToHorizontalRail();
        ApplyLock();
    }

    private void Awake()
    {
        CacheComponents();
        if (body != null)
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
        }
    }

    private void FixedUpdate()
    {
        ApplyLock();
        if (body != null && !effectiveLock)
        {
            // Only PushController/PushableObject may intentionally move it.
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }

    public ReactionSetupFlowPort[] ReadPorts()
    {
        if (inlet == null || outlet == null)
            return System.Array.Empty<ReactionSetupFlowPort>();

        return new[]
        {
            new ReactionSetupFlowPort(bridgeId + "_in", bridgeId,
                ReactionSetupPortRole.Channel, inlet.position,
                inlet.right, false),
            new ReactionSetupFlowPort(bridgeId + "_out", bridgeId,
                ReactionSetupPortRole.Channel, outlet.position,
                outlet.right, true)
        };
    }

    public ReactionSetupFlowLink InternalLink =>
        new ReactionSetupFlowLink(bridgeId + "_in", bridgeId + "_out");

    public void SetLocked(bool locked)
    {
        manuallyLocked = locked;
        ApplyLock();
    }

    public void ResetToAuthoredPosition()
    {
        CacheComponents();
        pushable?.SetPushInput(Vector2.zero);
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = authoredPosition;
        }
        transform.position = authoredPosition;
        Physics2D.SyncTransforms();
        ApplyLock();
    }

    private void CacheComponents()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (pushable == null) pushable = GetComponent<PushableObject>();
    }

    private void ApplyLock()
    {
        CacheComponents();
        bool locked = manuallyLocked ||
            (controller != null && controller.IsHeating) ||
            (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen);
        if (locked == effectiveLock && pushable != null &&
            pushable.enabled == !locked)
            return;

        effectiveLock = locked;
        if (pushable != null)
        {
            pushable.SetPushInput(Vector2.zero);
            pushable.enabled = !locked;
        }
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.constraints = locked
                ? RigidbodyConstraints2D.FreezeAll
                : RigidbodyConstraints2D.FreezeRotation;
        }
    }
}
