using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PushableObject))]
public sealed class AspirinTrialHeater2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private Vector3 home;
    [SerializeField] private Transform stop;
    [SerializeField] private Transform parked;
    [SerializeField] private bool atStop;
    [SerializeField] private bool atParked;

    public bool AtStop => atStop;

    public void CaptureHome() => home = transform.position;
    public void ConfigureParked(Transform parkedStop) => parked = parkedStop;

    public void Configure(AspirinTrialController2D controller, Transform warmingStop,
        Transform parkedStop,
        Collider2D bounds)
    {
        owner = controller; stop = warmingStop; parked = parkedStop;
        home = transform.position;
        GetComponent<Rigidbody2D>().gravityScale = 0f;
        GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
        GetComponent<PushableObject>().ConfigureBounds(bounds);
        GetComponent<PushableObject>().RestrictToHorizontalRail();
    }

    private void FixedUpdate()
    {
        if (stop == null || owner == null || !owner.IsActiveRoom) return;
        bool now = Vector2.Distance(transform.position, stop.position) < 0.75f;
        bool nowParked = parked != null &&
            Vector2.Distance(transform.position, parked.position) < 0.75f;
        if (now != atStop)
        {
            atStop = now;
            if (now) owner.SetHeater(true);
            else if (owner.State.WarmStage == ModeledWarmStage.Idle)
                owner.SetHeater(false);
        }
        if (nowParked && !atParked)
        {
            if (owner.State.WarmStage != ModeledWarmStage.Idle)
                owner.ParkHeater();
            else owner.SetHeater(false);
        }
        atParked = nowParked;
        // A vessel can be lifted while the heater is between stops. Once the
        // run ends, its physical position determines whether it is docked.
        if (owner.State.WarmStage == ModeledWarmStage.Idle &&
            owner.State.HeaterDocked != now)
            owner.SetHeater(now);
    }

    public void ResetToHome()
    {
        atStop = false;
        atParked = false;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.position = home;
        transform.position = home;
        owner?.SetHeater(false);
    }
}
