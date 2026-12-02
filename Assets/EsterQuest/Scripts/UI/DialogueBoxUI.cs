using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum DialoguePortraitMood
{
    Neutral,
    Thinking,
    Happy
}

public class DialogueBoxUI : MonoBehaviour
{
    private const float FontSize = 12f;
    private const float BoxHeight = 78f;
    private const float PortraitWidth = 68f;
    private const float PortraitGap = 6f;
    private const float FrameInset = 5f;
    private const float ChoiceGap = 4f;
    private const float ChoiceFontSize = 12f;
    private const float ChoiceHorizontalInset = 12f;
    private const float ChoiceVerticalInset = 6f;
    private const float ArrowStep = 32f;
    private const float WheelDeltaPerStep = 120f;
    private const float HeldArrowSpeed = 120f;
    private const float TextHorizontalInset = 2f;

    public static DialogueBoxUI Instance { get; private set; }

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private GameObject portraitPanel;
    [SerializeField] private TMP_Text portraitLabel;
    [SerializeField] private RectTransform dialogueViewport;
    [SerializeField] private TMP_Text dialogueHint;

    [Header("Portraits")]
    [SerializeField] private Sprite playerPortrait;
    [SerializeField] private Sprite playerThinkingPortrait;
    [SerializeField] private Sprite playerHappyPortrait;
    [SerializeField] private Sprite mentorPortrait;
    [SerializeField] private Sprite mentorThinkingPortrait;
    [SerializeField] private Sprite mentorHappyPortrait;
    [SerializeField] private Sprite labmatePortrait;
    [SerializeField] private Sprite labmateThinkingPortrait;
    [SerializeField] private Sprite labmateHappyPortrait;
    [SerializeField] private Sprite seniorChemistAPortrait;
    [SerializeField] private Sprite seniorChemistAHappyPortrait;
    [SerializeField] private Sprite seniorChemistBPortrait;
    [SerializeField] private Sprite seniorChemistBHappyPortrait;
    [SerializeField] private Sprite seniorChemistCPortrait;
    [SerializeField] private Sprite seniorChemistCHappyPortrait;
    [SerializeField] private Sprite seniorChemistDPortrait;
    [SerializeField] private Sprite seniorChemistDHappyPortrait;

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
    private ObjectiveUI objectivePanel;
    private bool restoreObjectivePanel;
    private float scrollOffset;
    private float maxScroll;
    private string currentActionHint = string.Empty;
    private RectTransform choicePanelRect;
    private TMP_Text choiceText;
    private Image portraitArtwork;
    private Image inspectionArtwork;
    private Image inspectionScrim;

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
        ApplyCompactLayout();
        CreateChoicePanel();
        CreatePortraitArtwork();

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
        if (inspectionScrim != null)
        {
            if (Application.isPlaying) Destroy(inspectionScrim.gameObject);
            else DestroyImmediate(inspectionScrim.gameObject);
        }
        // Scene teardown can destroy the objective before the dialogue UI.
        // Normal conversation close restores it in HideDialogue.
        restoreObjectivePanel = false;
        objectivePanel = null;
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

    public void ShowPlayerInspection(Sprite closeUp, string thought, bool landscape = false,
        bool dimBackground = false)
    {
        ShowDialogueInternal(thought, false, "Player", "E / Esc to close",
            portraitMood: DialoguePortraitMood.Thinking, inspection: closeUp,
            landscapeInspection: landscape);
        SetInspectionScrim(IsOpen && closeUp != null && dimBackground);
    }

    public void ShowControlledDialogue(
        string text,
        string speaker = "",
        string actionHint = "",
        IReadOnlyList<string> choices = null,
        DialoguePortraitMood portraitMood = DialoguePortraitMood.Neutral)
    {
        ShowDialogueInternal(text, true, speaker, actionHint, choices,
            portraitMood);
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

        if (choicePanelRect != null)
            choicePanelRect.gameObject.SetActive(false);
        SetInspectionArtwork(null);
        SetInspectionScrim(false);

        RestoreObjectivePanel();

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
        string actionHint,
        IReadOnlyList<string> choices = null,
        DialoguePortraitMood portraitMood = DialoguePortraitMood.Neutral,
        Sprite inspection = null,
        bool landscapeInspection = false)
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
        ApplyFixedBoxes(speaker, portraitMood);
        SetInspectionScrim(false);
        SetInspectionArtwork(inspection, landscapeInspection);
        dialoguePanel.SetActive(true);
        RefreshOverflow();
        ShowChoices(choices, !string.IsNullOrWhiteSpace(speaker));

        if (!IsOpen)
        {
            objectivePanel = FindAnyObjectByType<ObjectiveUI>();
            restoreObjectivePanel = objectivePanel != null &&
                objectivePanel.gameObject.activeSelf;
            if (restoreObjectivePanel)
            {
                objectivePanel.gameObject.SetActive(false);
            }
        }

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

    private void SetInspectionArtwork(Sprite sprite, bool landscape = false)
    {
        if (inspectionArtwork == null)
        {
            if (sprite == null) return;
            var item = new GameObject("InspectionArtwork", typeof(RectTransform));
            item.transform.SetParent(transform, false);
            inspectionArtwork = item.AddComponent<Image>();
            inspectionArtwork.preserveAspect = true;
            inspectionArtwork.raycastTarget = false;
            RectTransform rect = inspectionArtwork.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        }
        if (sprite != null)
        {
            float size = sprite.rect.height <= 24f ? 72f : 192f;
            RectTransform rect = inspectionArtwork.rectTransform;
            rect.sizeDelta = landscape ? new Vector2(372f, 248f) : Vector2.one * size;
            rect.anchoredPosition = new Vector2(0f, landscape ? 132f : 108f);
        }
        inspectionArtwork.sprite = sprite;
        inspectionArtwork.gameObject.SetActive(sprite != null);
    }

    private void SetInspectionScrim(bool visible)
    {
        if (inspectionScrim == null)
        {
            if (!visible || transform.parent == null) return;
            var item = new GameObject("InspectionScrim", typeof(RectTransform));
            item.transform.SetParent(transform.parent, false);
            item.transform.SetSiblingIndex(transform.GetSiblingIndex());
            inspectionScrim = item.AddComponent<Image>();
            inspectionScrim.raycastTarget = false;
            inspectionScrim.color = new Color(0.24f, 0.24f, 0.24f, 0.25f);
            RectTransform rect = inspectionScrim.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        inspectionScrim.gameObject.SetActive(visible);
    }

    private void ApplyFixedBoxes(string speaker, DialoguePortraitMood portraitMood)
    {
        bool showPortrait = !string.IsNullOrWhiteSpace(speaker);
        portraitPanel.SetActive(showPortrait);
        if (showPortrait && portraitLabel != null)
        {
            portraitLabel.text = speaker;
            Sprite sprite = GetPortrait(speaker, portraitMood);
            if (portraitArtwork != null)
            {
                portraitArtwork.sprite = sprite;
                portraitArtwork.gameObject.SetActive(sprite != null);
            }
            portraitLabel.gameObject.SetActive(sprite == null);
        }

        float reservedWidth = showPortrait
            ? PortraitWidth + PortraitGap
            : 0f;
        dialoguePanelRect.sizeDelta =
            new Vector2(-reservedWidth, BoxHeight);
        dialoguePanelRect.anchoredPosition =
            new Vector2(reservedWidth * 0.5f, 0f);
    }

    private void ApplyCompactLayout()
    {
        if (transform is RectTransform root)
        {
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 8f);
            root.sizeDelta = new Vector2(-32f, BoxHeight);
        }

        if (portraitPanel?.transform is RectTransform portrait)
        {
            portrait.anchorMin = portrait.anchorMax = Vector2.zero;
            portrait.pivot = Vector2.zero;
            portrait.anchoredPosition = Vector2.zero;
            portrait.sizeDelta = new Vector2(PortraitWidth, PortraitWidth);
            SetInset(portrait.Find("PortraitInterior") as RectTransform, 5.5f);
        }

        if (dialoguePanelRect != null)
        {
            dialoguePanelRect.anchorMin = new Vector2(0f, 0f);
            dialoguePanelRect.anchorMax = new Vector2(1f, 0f);
            dialoguePanelRect.pivot = new Vector2(0.5f, 0f);
            dialoguePanelRect.sizeDelta =
                new Vector2(-(PortraitWidth + PortraitGap), BoxHeight);
            dialoguePanelRect.anchoredPosition =
                new Vector2((PortraitWidth + PortraitGap) * 0.5f, 0f);
            if (dialoguePanelRect.TryGetComponent(out Image frame))
                frame.pixelsPerUnitMultiplier = 2f;

            SetInset(dialoguePanelRect.Find("DialogueInterior") as RectTransform,
                FrameInset);
        }

        if (dialogueViewport != null)
        {
            dialogueViewport.anchorMin = Vector2.zero;
            dialogueViewport.anchorMax = Vector2.one;
            dialogueViewport.offsetMin = new Vector2(10f, 17f);
            dialogueViewport.offsetMax = new Vector2(-10f, -5f);
        }

        if (dialogueTextRect != null)
        {
            dialogueTextRect.anchorMin = Vector2.up;
            dialogueTextRect.anchorMax = Vector2.one;
            dialogueTextRect.pivot = new Vector2(0.5f, 1f);
        }

        if (portraitLabel != null)
        {
            SetInset(portraitLabel.rectTransform, 4f);
            portraitLabel.fontSize = 10f;
            portraitLabel.enableAutoSizing = true;
            portraitLabel.fontSizeMin = 8f;
            portraitLabel.fontSizeMax = 10f;
        }

        if (dialogueHint != null)
        {
            RectTransform hint = dialogueHint.rectTransform;
            hint.anchorMin = Vector2.zero;
            hint.anchorMax = Vector2.right;
            hint.pivot = new Vector2(0.5f, 0f);
            hint.anchoredPosition = new Vector2(0f, 5f);
            hint.sizeDelta = new Vector2(-ChoiceHorizontalInset * 2f, 11f);
            dialogueHint.fontSize = 9f;
            dialogueHint.enableAutoSizing = true;
            dialogueHint.fontSizeMin = 8f;
            dialogueHint.fontSizeMax = 9f;
        }
    }

    private static void SetInset(RectTransform rect, float inset)
    {
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = -rect.offsetMin;
    }

    private void CreateChoicePanel()
    {
        if (dialoguePanelRect == null || dialogueText == null)
            return;

        Transform existing = transform.Find("ChoicePanel");
        GameObject panel = existing != null
            ? existing.gameObject
            : new GameObject("ChoicePanel", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
        panel.layer = gameObject.layer;
        panel.transform.SetParent(transform, false);
        choicePanelRect = panel.GetComponent<RectTransform>();
        choicePanelRect.anchorMin = Vector2.zero;
        choicePanelRect.anchorMax = Vector2.zero;
        choicePanelRect.pivot = Vector2.zero;
        choicePanelRect.anchoredPosition =
            new Vector2(PortraitWidth + PortraitGap,
                BoxHeight + ChoiceGap);
        choicePanelRect.sizeDelta =
            new Vector2(0f, 0f);

        Image frame = panel.GetComponent<Image>();
        Image dialogueFrame = dialoguePanel.GetComponent<Image>();
        if (frame != null)
        {
            frame.sprite = dialogueFrame != null ? dialogueFrame.sprite : null;
            frame.type = dialogueFrame != null ? dialogueFrame.type : Image.Type.Simple;
            if (dialogueFrame != null)
                frame.pixelsPerUnitMultiplier = dialogueFrame.pixelsPerUnitMultiplier;
            frame.color = Color.white;
            frame.raycastTarget = false;
        }

        Transform existingInterior = panel.transform.Find("ChoiceInterior");
        GameObject interior = existingInterior != null
            ? existingInterior.gameObject
            : new GameObject("ChoiceInterior", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
        interior.layer = gameObject.layer;
        interior.transform.SetParent(panel.transform, false);
        interior.transform.SetAsFirstSibling();
        SetInset(interior.GetComponent<RectTransform>(), FrameInset);
        Image backing = interior.GetComponent<Image>();
        Image dialogueBacking = dialoguePanel.transform.Find("DialogueInterior")
            ?.GetComponent<Image>();
        backing.color = dialogueBacking != null
            ? dialogueBacking.color
            : new Color(214f / 255f, 201f / 255f, 166f / 255f, 1f);
        backing.raycastTarget = false;

        Transform existingText = panel.transform.Find("ChoiceText");
        GameObject textObject = existingText != null
            ? existingText.gameObject
            : new GameObject("ChoiceText", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.layer = gameObject.layer;
        textObject.transform.SetParent(panel.transform, false);
        choiceText = textObject.GetComponent<TMP_Text>();
        RectTransform textRect = choiceText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(
            ChoiceHorizontalInset, ChoiceVerticalInset);
        textRect.offsetMax = new Vector2(
            -ChoiceHorizontalInset, -ChoiceVerticalInset);
        choiceText.font = dialogueText.font;
        choiceText.fontSize = ChoiceFontSize;
        choiceText.lineSpacing = 6f;
        choiceText.enableAutoSizing = false;
        choiceText.alignment = TextAlignmentOptions.TopLeft;
        choiceText.overflowMode = TextOverflowModes.Overflow;
        choiceText.richText = false;
        choiceText.color = dialogueText.color;
        choiceText.raycastTarget = false;
        panel.SetActive(false);
    }

    private void ShowChoices(IReadOnlyList<string> choices, bool showPortrait)
    {
        if (choicePanelRect == null || choiceText == null)
            return;

        if (choices == null || choices.Count == 0)
        {
            choicePanelRect.gameObject.SetActive(false);
            return;
        }

        StringBuilder list = new StringBuilder();
        for (int index = 0; index < choices.Count; index++)
        {
            if (index > 0) list.AppendLine();
            list.Append(index + 1);
            list.Append(". ");
            list.Append(choices[index]);
        }

        float reservedWidth = showPortrait ? PortraitWidth + PortraitGap : 0f;
        choicePanelRect.anchoredPosition = new Vector2(
            reservedWidth, BoxHeight + ChoiceGap);
        choiceText.font = dialogueText.font;
        choiceText.text = list.ToString();
        float width = Mathf.Max(1f, dialoguePanelRect.rect.width);
        choicePanelRect.sizeDelta = new Vector2(width, 0f);
        choicePanelRect.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        float contentWidth = Mathf.Max(
            1f, width - ChoiceHorizontalInset * 2f);
        float contentHeight = choiceText.GetPreferredValues(
            choiceText.text, contentWidth, 1000f).y;
        choicePanelRect.sizeDelta = new Vector2(width,
            Mathf.Ceil(contentHeight + ChoiceVerticalInset * 2f));
    }

    private void CreatePortraitArtwork()
    {
        Transform interior = portraitPanel != null
            ? portraitPanel.transform.Find("PortraitInterior")
            : null;
        if (interior == null)
            return;

        Transform existing = interior.Find("PortraitArtwork");
        GameObject artwork = existing != null
            ? existing.gameObject
            : new GameObject("PortraitArtwork", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
        artwork.layer = gameObject.layer;
        artwork.transform.SetParent(interior, false);
        artwork.transform.SetAsFirstSibling();
        RectTransform rect = artwork.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        portraitArtwork = artwork.GetComponent<Image>();
        portraitArtwork.type = Image.Type.Simple;
        portraitArtwork.preserveAspect = true;
        portraitArtwork.raycastTarget = false;
        artwork.SetActive(false);
    }

    private Sprite GetPortrait(string speaker, DialoguePortraitMood mood)
    {
        switch (speaker)
        {
            case "Player": return SelectPortrait(mood, playerPortrait,
                playerThinkingPortrait, playerHappyPortrait);
            case "Mentor": return SelectPortrait(mood, mentorPortrait,
                mentorThinkingPortrait, mentorHappyPortrait);
            case "Fellow Labmate": return SelectPortrait(mood, labmatePortrait,
                labmateThinkingPortrait, labmateHappyPortrait);
            case "Senior Chemist A": return SelectPortrait(mood,
                seniorChemistAPortrait, null, seniorChemistAHappyPortrait);
            case "Senior Chemist B": return SelectPortrait(mood,
                seniorChemistBPortrait, null, seniorChemistBHappyPortrait);
            case "Senior Chemist C": return SelectPortrait(mood,
                seniorChemistCPortrait, null, seniorChemistCHappyPortrait);
            case "Senior Chemist D": return SelectPortrait(mood,
                seniorChemistDPortrait, null, seniorChemistDHappyPortrait);
            default: return null;
        }
    }

    private static Sprite SelectPortrait(DialoguePortraitMood mood,
        Sprite neutral, Sprite thinking, Sprite happy)
    {
        if (mood == DialoguePortraitMood.Thinking && thinking != null)
            return thinking;
        if (mood == DialoguePortraitMood.Happy && happy != null)
            return happy;
        return neutral;
    }

    private void RestoreObjectivePanel()
    {
        if (restoreObjectivePanel && objectivePanel != null)
            objectivePanel.gameObject.SetActive(true);
        restoreObjectivePanel = false;
        objectivePanel = null;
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
            Mathf.Ceil(dialogueText.GetPreferredValues(
                dialogueText.text, contentWidth, 10000f).y));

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
