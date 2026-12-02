using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A single large image viewer for world hint boards. NPC dialogue still uses
// DialogueBoxUI, and the journal remains a separate interface.
public sealed class RoomHintImageUI : MonoBehaviour
{
    private static RoomHintImageUI instance;
    private static int lastClosedFrame = -1;
    private Image boardImage;
    private RawImage captionArea;
    private TextMeshProUGUI drawingCaption;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private int openedFrame;

    public bool IsOpen { get; private set; }
    public Sprite CurrentImage => boardImage != null ? boardImage.sprite : null;
    public static bool IsShowing => instance != null && instance.IsOpen;
    public static bool WasClosedThisFrame => lastClosedFrame == Time.frameCount;

    public static bool TryShow(string key)
    {
        RoomHintCatalog catalog = RoomHintCatalog.Load();
        if (catalog == null) return false;
        return Show(catalog.FindEntry(key));
    }

    private static bool Show(RoomHintCatalog.Entry drawing)
    {
        if (drawing.image == null) return false;
        if (instance == null)
        {
            GameObject viewer = new GameObject("RoomHintImageViewer",
                typeof(RectTransform));
            instance = viewer.AddComponent<RoomHintImageUI>();
            instance.CreateCanvas();
        }
        instance.Open(drawing);
        return true;
    }

    private void CreateCanvas()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        gameObject.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Image backdrop = MakeImage("Backdrop", transform);
        backdrop.color = new Color(0.03f, 0.07f, 0.09f, 0.86f);
        backdrop.raycastTarget = true;
        RectTransform shade = backdrop.rectTransform;
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.zero;
        shade.offsetMax = Vector2.zero;

        boardImage = MakeImage("HintDrawing", transform);
        boardImage.preserveAspect = true;
        boardImage.color = Color.white;

        GameObject caption = new GameObject("DrawingCaptionArea", typeof(RectTransform));
        caption.transform.SetParent(boardImage.transform, false);
        captionArea = caption.AddComponent<RawImage>();
        captionArea.raycastTarget = false;
        // Sample the blank paper just above the printed heading.
        captionArea.uvRect = new Rect(0.5f, 0.84f, 0f, 0f);

        drawingCaption = MakeLabel("DrawingCaption", caption.transform);
        drawingCaption.fontSizeMax = 29f;
        RectTransform captionRect = drawingCaption.rectTransform;
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;

        TextMeshProUGUI close = MakeLabel("CloseHint");
        RectTransform footerRect = close.rectTransform;
        footerRect.anchorMin = footerRect.anchorMax = new Vector2(0.5f, 0f);
        footerRect.pivot = new Vector2(0.5f, 0.5f);
        footerRect.anchoredPosition = new Vector2(0f, 72f);
        footerRect.sizeDelta = new Vector2(900f, 48f);
        close.text = "E / ESC  CLOSE";
        gameObject.SetActive(false);
    }

    private TextMeshProUGUI MakeLabel(string name, Transform parent = null)
    {
        GameObject label = new GameObject(name, typeof(RectTransform));
        label.transform.SetParent(parent == null ? transform : parent, false);
        TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
        text.font = RoomHintCatalog.Load()?.GameFont ?? TMP_Settings.defaultFontAsset;
        text.fontSize = 30f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.96f, 0.95f, 0.84f);
        text.enableAutoSizing = true;
        text.fontSizeMin = 24f;
        text.fontSizeMax = 30f;
        text.raycastTarget = false;
        return text;
    }

    private static Image MakeImage(string name, Transform parent)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        Image image = item.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private void Open(RoomHintCatalog.Entry drawing)
    {
        if (IsOpen) return;
        boardImage.sprite = drawing.image;
        SetDrawingCaption(drawing);
        RectTransform picture = boardImage.rectTransform;
        picture.anchorMin = picture.anchorMax = new Vector2(0.5f, 0.5f);
        picture.sizeDelta = new Vector2(1200f, 800f);
        picture.anchoredPosition = new Vector2(0f, 35f);
        gameObject.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;
        player = FindAnyObjectByType<PlayerController>();
        interactor = player != null
            ? player.GetComponentInChildren<PlayerInteractor2D>() : null;
        player?.SetMovementLocked(this, true);
        interactor?.SetInteractionLocked(this, true);
    }

    private void SetDrawingCaption(RoomHintCatalog.Entry drawing)
    {
        bool heading = drawing.replacePrintedHeading;
        RectTransform area = captionArea.rectTransform;
        area.anchorMin = heading ? new Vector2(0.225f, 0.783f) : new Vector2(0.075f, 0.105f);
        area.anchorMax = heading ? new Vector2(0.775f, 0.853f) : new Vector2(0.925f, 0.175f);
        area.offsetMin = area.offsetMax = Vector2.zero;
        captionArea.texture = heading ? drawing.image.texture : null;
        captionArea.enabled = heading;
        drawingCaption.color = heading ? new Color32(113, 142, 96, 255) : new Color32(55, 46, 35, 255);
        drawingCaption.text = drawing.caption ?? string.Empty;
        captionArea.gameObject.SetActive(!string.IsNullOrWhiteSpace(drawing.caption));
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.eKey.wasPressedThisFrame ||
             keyboard.escapeKey.wasPressedThisFrame))
            Close();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        lastClosedFrame = Time.frameCount;
        player?.SetMovementLocked(this, false);
        interactor?.SetInteractionLocked(this, false);
        interactor?.SuppressInteractionForCurrentFrame();
        player = null;
        interactor = null;
        boardImage.sprite = null;
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (IsOpen)
        {
            player?.SetMovementLocked(this, false);
            interactor?.SetInteractionLocked(this, false);
        }
        if (instance == this) instance = null;
    }
}
