using UnityEngine;

// Run before PushableObject so a new heat/dialogue lock stops the same physics step.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PushableObject))]
public sealed class ReactionSetupHeaterCarriage2D : MonoBehaviour
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private Collider2D railBounds;
    [SerializeField] private Vector2 parkedPosition;
    [SerializeField] private Vector2 dockPosition;
    [SerializeField] private float stopCaptureRadius = 0.55f;
    private Rigidbody2D body;
    private PushableObject pushable;
    public bool IsDocked { get; private set; }
    public bool IsLocked => controller != null && (controller.WarmStage == ModeledWarmStage.Cooling ||
            controller.Stage == ReactionSetupStage.Complete || controller.AwaitingOutcomeInspection)
        || DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen;
    public Vector2 ParkedPosition => parkedPosition;
    public Vector2 DockPosition => dockPosition;
    public Collider2D RailBounds => railBounds;

    public void Configure(ReactionSetupController owner, Collider2D bounds, Vector2 parked, Vector2 dock)
    {
        if (controller != null) controller.AttemptReset -= ResetToAuthoredPosition;
        controller = owner; railBounds = bounds; parkedPosition = parked; dockPosition = dock;
        Initialize(); Subscribe(); ResetToAuthoredPosition();
    }
    private void Awake() { Initialize(); Subscribe(); }
    private void OnDestroy() { if (controller != null) controller.AttemptReset -= ResetToAuthoredPosition; }
    private void Subscribe() {
        if (controller == null) return;
        controller.AttemptReset -= ResetToAuthoredPosition;
        controller.AttemptReset += ResetToAuthoredPosition;
    }
    private void Initialize()
    {
        body = GetComponent<Rigidbody2D>(); pushable = GetComponent<PushableObject>();
        gameObject.layer = 3; body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0; body.useFullKinematicContacts = true;
        GetComponent<BoxCollider2D>().isTrigger = false;
        pushable.ConfigureBounds(railBounds); pushable.RestrictToHorizontalRail();
    }
    private void FixedUpdate()
    {
        if (body == null) Initialize();
        if (controller != null && controller.Stage == ReactionSetupStage.Complete)
        {
            pushable.enabled = false;
            pushable.SetPushInput(Vector2.zero);
            body.linearVelocity = Vector2.zero;
            // Re-entering a saved, already-complete bay uses its authored dock.
            // A newly completed PARKED run keeps the player's physical stop visible.
            if (controller.LatestOutcome == null)
            {
                body.position = dockPosition;
                transform.position = dockPosition;
            }
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            IsDocked = true;
            return;
        }
        bool locked = IsLocked;
        pushable.enabled = !locked;
        body.constraints = locked ? RigidbodyConstraints2D.FreezeAll : RigidbodyConstraints2D.FreezeRotation;
        if (locked) { pushable.SetPushInput(Vector2.zero); body.linearVelocity = Vector2.zero; return; }
        if (controller != null && controller.IsHeating &&
            Vector2.Distance(body.position, parkedPosition) <= stopCaptureRadius)
        {
            body.position = parkedPosition;
            transform.position = parkedPosition;
            pushable.SetPushInput(Vector2.zero);
            body.linearVelocity = Vector2.zero;
            IsDocked = false;
            controller.SetHeaterDocked(false);
            controller.TryStopWarm(ModeledWarmStopMethod.HeaterRemoved, out _, out _);
            return;
        }
        bool docked = !pushable.IsBeingPushed && Vector2.Distance(body.position, dockPosition) <= stopCaptureRadius;
        if (docked) { body.position = dockPosition; transform.position = dockPosition; }
        IsDocked = docked;
        controller?.SetHeaterDocked(docked);
    }
    public void ResetToAuthoredPosition()
    {
        if (body == null) Initialize();
        pushable.SetPushInput(Vector2.zero); body.linearVelocity = Vector2.zero; body.angularVelocity = 0;
        body.position = parkedPosition; transform.position = parkedPosition; IsDocked = false;
        controller?.SetHeaterDocked(false); Physics2D.SyncTransforms();
    }
}
