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
    [SerializeField] private float stalledRecoveryDelay = 1.5f;

    private LevelProgressionManager boundProgression;
    private FellowLabmateRoute2D currentRoute;
    private Scene pendingSceneEntryScene;
    private string lastMissingRouteWarningKey = string.Empty;
    private bool missingRouteCheckPending;
    private int missingRouteCheckFrame;
    private bool scanDeferredForDialogue;
    private bool forceDeferredScan;
    private Vector2 stallAnchor;
    private Vector2 stallGoal;
    private float stallReferenceDistance;
    private float stallDuration;
    private bool stallWatchStarted;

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
        if (CurrentMode == FellowLabmateMode.TravelToRoute &&
            currentRoute != null &&
            currentRoute.CompanionEntry != null &&
            navigator != null && follower != null)
        {
            if (follower.IsPausedForOwnDialogue)
            {
                navigator.SetMovementEnabled(false);
            }
            else
            {
                navigator.SetMovementEnabled(true);
                navigator.SetDestination(currentRoute.CompanionEntry.position);
                if (ReachedCompanionEntry(currentRoute, transform.position))
                    ApplyMode(FellowLabmateMode.Roam);
            }
        }
        RecoverIfStalled();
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

        if (currentRoute != selectedRoute)
            ResetStallWatch();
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
        bool pendingRouteArrival = routeChangedWithinScene ||
            CurrentMode == FellowLabmateMode.TravelToRoute;
        bool insideRoute = currentRoute.Contains(transform.position);
        if (pendingRouteArrival &&
            !ReachedCompanionEntry(currentRoute, transform.position))
            insideRoute = false;

        ApplyMode(ResolveMode(
            objectiveComplete,
            insideRoute,
            pendingRouteArrival,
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

    private static bool ReachedCompanionEntry(
        FellowLabmateRoute2D route, Vector3 position)
    {
        return route != null && route.CompanionEntry != null &&
            route.Contains(position) &&
            Vector2.SqrMagnitude((Vector2)position -
                (Vector2)route.CompanionEntry.position) <= 0.35f * 0.35f;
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
        if (movementModeChanged)
            ResetStallWatch();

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

    private void ResetStallWatch()
    {
        stallAnchor = transform.position;
        stallDuration = 0f;
        stallWatchStarted = false;
    }

    private void RecoverIfStalled()
    {
        if (CurrentMode == FellowLabmateMode.Hold || currentRoute == null ||
            currentRoute.gameObject.scene != SceneManager.GetActiveScene() ||
            follower == null || follower.IsPausedForOwnDialogue ||
            (InkDialogueController.Instance != null &&
             InkDialogueController.Instance.IsDialogueActive) ||
            (SceneFlowManager.Instance != null &&
             SceneFlowManager.Instance.IsTransitioning))
        {
            ResetStallWatch();
            return;
        }

        Vector2 position = transform.position;
        Vector2 goal;
        if (CurrentMode == FellowLabmateMode.Roam)
        {
            if (patrol == null || !patrol.enabled || !patrol.HasWaypoint)
            {
                ResetStallWatch();
                return;
            }
            goal = patrol.CurrentWaypoint;
        }
        else if (CurrentMode == FellowLabmateMode.TravelToRoute)
        {
            if (currentRoute.CompanionEntry == null)
            {
                ResetStallWatch();
                return;
            }
            goal = currentRoute.CompanionEntry.position;
        }
        else
        {
            if (player == null || follower.RecordedPositionCount == 0)
            {
                ResetStallWatch();
                return;
            }
            goal = follower.SelectCurrentTrailTarget();
        }

        // A labmate already at its stop point is waiting intentionally.
        if (CurrentMode != FellowLabmateMode.Roam &&
            Vector2.Distance(position, goal) < 0.85f)
        {
            ResetStallWatch();
            return;
        }

        // Patrol detours are intentional movement, and an actor in the
        // immediate path must never trigger the wall-stall relocation.
        if (CurrentMode == FellowLabmateMode.Roam && patrol != null &&
            (patrol.IsAvoidingActor ||
             patrol.IsCurrentMoveBlockedByActor))
        {
            ResetStallWatch();
            return;
        }

        float distanceToGoal = Vector2.Distance(position, goal);
        Vector2 npcTravel = position - stallAnchor;
        Vector2 goalTravel = goal - stallGoal;
        bool goalChangedAfterWaypoint =
            CurrentMode == FellowLabmateMode.Roam &&
            goalTravel.sqrMagnitude > 0.25f;
        bool madeGoalProgress = stallWatchStarted &&
            distanceToGoal < stallReferenceDistance - 0.7f;
        bool trackedMovingPlayer = stallWatchStarted &&
            CurrentMode == FellowLabmateMode.Follow &&
            npcTravel.sqrMagnitude > 0.64f &&
            goalTravel.sqrMagnitude > 0.64f &&
            Vector2.Dot(npcTravel.normalized, goalTravel.normalized) > 0.7f &&
            distanceToGoal <= stallReferenceDistance + 0.5f;
        if (!stallWatchStarted || goalChangedAfterWaypoint ||
            madeGoalProgress || trackedMovingPlayer)
        {
            stallAnchor = position;
            stallGoal = goal;
            stallReferenceDistance = distanceToGoal;
            stallDuration = 0f;
            stallWatchStarted = true;
            return;
        }

        stallDuration += Time.fixedDeltaTime;
        if (stallDuration < Mathf.Max(0.5f, stalledRecoveryDelay))
            return;

        TryRecoverNearGoal(position, goal);
        ResetStallWatch();
    }

    private bool TryRecoverNearGoal(Vector2 position, Vector2 goal)
    {
        Collider2D solid = GetComponent<Collider2D>();
        if (solid == null)
            return false;

        Bounds allowed = currentRoute.RoamingBounds != null
            ? currentRoute.RoamingBounds.bounds
            : new Bounds(position, Vector3.zero);
        if (CurrentMode == FellowLabmateMode.Follow)
        {
            foreach (FellowLabmateNavigationArea2D area in
                FindObjectsByType<FellowLabmateNavigationArea2D>(
                    FindObjectsInactive.Include))
            {
                if (area != null &&
                    area.gameObject.scene == SceneManager.GetActiveScene())
                {
                    allowed = area.Bounds;
                    break;
                }
            }
        }

        Physics2D.SyncTransforms();
        Vector2 heading = (goal - position).normalized;
        Vector2 side = new Vector2(-heading.y, heading.x);
        Vector2 best = position;
        float bestScore = float.PositiveInfinity;
        float originalDistance = Vector2.Distance(position, goal);
        float[] steps = { 1.25f, 2.5f, 3.75f, 5f, 6.5f, 8f };
        float[] lateral = { 0f, -1.25f, 1.25f, -2.5f, 2.5f };
        foreach (float step in steps)
        {
            foreach (float shift in lateral)
            {
                Vector2 candidate = position + heading * step +
                    side * shift;
                ConsiderRecoveryCandidate(candidate, position, goal,
                    originalDistance, allowed, solid, ref best,
                    ref bestScore);
            }
        }
        ConsiderRecoveryCandidate(goal, position, goal,
            originalDistance, allowed, solid, ref best, ref bestScore);

        if (float.IsPositiveInfinity(bestScore))
            return false;

        follower.TeleportTo(best);
        if (CurrentMode == FellowLabmateMode.Roam && patrol != null)
            patrol.ResetAfterRelocation();
        else if (CurrentMode == FellowLabmateMode.Follow)
            follower.ResetTraversalProgress();
        return true;
    }

    private void ConsiderRecoveryCandidate(Vector2 candidate,
        Vector2 position, Vector2 goal, float originalDistance,
        Bounds allowed, Collider2D solid, ref Vector2 best,
        ref float bestScore)
    {
        Vector2 halfSize = solid.bounds.extents;
        if (candidate.x - halfSize.x < allowed.min.x ||
            candidate.x + halfSize.x > allowed.max.x ||
            candidate.y - halfSize.y < allowed.min.y ||
            candidate.y + halfSize.y > allowed.max.y ||
            Vector2.Distance(candidate, goal) > originalDistance - 0.9f)
            return;

        foreach (Collider2D overlap in Physics2D.OverlapBoxAll(candidate,
            (Vector2)solid.bounds.size + Vector2.one * 0.06f, 0f))
        {
            if (overlap != null && !overlap.isTrigger &&
                !overlap.transform.IsChildOf(transform))
                return;
        }

        float score = Vector2.Distance(position, candidate) +
            0.1f * Vector2.Distance(candidate, goal);
        if (score < bestScore)
        {
            best = candidate;
            bestScore = score;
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
