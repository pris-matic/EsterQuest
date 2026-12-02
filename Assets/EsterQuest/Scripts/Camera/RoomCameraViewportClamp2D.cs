using Unity.Cinemachine;
using UnityEngine;

// Runs after CinemachineBrain so the rendered viewport cannot expose an adjacent chamber.
[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(Camera))]
public sealed class RoomCameraViewportClamp2D : MonoBehaviour
{
    private Camera outputCamera;
    private RoomCameraZoneBinder binder;
    private Room6InteriorViewportLimit2D room6Limit;

    private void Awake() => outputCamera = GetComponent<Camera>();

    private void OnEnable()
    {
        CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
    }

    private void OnDisable()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
    }

    private void OnCameraUpdated(CinemachineBrain brain)
    {
        if (outputCamera == null) outputCamera = GetComponent<Camera>();
        if (brain != null && brain.OutputCamera == outputCamera)
            ClampNow();
    }

    // Also handles a frame where Cinemachine has not yet acquired its virtual camera.
    private void LateUpdate() => ClampNow();

    private void ClampNow()
    {
        if (outputCamera == null) outputCamera = GetComponent<Camera>();
        if (binder == null) binder = FindAnyObjectByType<RoomCameraZoneBinder>();
        if (binder == null || !outputCamera.orthographic) return;
        if (binder.CurrentZone == null) binder.EvaluatePlayerPosition();
        if (binder.CurrentZone == null) return;

        Collider2D shape = binder.CurrentZone.VisibleWallBounds;
        if (shape == null) return;
        Bounds bounds = shape.bounds;
        float halfHeight = outputCamera.orthographicSize;
        float halfWidth = halfHeight * outputCamera.aspect;
        const float wallInset = 0.2f;
        Vector3 position = transform.position;
        position.x = ClampAxis(position.x, bounds.min.x + wallInset,
            bounds.max.x - wallInset, halfWidth);
        position.y = ClampAxis(position.y, bounds.min.y + wallInset,
            bounds.max.y - wallInset, halfHeight);
        if (binder.CurrentZone.ZoneId == "application" &&
            !binder.IsTemporaryFraming && binder.TrackedPlayer != null)
        {
            if (room6Limit == null ||
                room6Limit.gameObject.scene != binder.CurrentZone.gameObject.scene)
                room6Limit = FindAnyObjectByType<Room6InteriorViewportLimit2D>();
            if (room6Limit != null)
            {
                Vector3 playerPosition = binder.TrackedPlayer.position;
                float fullRoomMinY = bounds.min.y + wallInset + halfHeight;
                position.y = Mathf.Max(position.y,
                    room6Limit.MinimumCameraY(playerPosition.x, playerPosition.y,
                        halfHeight, fullRoomMinY));
            }
        }
        transform.position = position;
    }

    private static float ClampAxis(float value, float min, float max, float halfExtent)
    {
        float lower = min + halfExtent;
        float upper = max - halfExtent;
        return lower > upper ? (min + max) * 0.5f : Mathf.Clamp(value, lower, upper);
    }
}
