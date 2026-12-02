using UnityEngine;

public enum ReactionSetupApparatusKind { Bath, Vessel, IceBath }
public enum ReactionSetupApparatusDockResult { TooFar, Installed, BathMissing, CoolingIsLater, Unavailable }

// Each apparatus piece is the solid object the player pushes into the rig.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PushableObject))]
public sealed class ReactionSetupPushApparatus2D : MonoBehaviour
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private ReactionSetupApparatusKind kind;
    [SerializeField] private Transform snapTarget;
    [SerializeField] private Collider2D movementBounds;
    [SerializeField] private Vector2 authoredPosition;
    [SerializeField] private float captureRadius = 0.65f;
    private Rigidbody2D body;
    private BoxCollider2D solid;
    private PushableObject pushable;
    private Renderer[] art;
    private bool warnedNearTarget;

    public ReactionSetupController Owner => controller;
    public ReactionSetupApparatusKind Kind => kind;
    public Vector2 AuthoredPosition => authoredPosition;
    public bool IsInstalled => controller != null && kind != ReactionSetupApparatusKind.IceBath &&
        (kind == ReactionSetupApparatusKind.Bath
            ? controller.Configuration.bathPlaced : controller.Configuration.vesselPrepared);
    public bool IsMovable => controller != null && controller.Stage == ReactionSetupStage.AwaitSetup &&
        !controller.IsHeating && !IsInstalled;

    public void Configure(ReactionSetupController owner, ReactionSetupApparatusKind apparatusKind,
        Transform target, Collider2D bounds, float radius)
    {
        Unsubscribe(); Initialize();
        controller = owner; kind = apparatusKind; snapTarget = target;
        movementBounds = bounds; captureRadius = Mathf.Max(0.05f, radius);
        authoredPosition = transform.position;
        pushable.ConfigureBounds(bounds);
        IgnoreSupportCollision();
        Subscribe(); Refresh();
    }

    private void Awake() { Initialize(); IgnoreSupportCollision(); Subscribe(); }
    private void OnEnable() { Initialize(); IgnoreSupportCollision(); Subscribe(); Refresh(); }
    private void OnDestroy() { Unsubscribe(); }
    private void Initialize()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (solid == null) solid = GetComponent<BoxCollider2D>();
        if (pushable == null) pushable = GetComponent<PushableObject>();
        if (art == null) art = GetComponentsInChildren<Renderer>(true);
        gameObject.layer = 3;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.useFullKinematicContacts = true;
        solid.isTrigger = false;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
    }
    private void Subscribe()
    {
        if (controller == null) return;
        controller.AttemptReset -= ResetToAuthoredPosition;
        controller.AttemptReset += ResetToAuthoredPosition;
        controller.ConfigurationChanged -= Refresh;
        controller.ConfigurationChanged += Refresh;
        controller.HeatingChanged -= OnHeatingChanged;
        controller.HeatingChanged += OnHeatingChanged;
        controller.StationCompleted -= Refresh;
        controller.StationCompleted += Refresh;
    }
    private void Unsubscribe()
    {
        if (controller == null) return;
        controller.AttemptReset -= ResetToAuthoredPosition;
        controller.ConfigurationChanged -= Refresh;
        controller.HeatingChanged -= OnHeatingChanged;
        controller.StationCompleted -= Refresh;
    }
    private void OnHeatingChanged(bool _) => Refresh();

    private void IgnoreSupportCollision()
    {
        if (solid == null || snapTarget == null) return;
        Collider2D support = snapTarget.GetComponent<Collider2D>();
        if (support != null && solid.enabled)
            Physics2D.IgnoreCollision(solid, support, true);
    }

    private void FixedUpdate()
    {
        Initialize();
        bool free = IsMovable && (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen);
        pushable.enabled = free;
        body.constraints = free ? RigidbodyConstraints2D.FreezeRotation : RigidbodyConstraints2D.FreezeAll;
        if (!free)
        {
            pushable.SetPushInput(Vector2.zero);
            body.linearVelocity = Vector2.zero;
            return;
        }
        if (pushable.IsBeingPushed) return;
        if (snapTarget == null) return;
        if (Vector2.Distance(body.position, snapTarget.position) > captureRadius + 0.3f)
            warnedNearTarget = false;
        ReactionSetupApparatusDockResult result = AttemptDock();
        if ((result == ReactionSetupApparatusDockResult.BathMissing ||
             result == ReactionSetupApparatusDockResult.CoolingIsLater) && !warnedNearTarget)
        {
            warnedNearTarget = true;
            DialogueBoxUI.Instance?.ShowPlayerMonologue(FeedbackFor(result));
        }
    }

    public ReactionSetupApparatusDockResult AttemptDock()
    {
        Initialize();
        if (!IsMovable || snapTarget == null)
            return ReactionSetupApparatusDockResult.Unavailable;
        if (pushable.IsBeingPushed || Vector2.Distance(body.position, snapTarget.position) > captureRadius)
            return ReactionSetupApparatusDockResult.TooFar;
        if (kind == ReactionSetupApparatusKind.IceBath)
            return ReactionSetupApparatusDockResult.CoolingIsLater;
        if (kind == ReactionSetupApparatusKind.Vessel && !controller.Configuration.bathPlaced)
            return ReactionSetupApparatusDockResult.BathMissing;
        if (kind == ReactionSetupApparatusKind.Bath) controller.SetBathPlaced(true);
        else controller.SetVesselPrepared(true);
        if (!IsInstalled) return ReactionSetupApparatusDockResult.Unavailable;
        pushable.SetPushInput(Vector2.zero);
        body.linearVelocity = Vector2.zero;
        body.position = snapTarget.position;
        transform.position = snapTarget.position;
        Physics2D.SyncTransforms();
        Refresh();
        return ReactionSetupApparatusDockResult.Installed;
    }

    public static string FeedbackFor(ReactionSetupApparatusDockResult result) => result switch
    {
        ReactionSetupApparatusDockResult.BathMissing =>
            "The inner reaction vessel needs the outer warm-water bath in place first.",
        ReactionSetupApparatusDockResult.CoolingIsLater =>
            "This is an ice bath. Cooling helps later, after the warm reaction; this station needs controlled warming first.",
        _ => ""
    };

    public void Refresh()
    {
        if (body == null) Initialize();
        bool installed = IsInstalled;
        if (solid != null) solid.enabled = !installed;
        if (!installed) IgnoreSupportCollision();
        if (art != null)
            foreach (Renderer renderer in art)
                if (renderer != null) renderer.enabled = !installed;
        if (pushable != null) pushable.enabled = IsMovable;
    }
    public void ResetToAuthoredPosition()
    {
        Initialize();
        pushable.SetPushInput(Vector2.zero);
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.position = authoredPosition;
        transform.position = authoredPosition;
        warnedNearTarget = false;
        Refresh();
        Physics2D.SyncTransforms();
    }
}
