using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("Destination")]
    [SerializeField]
    private string targetSceneName =
        "FunctionalGroupHall";

    [Header("Requirement")]
    [SerializeField]
    private string requiredLevelId =
        "room1_level1";

    [SerializeField] private SpriteRenderer lockedDoorVisual;
    [SerializeField] private SpriteRenderer openDoorVisual;
    [SerializeField] private Collider2D lockedDoorCollider;

    private bool hasTriggered;
    private bool levelRequirementMet;

    private void Awake()
    {
        Collider2D triggerCollider = GetComponent<Collider2D>();
        triggerCollider.isTrigger = true;
    }

    private void OnEnable()
    {
        SubscribeToProgression();
    }

    private void OnDisable()
    {
        UnsubscribeFromProgression();
    }

    private void Start()
    {
        CheckExistingCompletion();
    }

    private void SubscribeToProgression()
    {
        if (LevelProgressionManager.Instance == null)
        {
            return;
        }

        LevelProgressionManager.Instance.OnLevelCleared -=
            HandleLevelCleared;

        LevelProgressionManager.Instance.OnLevelCleared +=
            HandleLevelCleared;
    }

    private void UnsubscribeFromProgression()
    {
        if (LevelProgressionManager.Instance == null)
        {
            return;
        }

        LevelProgressionManager.Instance.OnLevelCleared -=
            HandleLevelCleared;
    }

    private void CheckExistingCompletion()
    {
        if (LevelProgressionManager.Instance == null)
        {
            return;
        }

        SetRequirementMet(LevelProgressionManager.Instance.IsLevelCleared(requiredLevelId));

        Debug.Log(
            $"Transition requirement check: " +
            $"'{requiredLevelId}' = {levelRequirementMet}"
        );
    }

    private void HandleLevelCleared(string clearedLevelId)
    {
        Debug.Log(
            $"Transition received level-cleared event: {clearedLevelId}"
        );

        if (clearedLevelId == requiredLevelId)
        {
            SetRequirementMet(true);

            Debug.Log(
                $"Transition requirement met: {requiredLevelId}"
            );
        }
    }

    private void SetRequirementMet(bool requirementMet)
    {
        levelRequirementMet = requirementMet;
        if (lockedDoorCollider != null)
            lockedDoorCollider.enabled = !requirementMet;
        if (lockedDoorVisual != null)
            lockedDoorVisual.enabled = !requirementMet;
        if (openDoorVisual != null)
            openDoorVisual.enabled = requirementMet;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle)
        {
            return;
        }

        if (hasTriggered)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (!levelRequirementMet)
        {
            Debug.Log(
                $"Transition blocked. Complete '{requiredLevelId}' first."
            );

            return;
        }

        if (SceneFlowManager.Instance == null)
        {
            Debug.LogError(
                "SceneTransitionTrigger could not find SceneFlowManager."
            );

            return;
        }

        hasTriggered = true;

        Debug.Log(
            $"Transitioning to scene: {targetSceneName}"
        );

        SceneFlowManager.Instance.TransitionToRoom(
            targetSceneName
        );
    }
}
