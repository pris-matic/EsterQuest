using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Keeps the player's room camera on the apparatus while a Room 5 run is shown.
// The ordinary camera remains responsible for choosing and confining the bay.
[RequireComponent(typeof(RoomCameraZoneBinder))]
public sealed class Room5ProcessCamera2D : MonoBehaviour
{
    private enum ViewMode { None, Playback, Overview }

    private const float FocusSeconds = 0.45f;
    private const float ProcessPadding = 0.75f;
    private const float WallInset = 0.2f;

    private RoomCameraZoneBinder binder;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private InteractionUI overviewPrompt;
    private RoomCameraZone2D startingZone;
    private Transform bay;
    private Coroutine focusMotion;
    private ViewMode mode;
    private Scene activeScene;
    private int openedFrame;

    public bool IsBusy => mode != ViewMode.None;
    public bool IsOverview => mode == ViewMode.Overview;

    public static Room5ProcessCamera2D FindOrCreate()
    {
        if (!Application.isPlaying) return null;
        var roomBinder = FindAnyObjectByType<RoomCameraZoneBinder>();
        if (roomBinder == null || !roomBinder.isActiveAndEnabled) return null;
        return roomBinder.GetComponent<Room5ProcessCamera2D>() ??
            roomBinder.gameObject.AddComponent<Room5ProcessCamera2D>();
    }

    public bool BeginPlayback(Transform processBay) => Begin(processBay, ViewMode.Playback);

    public bool BeginOverview(Transform processBay) => Begin(processBay, ViewMode.Overview);

    public void EndPlayback()
    {
        if (mode == ViewMode.Playback) Cancel();
    }

    public void EndOverview()
    {
        if (mode == ViewMode.Overview) Cancel();
    }

    public void Cancel()
    {
        if (mode == ViewMode.None) return;
        if (overviewPrompt != null) overviewPrompt.HideOverviewPrompt();
        overviewPrompt = null;
        if (focusMotion != null) StopCoroutine(focusMotion);
        focusMotion = null;
        if (binder != null) binder.EndTemporaryFraming();
        if (player != null) player.SetMovementLocked(this, false);
        if (interactor != null) interactor.SetInteractionLocked(this, false);
        mode = ViewMode.None;
        bay = null;
        startingZone = null;
        player = null;
        interactor = null;
    }

    private void Awake() => binder = GetComponent<RoomCameraZoneBinder>();

    private void OnEnable() => SceneManager.activeSceneChanged += OnActiveSceneChanged;

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        Cancel();
    }

    private void OnDestroy() => Cancel();

    private void OnActiveSceneChanged(Scene previous, Scene next) => Cancel();

    private void Update()
    {
        if (mode == ViewMode.None) return;
        if (bay == null || player == null || interactor == null ||
            binder == null || !binder.isActiveAndEnabled ||
            SceneManager.GetActiveScene().handle != activeScene.handle ||
            binder.CurrentZone != startingZone)
        {
            Cancel();
            return;
        }
        if (mode != ViewMode.Overview || Time.frameCount == openedFrame) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            EndOverview();
    }

    private bool Begin(Transform processBay, ViewMode nextMode)
    {
        if (mode != ViewMode.None || processBay == null ||
            processBay.gameObject.scene.handle != SceneManager.GetActiveScene().handle)
            return false;
        if (binder == null) binder = GetComponent<RoomCameraZoneBinder>();
        if (binder == null || !binder.isActiveAndEnabled)
            return false;
        Camera output = Camera.main;
        if (output == null || !output.isActiveAndEnabled || !output.orthographic)
            return false;
        binder.EvaluatePlayerPosition();
        if (binder.CurrentZone == null) return false;
        PlayerController foundPlayer = FindAnyObjectByType<PlayerController>();
        PlayerInteractor2D foundInteractor = foundPlayer != null
            ? foundPlayer.GetComponentInChildren<PlayerInteractor2D>() : null;
        if (foundPlayer == null || foundInteractor == null ||
            !foundPlayer.isActiveAndEnabled || !foundInteractor.isActiveAndEnabled)
            return false;
        float aspect = output.aspect;
        if (aspect <= 0f) aspect = 16f / 9f;
        RoomCameraZone2D zone = binder.CurrentZone;
        if (!TryCalculateFrame(processBay, zone, aspect,
                binder.CurrentOrthographicSize, out Vector2 center, out float size))
            return false;
        if (!zone.Contains(center) || !binder.BeginTemporaryFraming()) return false;

        player = foundPlayer;
        interactor = foundInteractor;
        bay = processBay;
        startingZone = zone;
        activeScene = SceneManager.GetActiveScene();
        openedFrame = Time.frameCount;
        mode = nextMode;
        player.SetMovementLocked(this, true);
        interactor.SetInteractionLocked(this, true);
        if (nextMode == ViewMode.Overview)
        {
            overviewPrompt = FindAnyObjectByType<InteractionUI>();
            if (overviewPrompt != null) overviewPrompt.ShowOverviewPrompt("PROCESS VIEW");
        }
        if (Application.isPlaying)
            focusMotion = StartCoroutine(EaseToFrame((Vector2)player.transform.position,
                binder.CurrentOrthographicSize, center, size));
        else binder.SetTemporaryFraming(center, size);
        return true;
    }

    private IEnumerator EaseToFrame(Vector2 from, float startSize, Vector2 target, float targetSize)
    {
        float elapsed = 0f;
        while (elapsed < FocusSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / FocusSeconds));
            binder.SetTemporaryFraming(Vector2.Lerp(from, target, t),
                Mathf.Lerp(startSize, targetSize, t));
            yield return null;
        }
        binder.SetTemporaryFraming(target, targetSize);
        focusMotion = null;
    }

    private static bool TryCalculateFrame(Transform processBay, RoomCameraZone2D zone,
        float aspect, float normalSize, out Vector2 center, out float size)
    {
        center = default;
        size = 0f;
        if (zone.VisibleWallBounds == null) return false;
        float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
        foreach (PurificationConveyorSegment2D segment in
                 processBay.GetComponentsInChildren<PurificationConveyorSegment2D>(true))
        {
            foreach (Vector2 point in segment.Waypoints)
            {
                minX = Mathf.Min(minX, point.x);
                minY = Mathf.Min(minY, point.y);
                maxX = Mathf.Max(maxX, point.x);
                maxY = Mathf.Max(maxY, point.y);
            }
        }
        foreach (SpriteRenderer art in processBay.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!IsProcessArt(art.transform, processBay)) continue;
            Bounds bounds = art.bounds;
            minX = Mathf.Min(minX, bounds.min.x);
            minY = Mathf.Min(minY, bounds.min.y);
            maxX = Mathf.Max(maxX, bounds.max.x);
            maxY = Mathf.Max(maxY, bounds.max.y);
        }
        if (float.IsInfinity(minX)) return false;

        Bounds walls = zone.VisibleWallBounds.bounds;
        float maxSize = Mathf.Min((walls.size.y - 2f * WallInset) * 0.5f,
            (walls.size.x - 2f * WallInset) / (2f * aspect));
        if (maxSize <= 0f) return false;
        float requiredHeight = (maxY - minY + 2f * ProcessPadding) * 0.5f;
        float requiredWidth = (maxX - minX + 2f * ProcessPadding) / (2f * aspect);
        size = Mathf.Min(maxSize, Mathf.Max(normalSize + 0.45f,
            Mathf.Max(requiredHeight, requiredWidth)));
        float halfWidth = size * aspect;
        center = new Vector2(
            ClampToWalls((minX + maxX) * 0.5f, walls.min.x, walls.max.x, halfWidth),
            ClampToWalls((minY + maxY) * 0.5f, walls.min.y, walls.max.y, size));
        return true;
    }

    private static bool IsProcessArt(Transform item, Transform bay)
    {
        for (Transform current = item; current != null && current != bay;
             current = current.parent)
            if (current.name == "EquipmentArtSlot" || current.name == "VesselArtSlot" ||
                current.name == "SampleArtSlot" || current.name == "BenchVisual")
                return true;
        return false;
    }

    private static float ClampToWalls(float value, float min, float max, float halfExtent)
    {
        float lower = min + WallInset + halfExtent;
        float upper = max - WallInset - halfExtent;
        return lower > upper ? (min + max) * 0.5f : Mathf.Clamp(value, lower, upper);
    }
}
