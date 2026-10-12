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
    public RoomCameraZone2D CurrentZone { get; private set; }
    private void Awake() { EnsureComponents(); }
    private void OnEnable()
    {
        EnsureComponents();
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        RebindActiveScene();
    }
    private void OnDisable() { SceneManager.activeSceneChanged -= OnActiveSceneChanged; }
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
    public void RebindActiveScene()
    {
        EnsureComponents(); boundScene = SceneManager.GetActiveScene();
        CurrentZone = null; confiner.BoundingShape2D = null;
        confiner.InvalidateBoundingShapeCache();
        EvaluatePlayerPosition();
    }
    public void EvaluatePlayerPosition()
    {
        EnsureComponents();
        Transform player = virtualCamera.Follow;
        if (player == null) return;
        Scene scene = SceneManager.GetActiveScene();
        Vector2 position = player.position;
        var matches = new List<RoomCameraZone2D>();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (RoomCameraZone2D zone in root.GetComponentsInChildren<RoomCameraZone2D>(true))
                if (zone.isActiveAndEnabled && zone.Contains(position)) matches.Add(zone);
        if (matches.Count > 1 && CurrentZone != null && matches.Contains(CurrentZone)) return;
        if (matches.Count != 1)
        {
            var names = matches.ConvertAll(item => item.ZoneId);
            names.Sort(System.StringComparer.Ordinal);
            string ids = matches.Count == 0 ? "none" : string.Join(", ", names);
            if (CurrentZone != null || matches.Count > 1)
                Debug.LogWarning($"Room camera scene {scene.name}, player {position}: matching zones {ids}.");
            CurrentZone = null;
            if (confiner.BoundingShape2D != null) { confiner.BoundingShape2D = null; confiner.InvalidateBoundingShapeCache(); }
            return;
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
        if (zone.VisibleWallBounds == null) return;
        float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
        if (aspect <= 0f) aspect = 16f / 9f;
        Bounds bounds = zone.VisibleWallBounds.bounds;
        float safeHeight = Mathf.Max(1f, bounds.size.y - 0.2f);
        float safeWidth = Mathf.Max(1f, bounds.size.x - 0.2f);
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
