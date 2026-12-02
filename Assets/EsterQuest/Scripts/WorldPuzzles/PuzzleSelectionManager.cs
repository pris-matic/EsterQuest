using UnityEngine;

public class PuzzleSelectionManager : MonoBehaviour
{
    public static PuzzleSelectionManager Instance { get; private set; }

    public InteractableObject SelectedObject { get; private set; }

    private void Awake()
    {
        // The destination room loads before the previous room unloads.
        // Let its manager take over without deleting the destination root.
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SelectObject(InteractableObject interactableObject)
    {
        if (interactableObject == null)
        {
            Debug.LogWarning("Cannot select a null interactable object.");
            return;
        }

        SelectedObject = interactableObject;

        Debug.Log($"Selected object: {interactableObject.gameObject.name}");
    }

    public void ClearSelection()
    {
        SelectedObject = null;
    }

    public bool HasSelection()
    {
        return SelectedObject != null;
    }
}
