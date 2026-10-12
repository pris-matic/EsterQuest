using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueBoxUI : MonoBehaviour
{
    private const float FontSize = 18f;
    private const float BoxHeight = 180f;
    private const float PortraitWidth = 160f;
    private const float PortraitGap = 12f;
    private const float ArrowStep = 32f;
    private const float WheelDeltaPerStep = 120f;
    private const float HeldArrowSpeed = 120f;
    private const float TextHorizontalInset = 8f;

    public static DialogueBoxUI Instance { get; private set; }

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private GameObject portraitPanel;
    [SerializeField] private TMP_Text portraitLabel;
    [SerializeField] private RectTransform dialogueViewport;
    [SerializeField] private TMP_Text dialogueHint;

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInteractor2D playerInteractor;
    [SerializeField] private InteractionUI interactionUI;

    public bool IsOpen { get; private set; }
    public bool IsInkControlled { get; private set; }

    public event Action AdvanceRequested;
    public event Action<int> ChoiceSelected;
    public event Action DialogueClosed;

    private int openedFrame = -1;
    private RectTransform dialoguePanelRect;
    private RectTransform dialogueTextRect;
    private float scrollOffset;
    private float maxScroll;
    private string currentActionHint = string.Empty;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        dialoguePanelRect = dialoguePanel != null
            ? dialoguePanel.GetComponent<RectTransform>()
            : null;
        dialogueTextRect = dialogueText != null
            ? dialogueText.rectTransform
            : null;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (portraitPanel != null)
        {
            portraitPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                HideDialogue();
                return;
            }

            if (IsInkControlled)
            {
                int selectedChoice = GetPressedChoiceIndex();
                if (selectedChoice >= 0)
                {
                    ChoiceSelected?.Invoke(selectedChoice);
                }
                else if (keyboard.eKey.wasPressedThisFrame)
                {
                    AdvanceRequested?.Invoke();
                }
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                HideDialogue();
                return;
            }

            if (!IsOpen || Time.frameCount == openedFrame)
            {
                return;
            }

            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                SetScrollOffset(scrollOffset - ArrowStep);
            }
            else if (keyboard.upArrowKey.isPressed)
            {
                SetScrollOffset(
                    scrollOffset - HeldArrowSpeed * Time.unscaledDeltaTime);
            }

            if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                SetScrollOffset(scrollOffset + ArrowStep);
            }
            else if (keyboard.downArrowKey.isPressed)
            {
                SetScrollOffset(
                    scrollOffset + HeldArrowSpeed * Time.unscaledDeltaTime);
            }
        }

        Mouse mouse = Mouse.current;
        if (IsOpen && mouse != null)
        {
            float wheelY = mouse.scroll.ReadValue().y;
            if (wheelY != 0f)
            {
                float wheelSteps = Mathf.Sign(wheelY) *
                    Mathf.Max(1f, Mathf.Abs(wheelY) / WheelDeltaPerStep);
                SetScrollOffset(scrollOffset - wheelSteps * ArrowStep);
            }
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
        ShowDialogueInternal(text, false, string.Empty, "Press E to close");
    }

    public void ShowPlayerMonologue(string text)
    {
        ShowDialogueInternal(text, false, "Player", "Press E to close");
    }

    public void ShowControlledDialogue(
        string text,
        string speaker = "",
        string actionHint = "")
    {
        ShowDialogueInternal(text, true, speaker, actionHint);
    }

    public void SetContent(string text)
    {
        if (dialogueText == null)
        {
            return;
        }

        dialogueText.text = text;
        if (IsOpen)
        {
            RefreshOverflow();
        }
    }

    public void HideDialogue()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        IsInkControlled = false;
        openedFrame = -1;
        currentActionHint = string.Empty;
        scrollOffset = 0f;
        maxScroll = 0f;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (portraitPanel != null)
        {
            portraitPanel.SetActive(false);
        }

        if (playerController != null)
        {
            playerController.enabled = true;
        }

        if (playerInteractor != null)
        {
            playerInteractor.SuppressInteractionForCurrentFrame();
            playerInteractor.enabled = true;
        }

        DialogueClosed?.Invoke();
    }

    private void ShowDialogueInternal(
        string text,
        bool isInkControlled,
        string speaker,
        string actionHint)
    {
        if (dialoguePanelRect == null || dialogueTextRect == null ||
            portraitPanel == null || dialogueViewport == null ||
            dialogueHint == null)
        {
            Debug.LogWarning("DialogueBoxUI references are missing.");
            return;
        }

        IsInkControlled = isInkControlled;
        currentActionHint = actionHint ?? string.Empty;
        dialogueText.fontSize = FontSize;
        dialogueText.text = text ?? string.Empty;
        ApplyFixedBoxes(speaker);
        dialoguePanel.SetActive(true);
        RefreshOverflow();

        IsOpen = true;
        openedFrame = Time.frameCount;

        if (playerController != null)
        {
            playerController.GetComponent<PushController>()?.StopPushing();
        }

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

    private void ApplyFixedBoxes(string speaker)
    {
        bool showPortrait = !string.IsNullOrWhiteSpace(speaker);
        portraitPanel.SetActive(showPortrait);
        if (showPortrait && portraitLabel != null)
        {
            portraitLabel.text = speaker;
        }

        float reservedWidth = showPortrait
            ? PortraitWidth + PortraitGap
            : 0f;
        dialoguePanelRect.sizeDelta =
            new Vector2(-reservedWidth, BoxHeight);
        dialoguePanelRect.anchoredPosition =
            new Vector2(reservedWidth * 0.5f, 0f);
    }

    private void RefreshOverflow()
    {
        Canvas.ForceUpdateCanvases();
        float viewportWidth = dialogueViewport.rect.width;
        float viewportHeight = dialogueViewport.rect.height;
        float contentWidth = Mathf.Max(
            1f, viewportWidth - TextHorizontalInset * 2f);
        float contentHeight = Mathf.Max(
            dialogueText.fontSize,
            dialogueText.GetPreferredValues(
                dialogueText.text, contentWidth, 10000f).y);

        dialogueTextRect.sizeDelta = new Vector2(
            -TextHorizontalInset * 2f, contentHeight);
        maxScroll = Mathf.Max(0f, contentHeight - viewportHeight);
        SetScrollOffset(0f);

        dialogueHint.text = maxScroll > 0f
            ? $"Up/Down or Wheel scroll | {currentActionHint}"
            : currentActionHint;
    }

    private void SetScrollOffset(float offset)
    {
        scrollOffset = Mathf.Clamp(offset, 0f, maxScroll);
        if (dialogueTextRect != null)
        {
            dialogueTextRect.anchoredPosition =
                new Vector2(0f, scrollOffset);
        }
    }

    private static int GetPressedChoiceIndex()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return 0;
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return 1;
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return 2;
        if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) return 3;
        if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) return 4;
        if (keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame) return 5;
        if (keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame) return 6;
        if (keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame) return 7;
        if (keyboard.digit9Key.wasPressedThisFrame || keyboard.numpad9Key.wasPressedThisFrame) return 8;

        return -1;
    }
}
