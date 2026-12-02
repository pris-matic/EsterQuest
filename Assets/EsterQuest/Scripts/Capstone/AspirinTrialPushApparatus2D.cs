using UnityEngine;

public enum AspirinTrialApparatusKind { Bath, Vessel }
public enum AspirinTrialApparatusDockResult { TooFar, Installed, BathMissing, Unavailable }

// Room 6 uses the same physical bath -> vessel setup taught in Room 4.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PushableObject))]
public sealed class AspirinTrialPushApparatus2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialApparatusKind kind;
    [SerializeField] private Transform target;
    [SerializeField] private Collider2D movementBounds;
    [SerializeField] private SpriteRenderer mountedArt;
    [SerializeField] private Vector2 home;
    [SerializeField] private bool homeCaptured;
    [SerializeField] private float captureRadius = 0.7f;
    private Rigidbody2D body;
    private BoxCollider2D solid;
    private PushableObject pushable;
    private Renderer[] looseArt;
    private bool warnedBathFirst;

    public bool IsInstalled => owner != null &&
        (kind == AspirinTrialApparatusKind.Bath
            ? owner.State.BathPlaced : owner.State.VesselPlaced);
    public bool IsMovable => owner != null && !IsInstalled &&
        owner.State.WarmStage == ModeledWarmStage.Idle;

    public AspirinTrialPushApparatus2D Configure(
        AspirinTrialController2D controller, AspirinTrialApparatusKind apparatus,
        Transform snapTarget, Collider2D bounds, float radius,
        SpriteRenderer installedArt)
    {
        Unsubscribe();
        Initialize();
        owner = controller;
        kind = apparatus;
        target = snapTarget;
        movementBounds = bounds;
        mountedArt = installedArt;
        captureRadius = Mathf.Max(0.05f, radius);
        if (!homeCaptured)
        {
            home = transform.position;
            homeCaptured = true;
        }
        pushable.ConfigureBounds(bounds);
        Subscribe();
        Refresh();
        return this;
    }

    private void Awake() { Initialize(); Subscribe(); }
    private void OnEnable() { Initialize(); Subscribe(); Refresh(); }
    private void OnDestroy() => Unsubscribe();

    private void Initialize()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (solid == null) solid = GetComponent<BoxCollider2D>();
        if (pushable == null) pushable = GetComponent<PushableObject>();
        if (looseArt == null) looseArt = GetComponentsInChildren<Renderer>(true);
        gameObject.layer = 3;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.useFullKinematicContacts = true;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        solid.isTrigger = false;
    }

    private void Subscribe()
    {
        if (owner == null) return;
        owner.StateChanged -= Refresh;
        owner.StateChanged += Refresh;
    }

    private void Unsubscribe()
    {
        if (owner != null) owner.StateChanged -= Refresh;
    }

    private void FixedUpdate()
    {
        if (owner == null) return;
        bool free = IsMovable && owner.IsActiveRoom &&
            (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen);
        pushable.enabled = free;
        if (!free)
        {
            pushable.SetPushInput(Vector2.zero);
            body.linearVelocity = Vector2.zero;
            return;
        }
        if (pushable.IsBeingPushed || target == null) return;
        if (Vector2.Distance(body.position, target.position) > captureRadius + 0.3f)
            warnedBathFirst = false;
        AspirinTrialApparatusDockResult result = AttemptDock();
        if (result == AspirinTrialApparatusDockResult.BathMissing && !warnedBathFirst)
        {
            warnedBathFirst = true;
            owner.Notice("Place the warm-water bath on the support before its reaction vessel.");
        }
    }

    public AspirinTrialApparatusDockResult AttemptDock()
    {
        Initialize();
        if (!IsMovable || target == null)
            return AspirinTrialApparatusDockResult.Unavailable;
        if (pushable.IsBeingPushed ||
            Vector2.Distance(body.position, target.position) > captureRadius)
            return AspirinTrialApparatusDockResult.TooFar;
        if (kind == AspirinTrialApparatusKind.Vessel && !owner.State.BathPlaced)
        {
            // Keep the support clear so the bath can still be pushed in.
            ResetToHome();
            return AspirinTrialApparatusDockResult.BathMissing;
        }
        if (kind == AspirinTrialApparatusKind.Bath) owner.State.SetBathPlaced(true);
        else owner.State.SetVesselPlaced(true);
        if (!IsInstalled) return AspirinTrialApparatusDockResult.Unavailable;
        pushable.SetPushInput(Vector2.zero);
        body.linearVelocity = Vector2.zero;
        body.position = target.position;
        transform.position = target.position;
        Physics2D.SyncTransforms();
        Refresh();
        owner.Notice(kind == AspirinTrialApparatusKind.Bath
            ? "Warm-water bath seated. Push the reaction vessel into it."
            : "Reaction vessel seated in the bath. Put the heater under the support.");
        owner.NotifyApparatusChanged();
        return AspirinTrialApparatusDockResult.Installed;
    }

    public void ResetToHome()
    {
        Initialize();
        pushable.SetPushInput(Vector2.zero);
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.position = home;
        transform.position = home;
        warnedBathFirst = false;
        Refresh();
        Physics2D.SyncTransforms();
    }

    public void Refresh()
    {
        if (body == null) Initialize();
        bool installed = IsInstalled;
        if (solid != null) solid.enabled = !installed;
        if (mountedArt != null) mountedArt.enabled = installed;
        if (looseArt != null)
            foreach (Renderer renderer in looseArt)
                if (renderer != null) renderer.enabled = !installed;
        if (pushable != null) pushable.enabled = IsMovable;
    }
}
