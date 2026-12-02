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
    private Vector2 freeRoamTarget;
    private bool hasFreeRoamTarget;
    private float freeRoamWait;
    private string room6RoamStation = string.Empty;
    private Transform cachedRoom6Root;
    private SpriteRenderer[] cachedRoom6Stations;
    private int embeddedCheckTicks;
    private ChamberGateSeal2D room2Divider;
    private bool room2DividerAligned;
    private float room2DividerRepathTime;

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

        if (currentRoute != null && currentRoute.RoomId == "room6" &&
            CurrentMode == FellowLabmateMode.Roam)
        {
            string station = FindRoom6Station()?.name ?? string.Empty;
            if (station != room6RoamStation)
            {
                room6RoamStation = station;
                hasFreeRoamTarget = false;
                freeRoamWait = 0f;
            }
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
        if (TickRoom2DividerCrossing()) return;

        RecoverFromRoom4HeaterOverlap();
        if (++embeddedCheckTicks >= 10)
        {
            embeddedCheckTicks = 0;
            if (currentRoute != null &&
                !InFunctionalGroupHall &&
                currentRoute.gameObject.scene == SceneManager.GetActiveScene() &&
                follower != null && !follower.IsPausedForOwnDialogue &&
                InkDialogueController.Instance?.IsDialogueActive != true &&
                (SceneFlowManager.Instance == null ||
                 !SceneFlowManager.Instance.IsTransitioning) &&
                TryRecoverEmbedded(transform.position))
                ResetStallWatch();
        }
        if (CurrentMode == FellowLabmateMode.Roam &&
            navigator != null)
            TickFreeRoam();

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

    internal void RequestRoom2DividerCrossing(ChamberGateSeal2D divider)
    {
        if (room2Divider != null || navigator == null || follower == null) return;

        room2Divider = divider;
        room2DividerAligned = false;
        room2DividerRepathTime = 0f;
        follower.SetFollowing(false);
        navigator.SetSpeed(3.6f);
    }

    private bool TickRoom2DividerCrossing()
    {
        if (room2Divider == null) return false;
        var dividerScene = room2Divider.gameObject.scene;
        bool inDividerScene = dividerScene == SceneManager.GetActiveScene();
        if (!inDividerScene ||
            room2Divider.HasEnteredDestination(transform.position))
        {
            room2Divider = null;
            if (inDividerScene && room2DividerRepathTime > 0f)
                navigator.ScanForScene(dividerScene, force: true);
            navigator.SetSpeed(CurrentMode == FellowLabmateMode.Roam
                ? patrolSpeed : 3.6f);
            RefreshForCurrentLocation(false);
            return false;
        }

        if (follower.IsPausedForOwnDialogue)
        {
            navigator.SetMovementEnabled(false);
            return true;
        }

        // Approach the door from the middle of the aisle before asking for
        // an across-wall path. A direct path can hug the divider corner.
        if (room2Divider.IsAlignedToCross(transform.position))
            room2DividerAligned = true;
        if (room2DividerAligned && navigator.TryWalkStraightTo(room2Divider.ExitPoint, 3.6f))
            return true;
        if (!room2DividerAligned &&
            (navigator.TryWalkStraightTo(room2Divider.AlignWithDoor(transform.position), 3.6f) ||
             navigator.TryWalkStraightTo(room2Divider.AlignWithApproachAisle(transform.position), 3.6f)))
            return true;

        navigator.SetMovementEnabled(true);
        navigator.SetDestination(room2DividerAligned
            ? room2Divider.ExitPoint : room2Divider.ApproachPoint);
        if (Time.time >= room2DividerRepathTime)
        {
            room2DividerRepathTime = Time.time + 2f;
            navigator.ScanForScene(room2Divider.gameObject.scene, force: true, includeMovingNpcs: true);
        }
        return true;
    }

    private bool InFunctionalGroupHall => currentRoute != null &&
        currentRoute.gameObject.scene.name == "FunctionalGroupHall";

    private void RecoverFromRoom4HeaterOverlap()
    {
        if (currentRoute == null || currentRoute.RoomId != "room4" ||
            currentRoute.gameObject.scene != SceneManager.GetActiveScene() ||
            follower == null) return;
        Collider2D solid = GetComponent<Collider2D>();
        if (solid == null) return;
        Physics2D.SyncTransforms();
        foreach (ReactionSetupHeaterCarriage2D carriage in
            FindObjectsByType<ReactionSetupHeaterCarriage2D>(FindObjectsInactive.Exclude))
        {
            if (carriage.gameObject.scene != currentRoute.gameObject.scene) continue;
            Collider2D heater = carriage.GetComponent<Collider2D>();
            if (heater == null || !heater.enabled ||
                !solid.Distance(heater).isOverlapped) continue;

            Bounds rail = carriage.RailBounds != null
                ? carriage.RailBounds.bounds : heater.bounds;
            Vector2 origin = transform.position;
            Vector2 half = solid.bounds.extents;
            const float clearance = 0.15f;
            Vector2[] candidates = {
                new Vector2(origin.x, rail.min.y - half.y - clearance),
                new Vector2(rail.min.x - half.x - clearance, origin.y),
                new Vector2(rail.max.x + half.x + clearance, origin.y),
                new Vector2(origin.x, rail.max.y + half.y + clearance)
            };
            Bounds allowed = currentRoute.RoamingBounds != null
                ? currentRoute.RoamingBounds.bounds
                : new Bounds(origin, Vector3.zero);
            foreach (FellowLabmateNavigationArea2D area in
                FindObjectsByType<FellowLabmateNavigationArea2D>(FindObjectsInactive.Include))
                if (area.gameObject.scene == currentRoute.gameObject.scene)
                { allowed = area.Bounds; break; }
            Vector2 best = origin;
            float bestDistance = float.PositiveInfinity;
            foreach (Vector2 candidate in candidates)
            {
                if (candidate.x - half.x < allowed.min.x ||
                    candidate.x + half.x > allowed.max.x ||
                    candidate.y - half.y < allowed.min.y ||
                    candidate.y + half.y > allowed.max.y) continue;
                bool occupied = false;
                foreach (Collider2D overlap in Physics2D.OverlapBoxAll(candidate,
                    (Vector2)solid.bounds.size + Vector2.one * 0.06f, 0f))
                {
                    if (overlap == null || overlap.isTrigger ||
                        overlap.transform.IsChildOf(transform)) continue;
                    if (overlap.gameObject.scene != currentRoute.gameObject.scene &&
                        overlap.GetComponentInParent<PlayerController>() == null)
                        continue;
                    occupied = true;
                    break;
                }
                float distance = Vector2.Distance(origin, candidate);
                if (!occupied && distance < bestDistance)
                { best = candidate; bestDistance = distance; }
            }
            if (float.IsPositiveInfinity(bestDistance)) return;
            follower.TeleportTo(best);
            follower.ResetTraversalProgress();
            hasFreeRoamTarget = false;
            freeRoamWait = 0.1f;
            ResetStallWatch();
            Physics2D.SyncTransforms();
            return;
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

        if (currentRoute != selectedRoute)
        {
            ResetStallWatch();
            hasFreeRoamTarget = false;
            freeRoamWait = 0f;
        }
        currentRoute = selectedRoute;

        if (navigator != null)
        {
            bool rescanForCompletion =
                !activeSceneChanged &&
                CurrentMode != FellowLabmateMode.Follow &&
                boundProgression.IsLevelCleared(state.currentLevelId);
            bool rescanForRoom2Route = routeChangedWithinScene &&
                InFunctionalGroupHall;
            bool forceScan = rescanForCompletion || rescanForRoom2Route;
            if (follower != null && follower.IsPausedForOwnDialogue)
            {
                scanDeferredForDialogue = true;
                forceDeferredScan |= forceScan;
            }
            else
            {
                navigator.ScanForScene(
                    activeScene, forceScan || forceDeferredScan);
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

        // Room 6 is one continuous trial. Keep the companion near whichever
        // station the player is visiting, even before the final review.
        ApplyMode(currentRoute.RoomId == "room6"
            ? FellowLabmateMode.Roam
            : ResolveMode(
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
        {
            ResetStallWatch();
            hasFreeRoamTarget = false;
            freeRoamWait = 0f;
        }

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

            follower.SetFollowing(mode == FellowLabmateMode.Follow &&
                room2Divider == null);
        }

        if (patrol != null)
        {
            if (mode == FellowLabmateMode.Roam && currentRoute != null &&
                navigator == null)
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
            if (movementModeChanged)
                navigator.SetSpeed(mode == FellowLabmateMode.Roam
                    ? patrolSpeed : 3.6f);
            bool usePathfinding =
                mode == FellowLabmateMode.Roam ||
                mode == FellowLabmateMode.TravelToRoute ||
                mode == FellowLabmateMode.Follow;
            navigator.SetMovementEnabled(
                usePathfinding &&
                (follower == null || !follower.IsPausedForOwnDialogue));
        }
    }

    private void TickFreeRoam()
    {
        if (currentRoute == null ||
            currentRoute.gameObject.scene != SceneManager.GetActiveScene() ||
            follower == null || follower.IsPausedForOwnDialogue ||
            (InkDialogueController.Instance != null &&
             InkDialogueController.Instance.IsDialogueActive) ||
            (SceneFlowManager.Instance != null &&
             SceneFlowManager.Instance.IsTransitioning))
        {
            navigator.SetMovementEnabled(false);
            return;
        }

        if (!navigator.HasCurrentSceneGraph)
        {
            navigator.SetMovementEnabled(false);
            return;
        }

        navigator.SetMovementEnabled(true);
        if (hasFreeRoamTarget &&
            Vector2.Distance(transform.position, freeRoamTarget) < 0.65f)
        {
            hasFreeRoamTarget = false;
            freeRoamWait = Random.Range(0.5f, 1.3f);
        }

        if (!hasFreeRoamTarget)
        {
            freeRoamWait -= Time.fixedDeltaTime;
            if (freeRoamWait > 0f || !TryChooseFreeRoamTarget(out freeRoamTarget))
            {
                navigator.SetDestination(transform.position);
                return;
            }
            hasFreeRoamTarget = true;
        }

        navigator.SetDestination(freeRoamTarget);
    }

    private bool TryChooseFreeRoamTarget(out Vector2 target)
    {
        target = transform.position;
        Collider2D zone = FindRoamZone();
        Collider2D solid = GetComponent<Collider2D>();
        if (zone == null || solid == null)
            return false;

        Bounds bounds = zone.bounds;
        if (currentRoute.RoomId == "room6" &&
            TryGetRoom6StationBounds(out Bounds stationBounds))
            bounds = stationBounds;
        Vector2 halfSize = solid.bounds.extents;
        float minX = bounds.min.x + halfSize.x + 0.1f;
        float maxX = bounds.max.x - halfSize.x - 0.1f;
        float minY = bounds.min.y + halfSize.y + 0.1f;
        float maxY = bounds.max.y - halfSize.y - 0.1f;
        if (minX >= maxX || minY >= maxY)
            return false;

        InteractableObject[] controls = FindObjectsByType<InteractableObject>(
            FindObjectsInactive.Exclude);
        Physics2D.SyncTransforms();
        for (int attempt = 0; attempt < 32; attempt++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(minX, maxX), Random.Range(minY, maxY));
            if (!zone.OverlapPoint(candidate) ||
                Vector2.Distance(transform.position, candidate) < 2f ||
                !IsRoamTargetClearOfActivity(candidate, controls) ||
                !navigator.IsReachable(transform.position, candidate))
                continue;

            bool blocked = false;
            foreach (Collider2D overlap in Physics2D.OverlapBoxAll(
                candidate, (Vector2)solid.bounds.size +
                Vector2.one * 0.1f, 0f))
            {
                if (overlap != null && !overlap.isTrigger &&
                    !overlap.transform.IsChildOf(transform))
                {
                    blocked = true;
                    break;
                }
            }

            if (!blocked)
            {
                target = candidate;
                return true;
            }
        }
        return false;
    }

    private bool IsRoamTargetClearOfActivity(Vector2 candidate,
        InteractableObject[] controls)
    {
        if (player != null &&
            ((Vector2)player.position - candidate).sqrMagnitude < 2.2f * 2.2f)
            return false;
        if (controls == null) return true;
        foreach (InteractableObject control in controls)
        {
            if (control == null || !control.isActiveAndEnabled ||
                control.transform.IsChildOf(transform) ||
                currentRoute != null &&
                control.gameObject.scene != currentRoute.gameObject.scene)
                continue;
            foreach (Collider2D reach in control.GetComponentsInChildren<Collider2D>())
                if (reach != null && reach.enabled &&
                    reach.bounds.SqrDistance(candidate) < 0.9f * 0.9f)
                    return false;
        }
        return true;
    }

    private bool TryGetRoom6StationBounds(out Bounds bounds)
    {
        SpriteRenderer station = FindRoom6Station();
        bounds = station != null ? station.bounds : default;
        return station != null;
    }

    private SpriteRenderer FindRoom6Station()
    {
        if (player == null || currentRoute == null ||
            currentRoute.RoomId != "room6") return null;
        Transform stationRoot = currentRoute.transform.root
            .Find("Room6_ConnectedTrial");
        if (stationRoot == null) return null;
        if (cachedRoom6Root != stationRoot ||
            cachedRoom6Stations == null ||
            cachedRoom6Stations.Length != 6 ||
            cachedRoom6Stations[0] == null)
        {
            cachedRoom6Root = stationRoot;
            cachedRoom6Stations = new SpriteRenderer[6];
            for (int index = 0; index < 6; index++)
                cachedRoom6Stations[index] = stationRoot
                    .Find("Station" + (index + 1) + "Area")
                    ?.GetComponent<SpriteRenderer>();
        }
        SpriteRenderer nearest = null;
        float best = float.PositiveInfinity;
        foreach (SpriteRenderer candidate in cachedRoom6Stations)
        {
            if (candidate == null) continue;
            float distance = candidate.bounds.SqrDistance(player.position);
            if (distance >= best) continue;
            nearest = candidate;
            best = distance;
        }
        return nearest;
    }

    private Collider2D FindRoamZone()
    {
        if (currentRoute == null)
            return null;

        string expectedId = RoamZoneIdForLevel(
            currentRoute.RoomId, currentRoute.LevelId);
        RoomCameraZone2D entryZone = null;
        foreach (RoomCameraZone2D zone in
            FindObjectsByType<RoomCameraZone2D>(FindObjectsInactive.Include))
        {
            if (zone == null || zone.gameObject.scene !=
                SceneManager.GetActiveScene())
                continue;
            if (zone.ZoneId == expectedId)
                return zone.ActivationRegion;
            if (currentRoute.CompanionEntry != null &&
                zone.Contains(currentRoute.CompanionEntry.position))
                entryZone = zone;
        }
        return entryZone != null ? entryZone.ActivationRegion :
            currentRoute.RoamingBounds;
    }

    public static string RoamZoneIdForLevel(string roomId, string levelId)
    {
        if (roomId == "room1") return "hub";
        if (roomId == "room6") return "application";
        int separator = levelId != null ?
            levelId.LastIndexOf("level", System.StringComparison.Ordinal) : -1;
        if (separator < 0 || string.IsNullOrEmpty(roomId))
            return string.Empty;
        string index = levelId.Substring(separator + 5);
        if ((roomId == "room3" || roomId == "room4") && index == "0")
            index = "1";
        return $"{roomId}_{index}";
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
            if (navigator != null)
            {
                if (!hasFreeRoamTarget)
                {
                    ResetStallWatch();
                    return;
                }
                goal = freeRoamTarget;
            }
            else if (patrol == null || !patrol.enabled || !patrol.HasWaypoint)
            {
                ResetStallWatch();
                return;
            }
            else goal = patrol.CurrentWaypoint;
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
            navigator == null &&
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

        if (!InFunctionalGroupHall && TryRecoverEmbedded(position))
        {
            ResetStallWatch();
            return;
        }

        // Room 4 apparatus can be pushed after the room graph was scanned.
        // Refresh it before choosing a new path around the moved collider.
        if (navigator != null && navigator.HasCurrentSceneGraph)
            navigator.ScanForScene(SceneManager.GetActiveScene(), true);

        if (CurrentMode == FellowLabmateMode.Roam && navigator != null)
        {
            // A temporary actor can block a route. Pick a different safe
            // destination rather than moving the labmate through the room.
            hasFreeRoamTarget = false;
            freeRoamWait = 0.1f;
        }
        else if (!InFunctionalGroupHall &&
                 (CurrentMode != FellowLabmateMode.Follow ||
                  currentRoute.RoomId != "room6"))
            TryRecoverNearGoal(position, goal);
        // The Room 6 guide wall separates two long rows. A forward recovery
        // teleport can cross it; the rescanned A* path must use the east turn.
        ResetStallWatch();
    }

    private bool TryRecoverEmbedded(Vector2 origin)
    {
        Collider2D solid = GetComponent<Collider2D>();
        if (solid == null || follower == null) return false;
        Physics2D.SyncTransforms();
        bool embedded = false;
        foreach (Collider2D collider in Physics2D.OverlapBoxAll(origin,
            (Vector2)solid.bounds.size * 0.9f, 0f))
        {
            if (collider == null || collider.isTrigger ||
                collider.transform.IsChildOf(transform) ||
                collider.GetComponentInParent<PlayerController>() != null ||
                collider.GetComponentInParent<FellowLabmateDirector2D>() != null)
                continue;
            embedded = true;
            break;
        }
        if (!embedded) return false;

        Bounds allowed = currentRoute.RoamingBounds != null
            ? currentRoute.RoamingBounds.bounds
            : new Bounds(origin, Vector3.zero);
        foreach (FellowLabmateNavigationArea2D area in
            FindObjectsByType<FellowLabmateNavigationArea2D>(
                FindObjectsInactive.Include))
            if (area.gameObject.scene == SceneManager.GetActiveScene())
            { allowed = area.Bounds; break; }
        Vector2 half = solid.bounds.extents;
        // A newly guarded conveyor can cover many world units. The nearby
        // rings handle ordinary collisions; larger rings release an actor
        // whose previous position has become deep inside new apparatus.
        float[] recoveryRadii = { 0.8f, 1.6f, 2.4f, 3.2f, 4.8f,
            6.4f, 8f, 10f, 12f, 14f, 16f };
        foreach (float radius in recoveryRadii)
            for (int step = 0; step < 16; step++)
            {
                float angle = step * Mathf.PI / 8f;
                Vector2 candidate = origin + new Vector2(
                    Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (candidate.x - half.x < allowed.min.x ||
                    candidate.x + half.x > allowed.max.x ||
                    candidate.y - half.y < allowed.min.y ||
                    candidate.y + half.y > allowed.max.y) continue;
                // Keep recovery on the same side of Room 6's guide wall.
                if (currentRoute.RoomId == "room6" && origin.x < 36f &&
                    (origin.y > -1.1f) != (candidate.y > -1.1f))
                    continue;
                bool blocked = false;
                foreach (Collider2D other in Physics2D.OverlapBoxAll(candidate,
                    (Vector2)solid.bounds.size + Vector2.one * 0.08f, 0f))
                    if (other != null && !other.isTrigger &&
                        !other.transform.IsChildOf(transform))
                    { blocked = true; break; }
                if (blocked) continue;
                follower.TeleportTo(candidate);
                hasFreeRoamTarget = false;
                follower.ResetTraversalProgress();
                return true;
            }
        return false;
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
