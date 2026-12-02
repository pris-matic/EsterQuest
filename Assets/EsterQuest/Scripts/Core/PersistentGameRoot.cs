using UnityEngine;

public class PersistentGameRoot : MonoBehaviour
{
    private static PersistentGameRoot instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }
}