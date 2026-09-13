using UnityEngine;

public class PuzzleSelectionManager : MonoBehaviour
{
    public static PuzzleSelectionManager Instance { get; private set; }

    public InteractableObject SelectedObject { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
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