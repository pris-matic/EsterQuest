using UnityEngine;
using UnityEngine.SceneManagement;

// One chemist follows the two Room 4 checking positions and restores there
// when a game is reopened in a later bay.
public sealed class Room4ChemistCPlacement2D : MonoBehaviour
{
    internal const float CollisionClearance = 0.12f;
    [SerializeField] private Transform entranceStand;
    [SerializeField] private Transform firstTableStand;
    [SerializeField] private Transform secondTableStand;
    [SerializeField] private float speed = 5f;
    private int current = -1;
    private int routeIndex;
    private int routeDestination = -1;
    private Vector3[] route;
    private static readonly Vector2[] LandingOffsets =
    {
        Vector2.zero,
        new Vector2(-1.25f, 0f), new Vector2(0f, 1.25f),
        new Vector2(0f, -1.25f), new Vector2(1.25f, 0f),
        new Vector2(-1.25f, 1.25f), new Vector2(-1.25f, -1.25f),
        new Vector2(1.25f, 1.25f), new Vector2(1.25f, -1.25f)
    };

    public void Configure(Transform entrance, Transform first, Transform second)
    {
        entranceStand = entrance;
        firstTableStand = first;
        secondTableStand = second;
    }

    private void Start()
    {
        speed = Mathf.Max(speed, 7f) * 0.75f;
        current = DesiredIndex();
        transform.position = Stand(current);
        FaceCheckingTable();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle) return;
        if (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen) return;
        int desired = DesiredIndex();
        if (desired < 0) return;
        if (current < 0)
        {
            current = desired;
            transform.position = Stand(desired);
            FaceCheckingTable();
            return;
        }
        if (route != null && desired != routeDestination) route = null;
        if (desired != current && route == null)
        {
            routeDestination = desired;
            route = desired == 2 && current == 1
                ? RouteFromFirstToSecond()
                : desired == 1
                    ? RouteToFirstTable()
                    : new[] { Stand(desired) };
            routeIndex = 0;
        }
        if (route == null) return;
        MoveTowardClearSpace(route[routeIndex], speed * Time.deltaTime);
        if (Vector2.Distance(transform.position, route[routeIndex]) > 0.03f) return;
        routeIndex++;
        if (routeIndex < route.Length) return;
        route = null;
        current = routeDestination;
        FaceCheckingTable();
    }

    private int DesiredIndex()
    {
        var state = LevelProgressionManager.Instance?.State;
        if (state == null || state.currentRoomId != "room4") return -1;
        if (state.currentLevelId == "room4_level2" ||
            LevelProgressionManager.Instance.IsLevelCleared("room4_level1")) return 2;
        if (state.currentLevelId == "room4_level1") return 1;
        return 0;
    }

    private Vector3 Stand(int index)
    {
        Transform stand = index == 2 ? secondTableStand :
            index == 1 ? firstTableStand : entranceStand;
        return stand != null ? stand.position : transform.position;
    }

    private Vector3[] RouteFromFirstToSecond()
    {
        Vector3 firstSide = Stand(1) + Vector3.left * 1.8f;
        Vector3 second = Stand(2);
        // The 4-2 reagents sit just east of the divider. Stay in the narrow
        // west aisle until below their shelf, then approach C's table.
        return new[] { firstSide, new Vector3(firstSide.x, 0f),
            new Vector3(19.5f, 0f), new Vector3(19.5f, second.y), second };
    }

    private Vector3[] RouteToFirstTable()
    {
        Vector3 tableStand = Stand(1);
        Vector3 westAisle = tableStand + Vector3.left * 1.8f;
        // Enter the aisle above the jar stand before walking south to the desk.
        return new[] { new Vector3(westAisle.x, transform.position.y), westAisle, tableStand };
    }

    public bool CatchUpToSecondBay()
    {
        if (secondTableStand == null || DesiredIndex() != 2) return false;
        if (!TryFindOpenLanding(secondTableStand.position, out Vector3 landing))
            return false;
        transform.position = landing;
        Physics2D.SyncTransforms();
        route = null;
        routeDestination = 2;
        current = 2;
        FaceCheckingTable();
        return true;
    }

    private void FaceCheckingTable()
    {
        Transform stand = current == 2 ? secondTableStand : current == 1 ? firstTableStand : null;
        if (stand != null && stand.parent != null && TryGetComponent(out NpcSpriteAnimator2D animator))
            animator.FaceWorkstation(stand.parent.position);
    }

    private void MoveTowardClearSpace(Vector3 target, float maxDistance)
    {
        Vector2 delta = target - transform.position;
        float distance = Mathf.Min(delta.magnitude, maxDistance);
        if (distance <= 0f) return;
        Vector2 direction = delta.normalized;
        Collider2D body = GetComponent<Collider2D>();
        if (body != null)
        {
            Physics2D.SyncTransforms();
            Vector2 castSize = (Vector2)body.bounds.size +
                Vector2.one * (2f * CollisionClearance);
            foreach (RaycastHit2D hit in Physics2D.BoxCastAll(
                body.bounds.center, castSize, 0f, direction,
                distance + CollisionClearance, Physics2D.AllLayers))
            {
                Collider2D other = hit.collider;
                if (other == null || other.isTrigger ||
                    other.transform.IsChildOf(transform)) continue;
                distance = Mathf.Min(distance,
                    Mathf.Max(0f, hit.distance - 0.03f));
            }
        }
        transform.position += (Vector3)(direction * distance);
    }

    private bool TryFindOpenLanding(Vector3 preferred, out Vector3 landing)
    {
        landing = preferred;
        Collider2D body = GetComponent<Collider2D>();
        if (body == null) return true;
        Physics2D.SyncTransforms();
        Vector2 size = (Vector2)body.bounds.size - Vector2.one * 0.04f;
        foreach (Vector2 offset in LandingOffsets)
        {
            Vector3 candidate = preferred + (Vector3)offset;
            bool blocked = false;
            foreach (Collider2D other in Physics2D.OverlapBoxAll(candidate,
                size, 0f))
            {
                if (other != null && !other.isTrigger &&
                    !other.transform.IsChildOf(transform))
                {
                    blocked = true;
                    break;
                }
            }
            if (blocked) continue;
            landing = candidate;
            return true;
        }
        return false;
    }
}
