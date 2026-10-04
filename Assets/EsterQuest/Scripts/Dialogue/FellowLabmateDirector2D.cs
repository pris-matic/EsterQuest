using UnityEngine;
using UnityEngine.SceneManagement;

public enum FellowLabmateMode
{
    Hold,
    Roam,
    TravelToRoute,
    Follow
}

public class FellowLabmateDirector2D : MonoBehaviour
{
    [Header("Persistent companion")]
    [SerializeField] private Transform player;
    [SerializeField] private NpcPatrol2D patrol;
    [SerializeField] private FellowLabmateFollower2D follower;
    [SerializeField] private FellowLabmateAStarNavigator2D navigator;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 1.35f;

    private LevelProgressionManager boundProgression;
    private FellowLabmateRoute2D currentRoute;
    private Scene pendingSceneEntryScene;
    private string lastMissingRouteWarningKey = string.Empty;
    private bool missingRouteCheckPending;
    private int missingRouteCheckFrame;
    private bool scanDeferredForDialogue;
    private bool forceDeferredScan;

    public FellowLabmateMode CurrentMode { get; private set; } =
        FellowLabmateMode.Hold;

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        if (navigator == null)
        {
            navigator = GetComponent<FellowLabmateAStarNavigator2D>();
        }

        if (navigator != null)
        {
            navigator.SceneGraphReady += HandleSceneGraphReady;
        }
    }

    private void Start()
    {
        FindDependencies();
        BindProgression();
        pendingSceneEntryScene = SceneManager.GetActiveScene();
        RefreshForCurrentLocation(true);
    }

    private void Update()
    {
        if (boundProgression != LevelProgressionManager.Instance)
        {
            BindProgression();
            RefreshForCurrentLocation(false);
        }

        if (missingRouteCheckPending &&
            Time.frameCount > missingRouteCheckFrame)
        {
            missingRouteCheckPending = false;
            RefreshForCurrentLocation(false);
        }

        if (scanDeferredForDialogue && navigator != null &&
            (follower == null || !follower.IsPausedForOwnDialogue))
        {
            bool force = forceDeferredScan;
            scanDeferredForDialogue = false;
            forceDeferredScan = false;
            navigator.ScanForScene(SceneManager.GetActiveScene(), force);
        }

        // A cleared station normally enables following. If the player walks
        // back into an earlier station, keep the labmate on the current route.
        if (currentRoute != null &&
            (currentRoute.RoomId == "room3" ||
             currentRoute.RoomId == "room4") &&
            player != null &&
            boundProgression != null &&
            boundProgression.IsLevelCleared(currentRoute.LevelId))
        {
            bool playerInChamber = PlayerInObjectiveSpan(
                currentRoute, player.position);
            if (CurrentMode == FellowLabmateMode.Follow && !playerInChamber)
                ApplyMode(FellowLabmateMode.Roam);
            else if (CurrentMode == FellowLabmateMode.Roam && playerInChamber)
                ApplyMode(FellowLabmateMode.Follow);
        }
    }

    private void FixedUpdate()
    {
        if (CurrentMode != FellowLabmateMode.TravelToRoute ||
            currentRoute == null ||
            currentRoute.CompanionEntry == null ||
            navigator == null ||
            follower == null)
        {
            return;
        }

        if (follower.IsPausedForOwnDialogue)
        {
            navigator.SetMovementEnabled(false);
            return;
        }
        navigator.SetMovementEnabled(true);
        navigator.SetDestination(currentRoute.CompanionEntry.position);

        if (currentRoute.Contains(transform.position))
        {
            ApplyMode(FellowLabmateMode.Roam);
        }
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        if (navigator != null)
        {
            navigator.SceneGraphReady -= HandleSceneGraphReady;
        }
        UnbindProgression();
    }

    public void Configure(
        Transform playerTransform,
        NpcPatrol2D patrolMovement,
        FellowLabmateFollower2D followMovement)
    {
        player = playerTransform;
        patrol = patrolMovement;
        follower = followMovement;

        if (follower != null)
        {
            follower.Configure(player, 2.2f, 3.6f);
        }
    }

    public void RefreshForCurrentLocation(bool activeSceneChanged)
    {
        FindDependencies();

        ProgressionState state = boundProgression != null
            ? boundProgression.State
            : null;

        if (state == null)
        {
            scanDeferredForDialogue = false;
            forceDeferredScan = false;
            currentRoute = null;
            ApplyMode(FellowLabmateMode.Hold);
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        FellowLabmateRoute2D selectedRoute = SelectRouteForLocation(
            FindObjectsByType<FellowLabmateRoute2D>(
                FindObjectsInactive.Include),
            activeScene,
            state.currentRoomId,
            state.currentLevelId);

        string error = string.Empty;
        if (selectedRoute == null || !selectedRoute.Validate(out error))
        {
            if (selectedRoute == null)
            {
                // A newly active additive scene can publish before its
                // entrance LevelManager runs. Let that progression update
                // perform the actionable missing-route check.
                bool sceneTransitionInProgress =
                    SceneFlowManager.Instance != null &&
                    SceneFlowManager.Instance.IsTransitioning;
                if (!activeSceneChanged && !sceneTransitionInProgress)
                {
                    WarnOnceForMissingRoute(
                        activeScene,
                        state.currentRoomId,
                        state.currentLevelId);
                }
                else
                {
                    missingRouteCheckPending = true;
                    missingRouteCheckFrame = Time.frameCount;
                }
            }
            else
            {
                Debug.LogWarning(
                    $"Fellow labmate route '{selectedRoute.name}' is invalid: " +
                    error);
            }

            currentRoute = null;
            scanDeferredForDialogue = false;
            forceDeferredScan = false;
            ApplyMode(FellowLabmateMode.Hold);
            return;
        }

        lastMissingRouteWarningKey = string.Empty;
        missingRouteCheckPending = false;

        bool routeChangedWithinScene =
            currentRoute != null &&
            currentRoute.gameObject.scene == selectedRoute.gameObject.scene &&
            currentRoute != selectedRoute;

        currentRoute = selectedRoute;

        if (navigator != null)
        {
            bool rescanForCompletion =
                !activeSceneChanged &&
                CurrentMode != FellowLabmateMode.Follow &&
                boundProgression.IsLevelCleared(state.currentLevelId);
            if (follower != null && follower.IsPausedForOwnDialogue)
            {
                scanDeferredForDialogue = true;
                forceDeferredScan |= rescanForCompletion;
            }
            else
            {
                navigator.ScanForScene(
                    activeScene, rescanForCompletion || forceDeferredScan);
                scanDeferredForDialogue = false;
                forceDeferredScan = false;
            }
        }

        bool needsSceneEntryTeleport =
            activeSceneChanged ||
            (pendingSceneEntryScene.IsValid() &&
                pendingSceneEntryScene == activeScene);

        if (needsSceneEntryTeleport && currentRoute.CompanionEntry != null)
        {
            if (follower != null)
            {
                follower.TeleportTo(currentRoute.CompanionEntry.position);
                follower.ClearHistory();
            }
            else
            {
                transform.position = currentRoute.CompanionEntry.position;
            }

            pendingSceneEntryScene = default;
        }

        bool objectiveComplete =
            boundProgression.IsLevelCleared(state.currentLevelId);
        bool insideRoute = currentRoute.Contains(transform.position);

        ApplyMode(ResolveMode(
            objectiveComplete,
            insideRoute,
            routeChangedWithinScene,
            (currentRoute.RoomId != "room3" &&
             currentRoute.RoomId != "room4") ||
            (player != null &&
             PlayerInObjectiveSpan(currentRoute, player.position))));
    }

    public static FellowLabmateRoute2D SelectRouteForLocation(
        FellowLabmateRoute2D[] routes,
        Scene activeScene,
        string roomId,
        string levelId)
    {
        if (routes == null || !activeScene.IsValid())
        {
            return null;
        }

        foreach (FellowLabmateRoute2D route in routes)
        {
            if (route == null || route.gameObject.scene != activeScene)
            {
                continue;
            }

            if (route.Matches(roomId, levelId))
            {
                return route;
            }
        }

        return null;
    }

    public static FellowLabmateMode ResolveMode(
        bool objectiveComplete,
        bool insideRoute,
        bool routeChangedWithinScene,
        bool playerInChamber)
    {
        if (objectiveComplete && playerInChamber)
        {
            return FellowLabmateMode.Follow;
        }

        if (routeChangedWithinScene && !insideRoute)
        {
            return FellowLabmateMode.TravelToRoute;
        }

        return FellowLabmateMode.Roam;
    }

    public static bool PlayerInObjectiveSpan(
        FellowLabmateRoute2D route, Vector3 playerPosition)
    {
        if (route == null || route.RoamingBounds == null)
        {
            return false;
        }

        // The roaming bounds form a lower strip in Rooms 3 and 4. Their x
        // span marks the current bay even while the player is farther north.
        Bounds bounds = route.RoamingBounds.bounds;
        return playerPosition.x >= bounds.min.x &&
            playerPosition.x <= bounds.max.x;
    }

    private void HandleActiveSceneChanged(Scene previous, Scene current)
    {
        pendingSceneEntryScene = current;
        RefreshForCurrentLocation(true);
    }

    private void HandleSceneGraphReady()
    {
        RefreshForCurrentLocation(false);
    }

    private void HandleProgressionUpdated()
    {
        RefreshForCurrentLocation(false);
    }

    private void BindProgression()
    {
        if (boundProgression == LevelProgressionManager.Instance)
        {
            return;
        }

        UnbindProgression();
        boundProgression = LevelProgressionManager.Instance;

        if (boundProgression != null)
        {
            boundProgression.OnProgressionUpdated +=
                HandleProgressionUpdated;
        }
    }

    private void UnbindProgression()
    {
        if (boundProgression != null)
        {
            boundProgression.OnProgressionUpdated -=
                HandleProgressionUpdated;
            boundProgression = null;
        }
    }

    private void FindDependencies()
    {
        if (patrol == null)
        {
            patrol = GetComponent<NpcPatrol2D>();
        }

        if (follower == null)
        {
            follower = GetComponent<FellowLabmateFollower2D>();
        }

        if (navigator == null)
        {
            navigator = GetComponent<FellowLabmateAStarNavigator2D>();
        }

        if (player == null)
        {
            PlayerController playerController =
                FindAnyObjectByType<PlayerController>();
            player = playerController != null
                ? playerController.transform
                : null;
        }

        if (follower != null && player != null && follower.Player != player)
        {
            follower.Configure(player, 2.2f, 3.6f);
        }
    }

    private void ApplyMode(FellowLabmateMode mode)
    {
        bool movementModeChanged = CurrentMode != mode;
        CurrentMode = mode;

        if (follower != null)
        {
            if (movementModeChanged && mode == FellowLabmateMode.Follow)
            {
                // The player may have walked through an older chamber while
                // this labmate was roaming. Start the resumed follow here.
                follower.ClearHistory();
            }
            else if (movementModeChanged &&
                mode == FellowLabmateMode.TravelToRoute)
            {
                follower.ResetTraversalProgress();
            }

            follower.SetFollowing(mode == FellowLabmateMode.Follow);
        }

        if (patrol != null)
        {
            if (mode == FellowLabmateMode.Roam && currentRoute != null)
            {
                patrol.Configure(currentRoute.Waypoints, patrolSpeed,
                    currentRoute.RoamingBounds);
                patrol.enabled = true;
            }
            else
            {
                patrol.enabled = false;
            }
        }

        if (navigator != null)
        {
            bool usePathfinding =
                mode == FellowLabmateMode.TravelToRoute ||
                mode == FellowLabmateMode.Follow;
            navigator.SetMovementEnabled(
                usePathfinding &&
                (follower == null || !follower.IsPausedForOwnDialogue));
        }
    }

    private void WarnOnceForMissingRoute(
        Scene activeScene,
        string roomId,
        string levelId)
    {
        if (string.IsNullOrWhiteSpace(roomId) ||
            string.IsNullOrWhiteSpace(levelId))
        {
            return;
        }

        string key = $"{activeScene.path}:{roomId}:{levelId}";
        if (key == lastMissingRouteWarningKey)
        {
            return;
        }

        lastMissingRouteWarningKey = key;
        Debug.LogWarning(
            $"Fellow labmate found no route for '{roomId}/{levelId}' " +
            $"in active scene '{activeScene.name}'. Add a matching " +
            "FellowLabmateRoute2D; the companion will hold position.");
    }
}
