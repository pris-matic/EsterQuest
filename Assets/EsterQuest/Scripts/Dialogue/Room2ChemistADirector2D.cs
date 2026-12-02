using UnityEngine;
using UnityEngine.SceneManagement;

// Guides the Room 2 chemist through the arrival, first puzzle, and second puzzle bays.
public sealed class Room2ChemistADirector2D : MonoBehaviour
{
    [SerializeField] private NpcInkInteractable chemist;
    [SerializeField] private Transform entranceStand;
    [SerializeField] private Transform firstBayStand;
    [SerializeField] private Transform secondBayStand;
    [SerializeField] private Transform[] routeToFirstBay;
    [SerializeField] private Transform[] routeToSecondBay;
    [SerializeField] private float travelSpeed = 2.25f;
    [SerializeField] private float collisionSkin = 0.03f;
    [SerializeField] private float stalledRecoverySeconds = 4f;

    private readonly RaycastHit2D[] travelHits = new RaycastHit2D[16];
    private readonly Vector2[] detour = new Vector2[2];
    private Collider2D solidCollider;
    private Transform[] activeRoute;
    private int waypointIndex;
    private int currentBay;
    private int requestedBay;
    private float stalledSeconds;
    private int detourIndex;
    private int detourLength;
    private bool detourCompletesWaypoint;

    private static readonly float[] DetourWidths = { 1.25f, -1.25f, 2.5f, -2.5f };
    private static readonly Vector2[] StandOffsets =
    {
        Vector2.left * 1.25f, Vector2.right * 1.25f,
        Vector2.down * 1.25f, Vector2.up * 1.25f
    };

    public int CurrentBay => currentBay;
    public int DestinationBay => requestedBay;
    public bool IsTraveling => activeRoute != null;
    public bool HasClearedFirstPassage =>
        ((Vector2)transform.position).x < 33.5f &&
        ((Vector2)transform.position).y > 17.5f;

    public void Configure(NpcInkInteractable npc, Transform entrance,
        Transform first, Transform second, Transform[] firstRoute,
        Transform[] secondRoute)
    {
        chemist = npc;
        entranceStand = entrance;
        firstBayStand = first;
        secondBayStand = second;
        routeToFirstBay = firstRoute;
        routeToSecondBay = secondRoute;
        travelSpeed = 2.25f;
    }

    private void Awake()
    {
        solidCollider = GetComponent<Collider2D>();
    }

    private void Start()
    {
        // A returning player should find A at the bay already reached, even
        // though the room entrance initializes the current level to 2-0.
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        currentBay = progress != null &&
            progress.IsLevelCleared("room2_level1") ? 2 : 0;
        requestedBay = currentBay;
        Transform stand = Stand(currentBay);
        if (stand != null) transform.position = stand.position;
        RefreshForProgression();
    }

    private void Update()
    {
        RefreshForProgression();
        if (SceneManager.GetActiveScene().handle == gameObject.scene.handle)
            AdvanceTravel(Time.deltaTime);
    }

    public void RefreshForProgression()
    {
        if (Application.isPlaying &&
            SceneManager.GetActiveScene().handle != gameObject.scene.handle)
            return;
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        ProgressionState state = progress?.State;
        if (state == null || state.currentRoomId != "room2") return;

        int desired = 0;
        if (progress.IsLevelCleared("room2_level1") ||
            state.currentLevelId == "room2_level2" ||
            state.currentLevelId == "room2_level3")
            desired = 2;
        else if (state.currentLevelId == "room2_level1")
            desired = 1;

        requestedBay = Mathf.Max(requestedBay, desired);
        if (activeRoute == null && currentBay < requestedBay)
            BeginNextLeg();
    }

    private void BeginNextLeg()
    {
        int nextBay = currentBay + 1;
        activeRoute = nextBay == 1 ? routeToFirstBay : routeToSecondBay;
        waypointIndex = 0;
        stalledSeconds = 0f;
        detourLength = 0;
        if (activeRoute == null || activeRoute.Length == 0)
        {
            Debug.LogError($"{name} has no route to Room 2 bay {nextBay}.", this);
            activeRoute = null;
        }
    }

    private void AdvanceTravel(float deltaTime)
    {
        if (activeRoute == null || deltaTime <= 0f) return;
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue != null && dialogue.IsDialogueActive &&
            dialogue.ActiveNpc == chemist) return;

        while (waypointIndex < activeRoute.Length &&
            activeRoute[waypointIndex] == null)
            waypointIndex++;
        if (waypointIndex >= activeRoute.Length)
        {
            FinishLeg();
            return;
        }

        bool takingDetour = detourIndex < detourLength;
        Vector2 waypoint = activeRoute[waypointIndex].position;
        Vector2 target = takingDetour ? detour[detourIndex] : waypoint;
        Vector2 position = transform.position;
        Vector2 offset = target - position;
        float distance = offset.magnitude;
        if (distance > 0.001f)
        {
            Vector2 direction = offset / distance;
            Physics2D.SyncTransforms();
            float moveDistance = GetSafeDistance(position, direction,
                Mathf.Min(travelSpeed * deltaTime, distance));
            transform.position += (Vector3)(direction * moveDistance);
            if (moveDistance < distance && moveDistance <= 0.001f)
            {
                stalledSeconds += deltaTime;
                if (stalledSeconds >= stalledRecoverySeconds)
                {
                    stalledSeconds = 0f;
                    detourLength = 0;
                    TryPlanDetour(waypoint);
                }
                return;
            }
            else stalledSeconds = 0f;
        }

        if (Vector2.Distance(transform.position, target) > 0.001f) return;
        if (takingDetour && (++detourIndex < detourLength ||
            !detourCompletesWaypoint)) return;
        waypointIndex++;
        if (waypointIndex >= activeRoute.Length) FinishLeg();
    }

    private void FinishLeg()
    {
        currentBay++;
        activeRoute = null;
        waypointIndex = 0;
        stalledSeconds = 0f;
        if (currentBay < requestedBay) BeginNextLeg();
    }

    private void TryPlanDetour(Vector2 waypoint)
    {
        Physics2D.SyncTransforms();
        Vector2 from = transform.position;
        if (waypointIndex == activeRoute.Length - 1)
        {
            foreach (Vector2 offset in StandOffsets)
            {
                Vector2 candidate = waypoint + offset;
                if (!FitsBay(candidate, currentBay + 1) ||
                    !HasClearTravel(from, candidate)) continue;
                detour[0] = candidate;
                detourIndex = 0;
                detourLength = 1;
                detourCompletesWaypoint = true;
                return;
            }
        }

        Vector2 side = Vector2.Perpendicular((waypoint - from).normalized);
        foreach (float width in DetourWidths)
        {
            Vector2 shift = side * width;
            if (!HasClearTravel(from, from + shift) ||
                !HasClearTravel(from + shift, waypoint + shift) ||
                !HasClearTravel(waypoint + shift, waypoint)) continue;
            detour[0] = from + shift;
            detour[1] = waypoint + shift;
            detourIndex = 0;
            detourLength = 2;
            detourCompletesWaypoint = false;
            return;
        }
    }

    private bool HasClearTravel(Vector2 from, Vector2 target)
    {
        Vector2 offset = target - from;
        float distance = offset.magnitude;
        return distance <= 0.001f ||
            GetSafeDistance(from, offset / distance, distance) >= distance;
    }

    private float GetSafeDistance(Vector2 from, Vector2 direction, float distance)
    {
        if (solidCollider == null) return distance;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = false;
        Bounds bounds = solidCollider.bounds;
        Vector2 centerOffset = bounds.center - transform.position;
        int count = Physics2D.BoxCast(from + centerOffset, bounds.size,
            0f, direction, filter, travelHits, distance + collisionSkin);
        for (int index = 0; index < count; index++)
        {
            Collider2D overlap = travelHits[index].collider;
            if (overlap == null || overlap.isTrigger ||
                overlap.transform.IsChildOf(transform)) continue;
            if (overlap.gameObject.scene != gameObject.scene &&
                overlap.GetComponentInParent<PlayerController>() == null &&
                overlap.GetComponentInParent<FellowLabmateDirector2D>() == null)
                continue;
            distance = Mathf.Min(distance,
                Mathf.Max(0f, travelHits[index].distance - collisionSkin));
        }
        return distance;
    }

    private static bool FitsBay(Vector2 point, int bay)
    {
        return bay == 1
            ? point.x > 14.5f && point.x < 33.5f &&
              point.y > 17.5f && point.y < 31.5f
            : point.x > 14.5f && point.x < 32f &&
              point.y > 33.5f && point.y < 50.5f;
    }

    private Transform Stand(int bay) => bay == 2 ? secondBayStand :
        bay == 1 ? firstBayStand : entranceStand;
}
