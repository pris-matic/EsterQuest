using UnityEngine;

public sealed class Room4CarriedSampleCue2D : MonoBehaviour
{
    private GameObject badge;
    private static Sprite pixel;
    private void Awake()
    {
        if (pixel == null)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white); texture.Apply();
            pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        badge = new GameObject("CarriedCrudeSampleCue");
        badge.transform.SetParent(transform, false);
        badge.transform.localPosition = new Vector3(0.55f, 0.95f);
        var body = badge.AddComponent<SpriteRenderer>();
        body.sprite = pixel; body.color = new Color(0.86f, 0.73f, 0.32f);
        body.sortingOrder = 100;
        badge.transform.localScale = new Vector3(0.32f, 0.42f, 1f);
        Refresh();
    }
    private void LateUpdate() { Refresh(); }
    private void Refresh()
    {
        if (badge == null) return;
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        bool visible = progress != null && progress.State.room4CrudeState == Room4CrudeState.Carried;
        if (badge.activeSelf != visible) badge.SetActive(visible);
    }
}
