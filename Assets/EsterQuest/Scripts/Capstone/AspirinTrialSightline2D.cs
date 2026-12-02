using UnityEngine;

// Hides the lower work row while the player is at the first two stations.
// Approaching the eastern turn at station 3 reveals it without changing the
// camera zone, guide-wall collider, or the room's continuous walking space.
public sealed class AspirinTrialSightline2D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer cover;
    private PlayerController player;

    public static float CoverOpacity(Vector2 playerPosition)
    {
        if (playerPosition.y <= -0.7f) return 0f;
        return 1f - Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(12f, 22f, playerPosition.x));
    }

    public void Configure(SpriteRenderer visual)
    {
        cover = visual;
        Refresh();
    }

    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        if (cover == null) return;
        if (Application.isPlaying && player == null)
            player = FindAnyObjectByType<PlayerController>();
        float opacity = Application.isPlaying && player != null
            ? CoverOpacity(player.transform.position) : 0f;
        Color tint = cover.color;
        if (Mathf.Abs(tint.a - opacity) <= 0.001f) return;
        tint.a = opacity;
        cover.color = tint;
    }
}
