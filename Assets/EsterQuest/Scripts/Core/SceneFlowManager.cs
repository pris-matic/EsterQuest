using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneFlowManager : MonoBehaviour
{
    public static SceneFlowManager Instance { get; private set; }

    [Header("Spawn")]
    [SerializeField] private string playerSpawnTag = "PlayerSpawn";

    private bool isTransitioning;

    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void TransitionToRoom(string targetSceneName)
    {
        if (isTransitioning)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(targetSceneName))
        {
            Debug.LogError("SceneFlowManager received an empty target scene name.");
            return;
        }

        StartCoroutine(TransitionRoutine(targetSceneName));
    }

    private IEnumerator TransitionRoutine(string targetSceneName)
    {
        isTransitioning = true;

        Scene previousRoomScene = SceneManager.GetActiveScene();

        if (previousRoomScene.name == targetSceneName)
        {
            Debug.LogWarning(
                $"Already in room scene '{targetSceneName}'. Transition cancelled."
            );

            isTransitioning = false;
            yield break;
        }

        Scene targetScene = SceneManager.GetSceneByName(targetSceneName);

        if (!targetScene.IsValid() || !targetScene.isLoaded)
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                targetSceneName,
                LoadSceneMode.Additive
            );

            if (loadOperation == null)
            {
                Debug.LogError(
                    $"Could not begin loading scene '{targetSceneName}'. " +
                    "Confirm it is included in Build Settings."
                );

                isTransitioning = false;
                yield break;
            }

            yield return loadOperation;
            targetScene = SceneManager.GetSceneByName(targetSceneName);
        }

        if (!targetScene.IsValid() || !targetScene.isLoaded)
        {
            Debug.LogError(
                $"Scene '{targetSceneName}' did not load successfully."
            );

            isTransitioning = false;
            yield break;
        }

        GameObject spawnPoint = FindSpawnPointInScene(
            targetScene,
            playerSpawnTag
        );

        if (spawnPoint == null)
        {
            Debug.LogError(
                $"No GameObject tagged '{playerSpawnTag}' was found in " +
                $"destination scene '{targetSceneName}'."
            );

            isTransitioning = false;
            yield break;
        }

        PlayerController player = FindAnyObjectByType<PlayerController>();

        if (player == null)
        {
            Debug.LogError(
                "SceneFlowManager could not find the persistent PlayerController."
            );

            isTransitioning = false;
            yield break;
        }

        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();

        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
        }

        player.transform.position = spawnPoint.transform.position;

        // Publish the destination only after persistent actors can observe
        // the Player at its destination spawn.
        SceneManager.SetActiveScene(targetScene);

        if (previousRoomScene.IsValid() &&
            previousRoomScene.isLoaded &&
            previousRoomScene.name != "Bootstrap")
        {
            yield return SceneManager.UnloadSceneAsync(previousRoomScene);
        }

        Debug.Log(
            $"Transition complete: {previousRoomScene.name} → {targetSceneName}"
        );

        isTransitioning = false;
    }

    private GameObject FindSpawnPointInScene(
        Scene scene,
        string requiredTag
    )
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            Transform[] allTransforms =
                rootObject.GetComponentsInChildren<Transform>(true);

            foreach (Transform childTransform in allTransforms)
            {
                if (childTransform.CompareTag(requiredTag))
                {
                    return childTransform.gameObject;
                }
            }
        }

        return null;
    }
}
