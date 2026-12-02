using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionUI : MonoBehaviour
{
    public bool IsMessageVisible => messagePanel != null && messagePanel.activeSelf;
    [Header("Prompt")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    private float regularPromptFontSize;
    private bool overviewPromptVisible;
    private RectTransform focusPrompt;
    private RectTransform focusCanvas;
    private TMP_Text focusAction;
    private Canvas focusCanvasComponent;
    private Material focusOutline;

    [Header("Legacy Message UI")]
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TMP_Text messageText;

    private void Awake()
    {
        if (promptText != null) regularPromptFontSize = promptText.fontSize;
        HidePrompt();
        HideMessage();
    }

    public void ShowOverviewPrompt(string title)
    {
        if (promptText == null) return;
        overviewPromptVisible = true;
        promptText.fontSize = 18f;
        ShowPrompt($"{title}\nE / ESC: RETURN");
    }

    public void HideOverviewPrompt()
    {
        if (!overviewPromptVisible) return;
        overviewPromptVisible = false;
        HidePrompt();
        if (promptText != null) promptText.fontSize = regularPromptFontSize;
    }

    public void ShowPrompt(string text)
    {
        if (promptPanel == null || promptText == null)
        {
            return;
        }

        promptText.text = text;
        if (focusPrompt != null) focusPrompt.gameObject.SetActive(false);
        promptPanel.SetActive(true);
    }

    public void ShowFocusPrompt(string action, Vector3 playerPosition)
    {
        if (overviewPromptVisible || promptText == null) return;
        Camera camera = Camera.main;
        if (camera == null) return;
        if (focusPrompt == null && !CreateFocusPrompt()) return;
        Vector3 screen = camera.WorldToScreenPoint(playerPosition);
        Vector3 edge = camera.WorldToScreenPoint(playerPosition + Vector3.right * 0.48f);
        Camera uiCamera = focusCanvasComponent.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : focusCanvasComponent.worldCamera;
        if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            focusCanvas, screen, uiCamera, out Vector2 point))
        {
            focusPrompt.gameObject.SetActive(false);
            return;
        }

        if (focusAction.text != action)
        {
            focusAction.text = action;
            focusPrompt.sizeDelta = new Vector2(25f + Mathf.Ceil(focusAction.GetPreferredValues(action).x), 23f);
        }
        float gap = Mathf.Abs(edge.x - screen.x) / focusCanvasComponent.scaleFactor + 6f;
        Rect safe = focusCanvas.rect;
        float width = focusPrompt.sizeDelta.x;
        float x = point.x + gap;
        if (x + width > safe.xMax - 8f) x = point.x - width - gap;
        focusPrompt.anchoredPosition = new Vector2(
            Mathf.Clamp(x, safe.xMin + 8f, safe.xMax - width - 8f) - safe.center.x,
            Mathf.Clamp(point.y, safe.yMin + 20f, safe.yMax - 20f) - safe.center.y);
        if (promptPanel != null) promptPanel.SetActive(false);
        focusPrompt.gameObject.SetActive(true);
    }

    private bool CreateFocusPrompt()
    {
        focusCanvasComponent = promptText.GetComponentInParent<Canvas>(true)?.rootCanvas;
        if (focusCanvasComponent == null) return false;
        focusCanvas = (RectTransform)focusCanvasComponent.transform;
        focusPrompt = (RectTransform)new GameObject("Player Interaction Prompt", typeof(RectTransform)).transform;
        focusPrompt.SetParent(focusCanvas, false);
        focusPrompt.pivot = new Vector2(0f, 0.5f);
        focusPrompt.sizeDelta = new Vector2(25f, 23f);

        var key = new GameObject("E Keycap", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        key.rectTransform.SetParent(focusPrompt, false);
        key.rectTransform.anchorMin = key.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        key.rectTransform.pivot = new Vector2(0f, 0.5f);
        key.rectTransform.sizeDelta = new Vector2(19f, 21f);
        key.color = new Color32(52, 78, 88, 255);
        key.raycastTarget = false;
        TMP_Text keyText = MakeFocusText("Key", key.transform, TextAlignmentOptions.Center);
        keyText.text = "E";
        keyText.color = new Color32(255, 245, 215, 255);

        focusAction = MakeFocusText("Action", focusPrompt, TextAlignmentOptions.MidlineLeft);
        focusAction.rectTransform.offsetMin = new Vector2(25f, 0f);
        focusAction.color = new Color32(24, 36, 39, 255);
        if (promptText.fontSharedMaterial != null)
        {
            focusAction.fontMaterial = promptText.fontSharedMaterial;
            focusAction.outlineColor = new Color32(255, 250, 229, 255);
            focusAction.outlineWidth = 0.22f;
            focusOutline = focusAction.fontMaterial;
        }
        return true;
    }

    private TMP_Text MakeFocusText(string name, Transform parent, TextAlignmentOptions alignment)
    {
        var label = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = promptText.font;
        label.fontSize = 21f;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    public void HidePrompt()
    {
        if (promptPanel != null) promptPanel.SetActive(false);
        if (focusPrompt != null) focusPrompt.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Application.isPlaying)
        {
            if (focusOutline != null) Destroy(focusOutline);
            if (focusPrompt != null) Destroy(focusPrompt.gameObject);
        }
        else
        {
            if (focusOutline != null) DestroyImmediate(focusOutline);
            if (focusPrompt != null) DestroyImmediate(focusPrompt.gameObject);
        }
    }

    public void ShowMessage(string text)
    {
        if (messagePanel == null || messageText == null)
        {
            return;
        }

        messageText.text = text;
        messagePanel.SetActive(true);
    }

    public void HideMessage()
    {
        if (messagePanel == null)
        {
            return;
        }

        messagePanel.SetActive(false);
    }
}
