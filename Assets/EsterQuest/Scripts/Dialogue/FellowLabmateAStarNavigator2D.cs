using System;
using Pathfinding;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Seeker), typeof(AIPath))]
public sealed class FellowLabmateAStarNavigator2D : MonoBehaviour
{
    [SerializeField] private AstarPath pathfinder;
    [SerializeField] private Seeker seeker;
    [SerializeField] private AIPath agent;
    [SerializeField] private float collisionSkin = 0.03f;

    private readonly RaycastHit2D[] moveHits = new RaycastHit2D[16];
    private Rigidbody2D body;
    private Scene scannedScene;
    private Scene deferredScene;
    private Scene previousSceneToUnload;
    private bool movementEnabled;

    public bool MovementEnabled => movementEnabled;
    public int ScanCount { get; private set; }
    public event Action SceneGraphReady;

    private void Awake()
    {
        ResolveComponents();
        if (seeker != null)
        {
            seeker.drawGizmos = false;
        }
        SetMovementEnabled(false);
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        SetMovementEnabled(false);
    }

    private void FixedUpdate()
    {
        if (!movementEnabled || agent == null || body == null)
        {
            return;
        }

        Vector2 movement = (Vector2)agent.position - body.position;
        float requestedDistance = movement.magnitude;
        if (requestedDistance <= 0.0001f)
        {
            agent.Teleport(body.position, false);
            return;
        }

        Vector2 direction = movement / requestedDistance;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.AllLayers);
        filter.useTriggers = false;
        Physics2D.SyncTransforms();
        int hitCount = body.Cast(direction, filter, moveHits,
            requestedDistance + collisionSkin);
        float safeDistance = requestedDistance;
        for (int index = 0; index < hitCount; index++)
        {
            if (moveHits[index].collider != null)
            {
                safeDistance = Mathf.Min(safeDistance,
                    Mathf.Max(0f, moveHits[index].distance - collisionSkin));
            }
        }

        Vector2 nextPosition = body.position + direction * safeDistance;
        if (safeDistance > 0f)
        {
            body.MovePosition(nextPosition);
        }

        // AIPath only simulates its next step. Keep that simulation at the
        // actual collision-limited position so it retries when space opens.
        agent.Teleport(nextPosition, false);
    }

    public void Configure(float speed, float stopDistance)
    {
        ResolveComponents();
        agent.maxSpeed = Mathf.Max(0.1f, speed);
        agent.endReachedDistance = Mathf.Max(0.02f, stopDistance);
        agent.gravity = Vector3.zero;
        agent.orientation = OrientationMode.YAxisForward;
        agent.enableRotation = false;
        agent.pickNextWaypointDist = 0.5f;
        SetMovementEnabled(false);
    }

    public void SetMovementEnabled(bool shouldMove)
    {
        shouldMove = shouldMove && !deferredScene.IsValid();
        ResolveComponents();
        if (agent == null)
        {
            return;
        }

        if (movementEnabled == shouldMove &&
            agent.canMove == shouldMove &&
            agent.canSearch == shouldMove)
        {
            return;
        }

        movementEnabled = shouldMove;
        if (shouldMove && body != null)
        {
            agent.Teleport(body.position, false);
        }
        agent.canMove = shouldMove;
        agent.canSearch = shouldMove;
        if (!shouldMove)
        {
            if (seeker != null)
            {
                seeker.CancelCurrentPathRequest();
            }

            agent.destination = new Vector3(
                float.PositiveInfinity,
                float.PositiveInfinity,
                float.PositiveInfinity);
            if (Application.isPlaying)
            {
                agent.Teleport(transform.position, true);
            }
        }
    }

    public void SetDestination(Vector2 worldPosition)
    {
        ResolveComponents();
        if (!movementEnabled || agent == null)
        {
            return;
        }

        agent.destination = new Vector3(
            worldPosition.x,
            worldPosition.y,
            transform.position.z);
    }

    public void SyncToBody()
    {
        ResolveComponents();
        if (agent != null && body != null)
        {
            agent.Teleport(body.position, false);
        }
    }

    public bool ScanForScene(Scene scene, bool force = false)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return false;
        }

        // Bootstrap is a transient loader, not a room with a navigation area.
        if (scene.name == "Bootstrap")
        {
            SetMovementEnabled(false);
            return false;
        }

        if (deferredScene.IsValid() && deferredScene == scene)
        {
            return false;
        }

        ResolveComponents();
        FellowLabmateNavigationArea2D area = null;
        foreach (FellowLabmateNavigationArea2D candidate in
            FindObjectsByType<FellowLabmateNavigationArea2D>(
                FindObjectsInactive.Include))
        {
            if (candidate.gameObject.scene == scene)
            {
                if (area != null)
                {
                    Debug.LogError(
                        $"Scene '{scene.name}' has more than one " +
                        "fellow-labmate navigation area.");
                    return false;
                }

                area = candidate;
            }
        }

        string error = area == null
            ? "missing descriptor"
            : string.Empty;
        if (area == null || !area.Validate(out error))
        {
            Debug.LogWarning(
                $"No usable fellow-labmate navigation area in " +
                $"'{scene.name}': {error}");
            SetMovementEnabled(false);
            return false;
        }

        if (!force && scannedScene.IsValid() && scannedScene == scene)
        {
            return true;
        }

        if (pathfinder == null || pathfinder.data == null)
        {
            Debug.LogError("Persistent AstarPath is unavailable.");
            SetMovementEnabled(false);
            return false;
        }

        GridGraph grid = GetOrCreateGrid();
        if (grid == null)
        {
            SetMovementEnabled(false);
            return false;
        }

        // The graph boundary is drawn even when AstarPath.showNavGraphs is off.
        grid.drawGizmos = false;

        Bounds bounds = area.Bounds;
        grid.is2D = true;
        grid.center = new Vector3(
            bounds.center.x,
            bounds.center.y,
            transform.position.z);
        grid.SetDimensions(
            Mathf.CeilToInt(bounds.size.x / area.NodeSize),
            Mathf.CeilToInt(bounds.size.y / area.NodeSize),
            area.NodeSize);
        grid.neighbours = NumNeighbours.Four;
        grid.cutCorners = false;
        grid.collision.use2D = true;
        grid.collision.heightCheck = false;
        grid.collision.collisionCheck = true;
        grid.collision.mask = area.ObstacleMask;
        // The labmate's solid body is 1 world unit wide. With 0.5-unit
        // nodes, a 2.2-node probe leaves a small clearance at walls.
        grid.collision.diameter = 2.2f;

        // The player and companion are moving targets, not room geometry.
        Collider2D[] selfColliders = GetComponentsInChildren<Collider2D>();
        PlayerController player = FindAnyObjectByType<PlayerController>();
        Collider2D[] playerColliders = player != null
            ? player.GetComponentsInChildren<Collider2D>()
            : new Collider2D[0];
        bool[] selfStates = CaptureColliderStates(selfColliders);
        bool[] playerStates = CaptureColliderStates(playerColliders);
        SetCollidersEnabled(selfColliders, false);
        SetCollidersEnabled(playerColliders, false);
        try
        {
            Physics2D.SyncTransforms();
            pathfinder.Scan(grid);
        }
        finally
        {
            RestoreColliderStates(selfColliders, selfStates);
            RestoreColliderStates(playerColliders, playerStates);
        }

        scannedScene = scene;
        ScanCount++;
        return true;
    }

    private GridGraph GetOrCreateGrid()
    {
        NavGraph[] graphs = pathfinder.data.graphs;
        if (graphs == null || graphs.Length == 0)
        {
            return pathfinder.data.AddGraph(typeof(GridGraph))
                as GridGraph;
        }

        if (graphs.Length != 1 || !(graphs[0] is GridGraph grid))
        {
            Debug.LogError(
                "The persistent pathfinder must contain one grid graph.");
            return null;
        }

        return grid;
    }

    private void ResolveComponents()
    {
        if (pathfinder == null)
        {
            pathfinder = GetComponent<AstarPath>();
        }

        if (seeker == null)
        {
            seeker = GetComponent<Seeker>();
        }

        if (agent == null)
        {
            agent = GetComponent<AIPath>();
        }

        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        if (agent != null)
        {
            agent.updatePosition = false;
        }
    }

    private void HandleActiveSceneChanged(Scene previous, Scene current)
    {
        SetMovementEnabled(false);
        if (previous.IsValid() && previous.isLoaded &&
            previous != current && previous.name != "Bootstrap")
        {
            previousSceneToUnload = previous;
            deferredScene = current;
            return;
        }

        previousSceneToUnload = default;
        deferredScene = default;
        ScanForScene(current);
    }

    private void HandleSceneUnloaded(Scene unloaded)
    {
        if (!deferredScene.IsValid() ||
            unloaded != previousSceneToUnload)
        {
            return;
        }

        Scene destination = deferredScene;
        previousSceneToUnload = default;
        deferredScene = default;
        if (destination == SceneManager.GetActiveScene() &&
            ScanForScene(destination))
        {
            SceneGraphReady?.Invoke();
        }
    }

    private static void SetCollidersEnabled(
        Collider2D[] colliders,
        bool enabled)
    {
        foreach (Collider2D collider in colliders)
        {
            if (collider != null)
            {
                collider.enabled = enabled;
            }
        }
    }

    private static bool[] CaptureColliderStates(Collider2D[] colliders)
    {
        var states = new bool[colliders.Length];
        for (int index = 0; index < colliders.Length; index++)
        {
            states[index] = colliders[index] != null &&
                colliders[index].enabled;
        }

        return states;
    }

    private static void RestoreColliderStates(
        Collider2D[] colliders, bool[] states)
    {
        for (int index = 0; index < colliders.Length; index++)
        {
            if (colliders[index] != null)
            {
                colliders[index].enabled = states[index];
            }
        }
    }
}
