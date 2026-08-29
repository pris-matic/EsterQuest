using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueBoxUI : MonoBehaviour
{
    public static DialogueBoxUI Instance { get; private set; }

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInteractor2D playerInteractor;
    [SerializeField] private InteractionUI interactionUI;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOpen || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame ||
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HideDialogue();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ShowDialogue(string text)
    {
        if (dialoguePanel == null || dialogueText == null)
        {
            Debug.LogWarning("DialogueBoxUI references are missing.");
            return;
        }

        dialogueText.text = text;
        dialoguePanel.SetActive(true);
        IsOpen = true;

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        if (playerInteractor != null)
        {
            playerInteractor.enabled = false;
        }

        if (interactionUI != null)
        {
            interactionUI.HidePrompt();
        }
    }

    public void HideDialogue()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (playerController != null)
        {
            playerController.enabled = true;
        }

        if (playerInteractor != null)
        {
            playerInteractor.enabled = true;
        }
    }
}