using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BootstrapLoader : MonoBehaviour
{
    [Header("Initial Room")]
    [Tooltip("Exact name of the first room scene to load.")]
    [SerializeField] private string initialRoomScene = "IntroductionHub";

    private IEnumerator Start()
    {
        if (string.IsNullOrWhiteSpace(initialRoomScene))
        {
            Debug.LogError("BootstrapLoader has no Initial Room Scene assigned.");
            yield break;
        }

        AsyncOperation loadOperation =
            SceneManager.LoadSceneAsync(initialRoomScene, LoadSceneMode.Additive);

        if (loadOperation == null)
        {
            Debug.LogError(
                $"Could not begin loading room scene: {initialRoomScene}"
            );
            yield break;
        }

        yield return loadOperation;

        Scene loadedScene = SceneManager.GetSceneByName(initialRoomScene);

        if (!loadedScene.IsValid() || !loadedScene.isLoaded)
        {
            Debug.LogError(
                $"Room scene did not load successfully: {initialRoomScene}"
            );
            yield break;
        }

        SceneManager.SetActiveScene(loadedScene);

        Debug.Log($"Bootstrap loaded initial room: {initialRoomScene}");
    }
}
