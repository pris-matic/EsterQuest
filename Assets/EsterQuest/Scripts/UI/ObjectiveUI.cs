using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectiveUI : MonoBehaviour
{
    private const float PanelWidth = 272f;
    private const float MinimumHeight = 48f;
    private const float MaximumHeight = 70f;
    private const float HorizontalPadding = 10f;
    private const float VerticalPadding = 8f;
    private const float JournalNoticeDuration = 2.1f;

    [SerializeField] private TMP_Text objectiveText;
    private RectTransform panelRect;
    private JournalManager journal;
    private GameObject journalNotice;
    private PlayerController noticePlayer;
    private bool journalNoticePending;
    private float journalNoticeTime;

    private void Awake()
    {
        panelRect = transform as RectTransform;
        if (panelRect != null)
        {
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(12f, -12f);
            panelRect.sizeDelta = new Vector2(PanelWidth, MinimumHeight);
        }

        if (objectiveText != null)
        {
            RectTransform textRect = objectiveText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(HorizontalPadding, VerticalPadding);
            textRect.offsetMax = new Vector2(-HorizontalPadding, -VerticalPadding);
            objectiveText.fontSize = 13f;
            objectiveText.enableAutoSizing = true;
            objectiveText.fontSizeMin = 10f;
            objectiveText.fontSizeMax = 13f;
            objectiveText.overflowMode = TextOverflowModes.Ellipsis;
        }
    }

    private void Start()
    {
        journal = JournalManager.Instance;
        if (journal == null)
        {
            Debug.LogWarning("ObjectiveUI could not find JournalManager.");
            return;
        }

        journal.OnObjectiveUpdated += UpdateObjective;
        journal.OnEntryUnlocked += QueueJournalNotice;
        UpdateObjective(journal.CurrentObjective);
    }

    private void OnDestroy()
    {
        if (journal != null)
        {
            journal.OnObjectiveUpdated -= UpdateObjective;
            journal.OnEntryUnlocked -= QueueJournalNotice;
        }
    }

    private void QueueJournalNotice(JournalEntryDefinition entry)
    {
        journalNoticePending = true;
    }

    private void Update()
    {
        if (!journalNoticePending && journalNoticeTime <= 0f) return;
        if (noticePlayer == null) noticePlayer = FindAnyObjectByType<PlayerController>();
        if (noticePlayer != null && noticePlayer.IsMovementLocked)
        {
            if (journalNoticeTime > 0f)
                journalNotice.SetActive(false);
            return;
        }
        if (journalNoticeTime > 0f)
        {
            journalNoticeTime -= Time.unscaledDeltaTime;
            journalNotice.SetActive(journalNoticeTime > 0f);
            if (!journalNoticePending) return;
            if (journalNoticeTime > 0f)
            {
                // Group unlocks arriving during the same visit into the visible notice.
                journalNoticePending = false;
                journalNoticeTime = JournalNoticeDuration;
                return;
            }
        }
        if (!journalNoticePending || panelRect == null || objectiveText == null) return;
        journalNoticePending = false;
        if (journalNotice == null) journalNotice = CreateJournalNotice();
        journalNoticeTime = JournalNoticeDuration;
        journalNotice.SetActive(true);
        GameAudioController.PlayCue(GameAudioController.Cue.JournalPageTurn);
    }

    private GameObject CreateJournalNotice()
    {
        var notice = new GameObject("Journal entry added", typeof(RectTransform),
            typeof(Image));
        RectTransform rect = notice.GetComponent<RectTransform>();
        rect.SetParent(panelRect, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(0f, -4f);
        rect.sizeDelta = new Vector2(151f, 23f);
        Image paper = notice.GetComponent<Image>();
        paper.color = new Color32(219, 204, 157, 248);
        paper.raycastTarget = false;

        var label = new GameObject("Label", typeof(RectTransform),
            typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        RectTransform textRect = label.rectTransform;
        textRect.SetParent(rect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 0f);
        textRect.offsetMax = new Vector2(-8f, 0f);
        label.font = objectiveText.font;
        label.fontSize = 12f;
        label.color = new Color32(52, 42, 33, 255);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.text = "Journal entry added";
        label.raycastTarget = false;
        return notice;
    }

    public void UpdateObjective(string objective)
    {
        if (objectiveText == null)
        {
            return;
        }

        objectiveText.text = string.IsNullOrWhiteSpace(objective)
            ? "Objective: No active objective."
            : $"Objective: {objective}";

        if (panelRect != null)
        {
            float availableWidth = PanelWidth - HorizontalPadding * 2f;
            float preferredHeight = objectiveText.GetPreferredValues(
                objectiveText.text, availableWidth, 10000f).y;
            panelRect.sizeDelta = new Vector2(PanelWidth, Mathf.Clamp(
                preferredHeight + VerticalPadding * 2f,
                MinimumHeight, MaximumHeight));
        }
    }
}
