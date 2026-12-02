using UnityEngine;

// World displacement, rather than input, determines audible steps.
public sealed class PlayerFootstepAudio : MonoBehaviour
{
    [SerializeField] private float stepDistance = 0.55f;
    private Vector3 previousPosition;
    private float distanceSinceStep;

    private void OnEnable() { previousPosition = transform.position; distanceSinceStep = 0f; }

    private void Update()
    {
        Vector3 position = transform.position;
        float distance = Vector2.Distance(previousPosition, position);
        previousPosition = position;
        if (distance > 1.5f) { distanceSinceStep = 0f; return; } // room teleport
        if (distance < 0.0001f) return;
        distanceSinceStep += distance;
        if (distanceSinceStep < stepDistance) return;
        distanceSinceStep %= stepDistance;
        GameAudioController.PlayFootstep();
    }
}
