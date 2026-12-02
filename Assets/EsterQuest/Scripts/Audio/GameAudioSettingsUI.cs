using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GameAudioSettingsUI : MonoBehaviour
{
    private GameObject panel;
    private Button musicToggle;
    private Button effectsToggle;
    private TMP_Text musicToggleLabel;
    private TMP_Text effectsToggleLabel;
    private PlayerController player;
    private PlayerInteractor2D interactor;
    private bool isOpen;

    private static readonly Color PanelColor = new Color(.055f, .105f, .14f, .97f);
    private static readonly Color ButtonColor = new Color(.13f, .24f, .29f, 1f);
    private static readonly Color TextColor = new Color(.91f, .96f, .94f, 1f);

    private void Start() { BuildUi(); }

    private void Update()
    {
        if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            ClosePanel();
    }

    private void OnDisable()
    {
        isOpen = false;
        if (panel != null) panel.SetActive(false);
        ReleaseInput();
    }
    private void OnDestroy() { ReleaseInput(); }

    private void OpenPanel()
    {
        if (panel == null || isOpen) return;
        isOpen = true;
        panel.SetActive(true);
        player = FindAnyObjectByType<PlayerController>();
        interactor = FindAnyObjectByType<PlayerInteractor2D>();
        player?.SetMovementLocked(this, true);
        interactor?.SetInteractionLocked(this, true);
        RefreshLabels();
        GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
    }

    private void ClosePanel()
    {
        if (!isOpen) return;
        isOpen = false;
        if (panel != null) panel.SetActive(false);
        ReleaseInput();
        GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
    }

    private void ReleaseInput()
    {
        player?.SetMovementLocked(this, false);
        interactor?.SetInteractionLocked(this, false);
        player = null;
        interactor = null;
    }

    private void BuildUi()
    {
        RectTransform canvas = transform as RectTransform;
        if (canvas == null) return;

        Button open = CreateButton(canvas, "SoundButton", "SOUND",
            new Vector2(70f, 27f), new Vector2(-10f, -9f));
        open.onClick.AddListener(OpenPanel);

        var panelObject = new GameObject("SoundPanel", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        panelObject.transform.SetParent(canvas, false);
        panel = panelObject;
        RectTransform rect = panelObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(226f, 177f);
        rect.anchoredPosition = new Vector2(-10f, -39f);
        panelObject.GetComponent<Image>().color = PanelColor;

        CreateText(rect, "SoundLabel", "SOUND", new Vector2(-12f, -8f),
            new Vector2(190f, 22f), 17f);
        Button close = CreateButton(rect, "CloseSound", "X", new Vector2(23f, 23f),
            new Vector2(-6f, -6f));
        close.onClick.AddListener(ClosePanel);

        musicToggle = CreateButton(rect, "MusicToggle", "ON", new Vector2(46f, 24f),
            new Vector2(-10f, -38f));
        musicToggleLabel = musicToggle.GetComponentInChildren<TMP_Text>();
        musicToggle.onClick.AddListener(() =>
        {
            var audio = GameAudioController.Instance;
            if (audio == null) return;
            audio.SetMusicEnabled(!audio.MusicEnabled);
            RefreshLabels();
            GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
        });
        CreateText(rect, "MusicLabel", "Music", new Vector2(-68f, -39f),
            new Vector2(135f, 22f), 14f);
        Slider musicSlider = CreateSlider(rect, "MusicVolume", -16f, -76f);
        musicSlider.value = GameAudioController.Instance != null
            ? GameAudioController.Instance.MusicVolume : .12f;
        musicSlider.onValueChanged.AddListener(value =>
            GameAudioController.Instance?.SetMusicVolume(value));

        effectsToggle = CreateButton(rect, "EffectsToggle", "ON",
            new Vector2(46f, 24f), new Vector2(-10f, -100f));
        effectsToggleLabel = effectsToggle.GetComponentInChildren<TMP_Text>();
        effectsToggle.onClick.AddListener(() =>
        {
            var audio = GameAudioController.Instance;
            if (audio == null) return;
            audio.SetEffectsEnabled(!audio.EffectsEnabled);
            RefreshLabels();
            GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
        });
        CreateText(rect, "EffectsLabel", "Effects", new Vector2(-68f, -101f),
            new Vector2(135f, 22f), 14f);
        Slider effectsSlider = CreateSlider(rect, "EffectsVolume", -16f, -139f);
        effectsSlider.value = GameAudioController.Instance != null
            ? GameAudioController.Instance.EffectsVolume : .55f;
        effectsSlider.onValueChanged.AddListener(value =>
            GameAudioController.Instance?.SetEffectsVolume(value));

        RefreshLabels();
        panel.SetActive(false);
    }

    private void RefreshLabels()
    {
        var audio = GameAudioController.Instance;
        if (audio == null) return;
        if (musicToggleLabel != null) musicToggleLabel.text = audio.MusicEnabled ? "ON" : "OFF";
        if (effectsToggleLabel != null) effectsToggleLabel.text = audio.EffectsEnabled ? "ON" : "OFF";
    }

    private static Button CreateButton(RectTransform parent, string name, string caption,
        Vector2 size, Vector2 position)
    {
        var obj = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        obj.GetComponent<Image>().color = ButtonColor;
        var label = new GameObject("Label", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        label.transform.SetParent(rect, false);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        TMP_Text text = label.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 13f;
        text.color = TextColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = caption;
        return obj.GetComponent<Button>();
    }

    private static void CreateText(RectTransform parent, string name, string caption,
        Vector2 position, Vector2 size, float fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        TMP_Text label = obj.GetComponent<TMP_Text>();
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.color = TextColor;
        label.alignment = TextAlignmentOptions.Left;
        label.raycastTarget = false;
        label.text = caption;
    }

    private static Slider CreateSlider(RectTransform parent, string name, float x, float y)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Slider));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(194f, 19f);
        rect.anchoredPosition = new Vector2(x, y);
        Image background = CreateSliderImage(rect, "Track", new Color(.23f, .35f, .38f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        background.raycastTarget = true;
        Image fill = CreateSliderImage(rect, "Fill", new Color(.50f, .79f, .73f),
            new Vector2(0f, .3f), new Vector2(1f, .7f),
            new Vector2(5f, 0f), new Vector2(-5f, 0f));
        fill.raycastTarget = false;
        Image handle = CreateSliderImage(rect, "Handle", TextColor,
            new Vector2(0f, .1f), new Vector2(0f, .9f),
            new Vector2(-5f, 0f), new Vector2(5f, 0f));
        Slider slider = obj.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
    }

    private static Image CreateSliderImage(RectTransform parent, string name, Color color,
        Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        var obj = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }
}
