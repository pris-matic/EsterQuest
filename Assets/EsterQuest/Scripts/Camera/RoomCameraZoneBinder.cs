using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(CinemachineCamera))]
[RequireComponent(typeof(CinemachineConfiner2D))]
public sealed class RoomCameraZoneBinder : MonoBehaviour
{
    private CinemachineCamera virtualCamera;
    private CinemachineConfiner2D confiner;
    private Scene boundScene;
    private float lastAspect = -1f;
    private Transform originalFollow;
    private Transform temporaryFocus;
    private RoomCameraZone2D framingZone;
    private float originalOrthographicSize;
    private bool temporaryFraming;
    public RoomCameraZone2D CurrentZone { get; private set; }
    public bool IsTemporaryFraming => temporaryFraming;
    public Transform TrackedPlayer => temporaryFraming ? originalFollow :
        virtualCamera != null ? virtualCamera.Follow : null;
    public float CurrentOrthographicSize
    {
        get { EnsureComponents(); return virtualCamera.Lens.OrthographicSize; }
    }
    private void Awake() { EnsureComponents(); }
    private void OnEnable()
    {
        EnsureComponents();
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        RebindActiveScene();
    }
    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        EndTemporaryFraming();
    }
    private void LateUpdate()
    {
        if (boundScene.handle != SceneManager.GetActiveScene().handle) RebindActiveScene();
        else EvaluatePlayerPosition();
        if (CurrentZone != null)
        {
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            if (Mathf.Abs(aspect - lastAspect) > 0.001f) ApplyLens(CurrentZone);
        }
    }
    private void OnActiveSceneChanged(Scene previous, Scene next) { RebindActiveScene(); }
    public bool BeginTemporaryFraming()
    {
        EnsureComponents();
        if (temporaryFraming || virtualCamera.Follow == null || CurrentZone == null)
            return false;
        originalFollow = virtualCamera.Follow;
        originalOrthographicSize = virtualCamera.Lens.OrthographicSize;
        framingZone = CurrentZone;
        var focus = new GameObject("Room 5 process camera focus");
        temporaryFocus = focus.transform;
        temporaryFocus.SetParent(transform.parent, true);
        temporaryFocus.position = originalFollow.position;
        temporaryFraming = true;
        virtualCamera.Follow = temporaryFocus;
        virtualCamera.PreviousStateIsValid = false;
        return true;
    }

    public void SetTemporaryFraming(Vector2 center, float orthographicSize)
    {
        if (!temporaryFraming || temporaryFocus == null || orthographicSize <= 0f) return;
        temporaryFocus.position = new Vector3(center.x, center.y, originalFollow.position.z);
        var lens = virtualCamera.Lens;
        if (Mathf.Abs(lens.OrthographicSize - orthographicSize) <= 0.001f) return;
        lens.OrthographicSize = orthographicSize;
        virtualCamera.Lens = lens;
        confiner.InvalidateLensCache();
    }

    public void EndTemporaryFraming()
    {
        if (!temporaryFraming) return;
        EnsureComponents();
        virtualCamera.Follow = originalFollow;
        var lens = virtualCamera.Lens;
        lens.OrthographicSize = originalOrthographicSize;
        virtualCamera.Lens = lens;
        confiner.InvalidateLensCache();
        virtualCamera.PreviousStateIsValid = false;
        if (temporaryFocus != null)
        {
            if (Application.isPlaying) Destroy(temporaryFocus.gameObject);
            else DestroyImmediate(temporaryFocus.gameObject);
        }
        temporaryFocus = null;
        originalFollow = null;
        temporaryFraming = false;
        if (CurrentZone != framingZone ||
            Mathf.Abs((Camera.main != null ? Camera.main.aspect : 16f / 9f) - lastAspect) > 0.001f)
            ApplyLens(CurrentZone);
        framingZone = null;
    }
    public void RebindActiveScene()
    {
        EnsureComponents(); boundScene = SceneManager.GetActiveScene();
        CurrentZone = null; confiner.BoundingShape2D = null;
        confiner.InvalidateBoundingShapeCache();
        AlignVisibleBoundsToWallArt(boundScene);
        EvaluatePlayerPosition();
    }

    // The camera zones describe the puzzle dividers, but their outer numbers
    // must follow the wall art. The room wall atlas can extend beyond the floor
    // after an art/layout pass, so floor-derived camera bounds become stale.
    public static void AlignVisibleBoundsToWallArt(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        SpriteRenderer floor = null;
        var corners = new List<SpriteRenderer>(4);
        var zones = new List<RoomCameraZone2D>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (SpriteRenderer art in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (art.name == "Floor_Tiled" || art.name == "FloorPattern")
                    floor = art;
                else if (art.name == "WallRun_Corner_NW" ||
                    art.name == "WallRun_Corner_NE" ||
                    art.name == "WallRun_Corner_SW" ||
                    art.name == "WallRun_Corner_SE")
                    corners.Add(art);
            }
            zones.AddRange(root.GetComponentsInChildren<RoomCameraZone2D>(true));
        }
        if (floor == null || corners.Count != 4) return;
        Bounds outer = corners[0].bounds;
        for (int index = 1; index < corners.Count; index++)
            outer.Encapsulate(corners[index].bounds);
        Bounds floorBounds = floor.bounds;

        // The output camera's final clamp adds 0.2 units on every side.
        // Extending the collider 0.17 units past the art leaves the viewport
        // 0.03 units inside its outermost pixel at a camera stop.
        const float cameraColliderOffset = 0.17f;
        // Room 1 deliberately includes its taller north wall in the
        // activation region; its edge is 2.75 units past the floor edge.
        const float outerEdgeTolerance = 3f;
        foreach (RoomCameraZone2D zone in zones)
        {
            if (zone.ActivationRegion == null || zone.VisibleWallBounds == null)
                continue;
            Bounds activation = zone.ActivationRegion.bounds;
            PolygonCollider2D visible = zone.VisibleWallBounds;
            Bounds current = visible.bounds;
            float left = current.min.x, right = current.max.x;
            float bottom = current.min.y, top = current.max.y;
            if (Mathf.Abs(activation.min.x - floorBounds.min.x) <= outerEdgeTolerance)
                left = outer.min.x - cameraColliderOffset;
            if (Mathf.Abs(activation.max.x - floorBounds.max.x) <= outerEdgeTolerance)
                right = outer.max.x + cameraColliderOffset;
            if (Mathf.Abs(activation.min.y - floorBounds.min.y) <= outerEdgeTolerance)
                bottom = outer.min.y - cameraColliderOffset;
            if (Mathf.Abs(activation.max.y - floorBounds.max.y) <= outerEdgeTolerance)
                top = outer.max.y + cameraColliderOffset;
            if (left >= right || bottom >= top) continue;
            visible.points = new[] {
                (Vector2)visible.transform.InverseTransformPoint(new Vector3(left, bottom, 0f)),
                (Vector2)visible.transform.InverseTransformPoint(new Vector3(left, top, 0f)),
                (Vector2)visible.transform.InverseTransformPoint(new Vector3(right, top, 0f)),
                (Vector2)visible.transform.InverseTransformPoint(new Vector3(right, bottom, 0f))
            };
        }
        Physics2D.SyncTransforms();
    }
    public void EvaluatePlayerPosition()
    {
        EnsureComponents();
        Transform player = temporaryFraming ? originalFollow : virtualCamera.Follow;
        if (player == null) return;
        Scene scene = SceneManager.GetActiveScene();
        Vector2 position = player.position;
        var matches = new List<RoomCameraZone2D>();
        var available = new List<RoomCameraZone2D>();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (RoomCameraZone2D zone in root.GetComponentsInChildren<RoomCameraZone2D>(true))
                if (zone.isActiveAndEnabled && zone.ActivationRegion != null &&
                    zone.VisibleWallBounds != null)
                {
                    available.Add(zone);
                    if (zone.Contains(position)) matches.Add(zone);
                }
        if (matches.Count > 1 && CurrentZone != null && matches.Contains(CurrentZone)) return;
        if (matches.Count == 0)
        {
            // Door thresholds can lie between two activation colliders for a
            // frame. Preserve the last chamber's walls until a new zone is
            // reached. RebindActiveScene clears this state on scene changes.
            if (CurrentZone != null && CurrentZone.gameObject.scene.handle == scene.handle)
                return;
            // Scene loading may briefly place the player in that gap before
            // the destination spawn is applied. Bind to the nearest chamber
            // instead of leaving the output camera unconfined.
            if (available.Count == 0) return;
            RoomCameraZone2D nearest = available[0];
            float nearestDistance = float.PositiveInfinity;
            foreach (RoomCameraZone2D candidate in available)
            {
                Bounds bounds = candidate.ActivationRegion.bounds;
                Vector2 closest = new Vector2(
                    Mathf.Clamp(position.x, bounds.min.x, bounds.max.x),
                    Mathf.Clamp(position.y, bounds.min.y, bounds.max.y));
                float distance = ((Vector2)position - closest).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            matches.Add(nearest);
        }
        RoomCameraZone2D selected = matches[0];
        if (selected == CurrentZone) return;
        CurrentZone = selected;
        confiner.BoundingShape2D = selected.VisibleWallBounds;
        confiner.Damping = 0f; confiner.SlowingDistance = 0f;
        confiner.InvalidateBoundingShapeCache();
        ApplyLens(selected);
        virtualCamera.PreviousStateIsValid = false;
    }
    private void ApplyLens(RoomCameraZone2D zone)
    {
        if (temporaryFraming || zone == null || zone.VisibleWallBounds == null) return;
        float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
        if (aspect <= 0f) aspect = 16f / 9f;
        Bounds bounds = zone.VisibleWallBounds.bounds;
        // RoomCameraViewportClamp2D reserves 0.2 on each edge, so the lens
        // must fit inside the same inset rectangle at the narrowest bay.
        float safeHeight = Mathf.Max(1f, bounds.size.y - 0.4f);
        float safeWidth = Mathf.Max(1f, bounds.size.x - 0.4f);
        float size = Mathf.Min(6.5f, safeHeight / 2f, safeWidth / (2f * aspect));
        var lens = virtualCamera.Lens;
        if (Mathf.Abs(lens.OrthographicSize - size) > 0.001f)
        { lens.OrthographicSize = size; virtualCamera.Lens = lens; confiner.InvalidateLensCache(); }
        lastAspect = aspect;
    }
    private void EnsureComponents()
    {
        if (virtualCamera == null) virtualCamera = GetComponent<CinemachineCamera>();
        if (confiner == null) confiner = GetComponent<CinemachineConfiner2D>();
    }
}
