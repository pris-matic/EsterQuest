using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Framing is a temporary view on the same camera, matching Room 5's SEND/VIEW controls.
public sealed class AspirinTrialProcessCamera2D : MonoBehaviour
{
    [SerializeField] private Vector2 processCenter;
    [SerializeField] private Vector2 processSize;
    private RoomCameraZoneBinder binder;
    private RoomCameraZone2D zone;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private InteractionUI overviewPrompt;
    private Coroutine zoom;
    private bool overview;
    private bool busy;
    private int openedFrame;
    private Scene openedScene;
    public bool IsBusy => busy;
    public bool IsOverview => busy && overview;

    public void Configure(Vector2 center, Vector2 size)
    {
        processCenter = center; processSize = size;
    }
    public bool BeginOverview() => Begin(true);
    public bool BeginPlayback() => Begin(false);
    public void EndOverview() { if (overview) Cancel(); }
    public void EndPlayback() { if (!overview) Cancel(); }

    private bool Begin(bool asOverview)
    {
        if (busy || gameObject.scene.handle != SceneManager.GetActiveScene().handle)
            return false;
        binder = FindAnyObjectByType<RoomCameraZoneBinder>();
        Camera output = Camera.main;
        player = FindAnyObjectByType<PlayerController>();
        interactor = player != null ? player.GetComponentInChildren<PlayerInteractor2D>() : null;
        if (binder == null || output == null || !output.orthographic ||
            player == null || interactor == null) return false;
        binder.EvaluatePlayerPosition();
        zone = binder.CurrentZone;
        if (zone == null || zone.VisibleWallBounds == null) return false;
        Bounds bounds = zone.VisibleWallBounds.bounds;
        float aspect = output.aspect > 0f ? output.aspect : 16f / 9f;
        float requiredSize = Mathf.Max(processSize.y * 0.5f + 0.7f,
            (processSize.x + 1.4f) / (2f * aspect));
        float maxSize = Mathf.Min((bounds.size.y - 0.4f) * 0.5f,
            (bounds.size.x - 0.4f) / (2f * aspect));
        float targetSize = Mathf.Min(requiredSize, maxSize);
        Vector2 center = new Vector2(
            Mathf.Clamp(processCenter.x, bounds.min.x + targetSize * aspect,
                bounds.max.x - targetSize * aspect),
            Mathf.Clamp(processCenter.y, bounds.min.y + targetSize,
                bounds.max.y - targetSize));
        if (!binder.BeginTemporaryFraming()) return false;
        openedScene = SceneManager.GetActiveScene();
        busy = true; overview = asOverview; openedFrame = Time.frameCount;
        player.SetMovementLocked(this, true);
        interactor.SetInteractionLocked(this, true);
        if (asOverview)
        {
            overviewPrompt = FindAnyObjectByType<InteractionUI>();
            if (overviewPrompt != null) overviewPrompt.ShowOverviewPrompt("TRIAL VIEW");
        }
        if (Application.isPlaying)
            zoom = StartCoroutine(Ease((Vector2)player.transform.position,
                binder.CurrentOrthographicSize, center, targetSize));
        else binder.SetTemporaryFraming(center, targetSize);
        return true;
    }

    private IEnumerator Ease(Vector2 start, float startSize, Vector2 target, float size)
    {
        float elapsed = 0f;
        while (elapsed < 0.45f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.45f));
            binder.SetTemporaryFraming(Vector2.Lerp(start, target, t),
                Mathf.Lerp(startSize, size, t));
            yield return null;
        }
        binder.SetTemporaryFraming(target, size);
        zoom = null;
    }
    private void Update()
    {
        if (!busy) return;
        if (binder == null || player == null || interactor == null ||
            SceneManager.GetActiveScene().handle != openedScene.handle ||
            binder.CurrentZone != zone)
        {
            Cancel(); return;
        }
        if (!overview || Time.frameCount == openedFrame) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.eKey.wasPressedThisFrame ||
            keyboard.escapeKey.wasPressedThisFrame)) EndOverview();
    }
    public void Cancel()
    {
        if (!busy) return;
        if (overviewPrompt != null) overviewPrompt.HideOverviewPrompt();
        overviewPrompt = null;
        if (zoom != null) StopCoroutine(zoom);
        zoom = null;
        binder?.EndTemporaryFraming();
        player?.SetMovementLocked(this, false);
        interactor?.SetInteractionLocked(this, false);
        interactor?.SuppressInteractionForCurrentFrame();
        busy = false; overview = false;
        zone = null; player = null; interactor = null; binder = null;
    }
    private void OnDisable() => Cancel();
    private void OnDestroy() => Cancel();
}
