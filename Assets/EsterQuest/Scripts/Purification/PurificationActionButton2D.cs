using System.Collections;
using UnityEngine;

internal enum PurificationActionButtonKind { Send, Look, Reset }

[DisallowMultipleComponent]
public sealed class PurificationActionButton2D : MonoBehaviour
{
    private const float PressDuration = 0.16f;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite idle;
    [SerializeField] private Sprite pressed;
    private Coroutine release;

    internal void Configure(SpriteRenderer renderer, Sprite unpressedSprite, Sprite pressedSprite)
    {
        visual = renderer;
        idle = unpressedSprite;
        pressed = pressedSprite;
        visual.sprite = idle;
    }

    internal static void Play(GameObject button)
    {
        if (!Application.isPlaying ||
            !button.TryGetComponent(out PurificationActionButton2D art) ||
            !art.isActiveAndEnabled || art.pressed == null) return;

        if (art.release != null) art.StopCoroutine(art.release);
        art.release = art.StartCoroutine(art.Press());
        GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
    }

    private IEnumerator Press()
    {
        visual.sprite = pressed;
        yield return new WaitForSecondsRealtime(PressDuration);
        visual.sprite = idle;
        release = null;
    }

    private void OnDisable()
    {
        if (release != null) StopCoroutine(release);
        release = null;
        if (visual != null) visual.sprite = idle;
    }
}
