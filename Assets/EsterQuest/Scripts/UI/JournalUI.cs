using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class JournalUI : MonoBehaviour
{
    private const string ResearchWingMapId = "disc_lesson_table";
    private const double BookAnimationSeconds = 0.30;
    private const int PageTurnFrameCount = 2;

    [Header("Panel")]
    [SerializeField] private GameObject journalPanel;

    [Header("Navigation Buttons")]
    [SerializeField] private Button objectivesButton;
    [SerializeField] private Button progressButton;
    [SerializeField] private Button chemistryNotesButton;
    [SerializeField] private Button discoveriesButton;
    [SerializeField] private Button feedbackHintsButton;
    [SerializeField] private Button closeButton;

    [Header("Content Text")]
    [SerializeField] private TMP_Text sectionTitleText;
    [SerializeField] private TMP_Text entryListText;
    [SerializeField] private TMP_Text entryDetailText;

    [Header("HUD References")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private GameObject feedbackPopupPanel;

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInteractor2D playerInteractor;
    [SerializeField] private InteractionUI interactionUI;

    private bool isOpen;
    private bool isClosing;
    private bool showMilestones;
    private bool objectiveWasVisible;
    private JournalSection currentSection = JournalSection.Objectives;
    private readonly Dictionary<JournalSection, string> selectedEntries = new();
    private readonly HashSet<string> readEntries = new();
    private JournalNotebookView notebook;
    private Coroutine pageAnimation;
    private JournalManager subscribedJournal;
    private LevelProgressionManager subscribedProgression;
    private readonly List<(JournalSection Section, string EntryId)> notebookPages = new();
    private int notebookPageIndex = -1;

    private void Awake()
    {
        if (journalPanel != null) journalPanel.SetActive(false);
    }

    private void Start()
    {
        objectivesButton?.onClick.AddListener(() => SelectSection(JournalSection.Objectives));
        progressButton?.onClick.AddListener(() => SelectSection(JournalSection.Progress));
        chemistryNotesButton?.onClick.AddListener(() => SelectSection(JournalSection.ChemistryNotes));
        discoveriesButton?.onClick.AddListener(() => SelectSection(JournalSection.Discoveries));
        feedbackHintsButton?.onClick.AddListener(() => SelectSection(JournalSection.FeedbackAndHints));
        closeButton?.onClick.AddListener(CloseJournal);
        SubscribeToData();
    }

    private void SubscribeToData()
    {
        JournalManager manager = JournalManager.Instance;
        LevelProgressionManager progression = LevelProgressionManager.Instance;
        if (subscribedJournal == manager && subscribedProgression == progression) return;
        UnsubscribeFromData();
        subscribedJournal = manager;
        subscribedProgression = progression;
        if (subscribedJournal != null)
        {
            subscribedJournal.OnObjectiveUpdated += RefreshObjective;
            subscribedJournal.OnEntryUnlocked += RefreshEntries;
        }
        if (subscribedProgression != null)
            subscribedProgression.OnProgressionUpdated += RefreshProgression;
    }

    private void UnsubscribeFromData()
    {
        if (subscribedJournal != null)
        {
            subscribedJournal.OnObjectiveUpdated -= RefreshObjective;
            subscribedJournal.OnEntryUnlocked -= RefreshEntries;
        }
        if (subscribedProgression != null)
            subscribedProgression.OnProgressionUpdated -= RefreshProgression;
        subscribedJournal = null;
        subscribedProgression = null;
    }

    private void RefreshObjective(string objective)
    {
        if (isOpen && !isClosing && IsProgress(currentSection)) ShowSection(currentSection);
    }

    private void RefreshEntries(JournalEntryDefinition entry)
    {
        if (!isOpen || isClosing) return;
        if (currentSection == entry.section)
            ShowSection(currentSection);
        else if (notebook != null && notebookPageIndex >= 0)
            UpdatePageNavigation(subscribedJournal, notebookPages[notebookPageIndex].EntryId);
    }

    private void RefreshProgression()
    {
        if (isOpen && !isClosing &&
            (notebook == null || IsProgress(currentSection) || currentSection == JournalSection.Discoveries))
            ShowSection(currentSection);
    }

    private void Update()
    {
        if (isOpen) notebook?.FitToPanel();
        if (RoomHintImageUI.IsShowing || RoomHintImageUI.WasClosedThisFrame) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.jKey.wasPressedThisFrame)
            ToggleJournal();
        else if (isOpen && keyboard.escapeKey.wasPressedThisFrame)
            CloseJournal();
        else if (isOpen && !isClosing && pageAnimation == null && notebook != null)
        {
            if (keyboard.leftArrowKey.wasPressedThisFrame) MovePage(-1);
            else if (keyboard.rightArrowKey.wasPressedThisFrame) MovePage(1);
        }
    }

    public void ToggleJournal()
    {
        if (isOpen)
        {
            CloseJournal();
        }
        else
        {
            OpenJournal();
        }
    }

    public void OpenJournal()
    {
        if (journalPanel == null || isOpen || RoomHintImageUI.IsShowing ||
            (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen) ||
            (playerController != null && (!playerController.isActiveAndEnabled || playerController.IsMovementLocked)) ||
            (playerInteractor != null && (!playerInteractor.isActiveAndEnabled || playerInteractor.IsInteractionLocked)))
            return;

        SubscribeToData();
        isOpen = true;
        // Activate the panel before the notebook measures the TextMesh Pro labels.
        journalPanel.SetActive(true);
        if (notebook == null)
        {
            TMP_FontAsset font = RoomHintCatalog.Load()?.GameFont ?? entryDetailText?.font;
            notebook = JournalNotebookView.TryCreate(journalPanel, font, SelectSection, SelectEntry,
                MovePage, TryOpenResearchWingMap, ShowMilestones, CloseJournal);
        }

        if (notebook != null) journalPanel.transform.SetAsLastSibling();
        notebook?.FitToPanel();
        GameAudioController.PlayCue(GameAudioController.Cue.JournalOpen);

        objectiveWasVisible = objectivePanel != null && objectivePanel.activeSelf;
        if (objectivePanel != null) objectivePanel.SetActive(false);
        if (feedbackPopupPanel != null) feedbackPopupPanel.SetActive(false);
        if (playerController != null) playerController.SetMovementLocked(this, true);
        if (playerInteractor != null) playerInteractor.SetInteractionLocked(this, true);
        if (interactionUI != null)
        {
            interactionUI.HidePrompt();
            interactionUI.HideMessage();
        }

        ShowSection(currentSection);
        if (notebook != null && Application.isPlaying)
            pageAnimation = StartCoroutine(AnimateCover(opening: true));
    }

    public void CloseJournal()
    {
        if (!isOpen || isClosing) return;
        GameAudioController.PlayCue(GameAudioController.Cue.JournalClose);
        StopAnimation();
        if (notebook != null && Application.isPlaying && isActiveAndEnabled)
        {
            isClosing = true;
            pageAnimation = StartCoroutine(AnimateCover(opening: false));
        }
        else
        {
            FinishClosing();
        }
    }

    private void FinishClosing()
    {
        isOpen = isClosing = false;
        if (journalPanel != null) journalPanel.SetActive(false);
        if (objectivePanel != null) objectivePanel.SetActive(objectiveWasVisible);
        if (playerController != null) playerController.SetMovementLocked(this, false);
        if (playerInteractor != null) playerInteractor.SetInteractionLocked(this, false);
    }

    public void ShowSection(JournalSection section)
    {
        currentSection = notebook != null && IsProgress(section) ? JournalSection.Progress : section;
        if (notebook != null)
        {
            ShowNotebookPage();
            return;
        }

        if (JournalManager.Instance == null)
        {
            if (sectionTitleText != null) sectionTitleText.text = "Journal Unavailable";
            if (entryListText != null) entryListText.text = "JournalManager is missing.";
            if (entryDetailText != null) entryDetailText.text = string.Empty;
            return;
        }

        switch (section)
        {
            case JournalSection.Objectives:
                ShowObjectives();
                break;
            case JournalSection.Progress:
                ShowProgress();
                break;
            case JournalSection.ChemistryNotes:
                ShowEntrySection(JournalSection.ChemistryNotes, "Chemistry Notes");
                break;
            case JournalSection.Discoveries:
                ShowEntrySection(JournalSection.Discoveries, "Discoveries");
                break;
            case JournalSection.FeedbackAndHints:
                ShowEntrySection(JournalSection.FeedbackAndHints, "Feedback & Hints");
                break;
        }
    }

    private static bool IsProgress(JournalSection section) =>
        section == JournalSection.Objectives || section == JournalSection.Progress;

    private void ShowNotebookPage()
    {
        if (pageAnimation == null) notebook.SelectTab(currentSection);
        JournalManager journal = JournalManager.Instance;
        LevelProgressionManager progression = LevelProgressionManager.Instance;
        List<JournalEntryDefinition> currentEntries = journal?.GetEntriesBySection(currentSection) ?? new();
        if (IsProgress(currentSection) && (!showMilestones || currentEntries.Count == 0))
        {
            notebook.ShowProgress(journal?.CurrentObjective, progression, currentEntries.Count > 0,
                journal?.HasUndiscoveredEntries(currentSection) == true);
            UpdatePageNavigation(journal, null);
            return;
        }
        selectedEntries.TryGetValue(currentSection, out string selectedId);
        int selectedEntry = Mathf.Max(0, currentEntries.FindIndex(entry => entry.entryId == selectedId));
        notebook.ShowEntries(currentSection, currentEntries, selectedEntry,
            id => !readEntries.Contains(id), journal, progression?.GetGameProgressionData());
        string entryId = currentEntries.Count == 0 ? null : currentEntries[selectedEntry].entryId;
        if (isOpen && entryId != null)
        {
            selectedEntries[currentSection] = entryId;
            readEntries.Add(entryId);
        }
        UpdatePageNavigation(journal, entryId);
    }

    private void UpdatePageNavigation(JournalManager journal, string currentEntryId)
    {
        notebookPages.Clear();
        foreach (JournalSection section in JournalNotebookView.Sections)
        {
            List<JournalEntryDefinition> entries = journal?.GetEntriesBySection(section);
            // Progress always starts with the live route. An empty section still has a spread.
            if (section == JournalSection.Progress || entries == null || entries.Count == 0)
                notebookPages.Add((section, null));
            if (entries == null) continue;
            foreach (JournalEntryDefinition entry in entries)
                notebookPages.Add((section, entry.entryId));
        }
        notebookPageIndex = notebookPages.IndexOf((currentSection, currentEntryId));
        notebook.UpdatePageNavigation(notebookPageIndex, notebookPages.Count);
    }

    private void SelectSection(JournalSection section)
    {
        if (isClosing) return;
        if (notebook == null)
        {
            if (section != currentSection) GameAudioController.PlayCue(GameAudioController.Cue.JournalPageTurn);
            ShowSection(section);
            return;
        }

        if (IsProgress(section)) section = JournalSection.Progress;
        int entryPage = section == JournalSection.Progress ? -1 : FindEntryPage(section);
        TurnToPage(entryPage >= 0 ? entryPage : notebookPages.IndexOf((section, null)));
    }

    private int FindEntryPage(JournalSection section)
    {
        if (selectedEntries.TryGetValue(section, out string id))
        {
            int remembered = notebookPages.IndexOf((section, id));
            if (remembered >= 0) return remembered;
        }
        return notebookPages.FindIndex(candidate => candidate.Section == section && candidate.EntryId != null);
    }

    private void ShowMilestones(bool show) =>
        TurnToPage(show ? FindEntryPage(JournalSection.Progress) : notebookPages.IndexOf((JournalSection.Progress, null)));

    private void SelectEntry(string id) => TurnToPage(notebookPages.IndexOf((currentSection, id)));

    private void MovePage(int delta) => TurnToPage(notebookPageIndex + delta);

    private void TurnToPage(int index)
    {
        if (!isOpen || isClosing || pageAnimation != null || RoomHintImageUI.IsShowing ||
            index < 0 || index >= notebookPages.Count || index == notebookPageIndex)
            return;

        var destination = notebookPages[index];
        GameAudioController.PlayCue(GameAudioController.Cue.JournalPageTurn);
        if (Application.isPlaying)
            pageAnimation = StartCoroutine(AnimatePageTurn(destination, backwards: index < notebookPageIndex));
        else
            ShowPage(destination);
    }

    private void ShowPage((JournalSection Section, string EntryId) destination)
    {
        showMilestones = destination.Section == JournalSection.Progress && destination.EntryId != null;
        if (destination.EntryId != null)
            selectedEntries[destination.Section] = destination.EntryId;
        ShowSection(destination.Section);
    }

    private IEnumerator AnimateCover(bool opening)
    {
        int count = notebook.OpeningFrameCount;
        double startedAt = Time.realtimeSinceStartupAsDouble;
        for (int i = 0; i < count; i++)
        {
            notebook.SetFrame(notebook.OpeningFrame(opening ? i : count - 1 - i), showPage: false, showNavigation: false);
            double frameEndsAt = startedAt + BookAnimationSeconds * (i + 1) / count;
            yield return new WaitUntil(() => Time.realtimeSinceStartupAsDouble >= frameEndsAt);
        }
        pageAnimation = null;
        if (opening) notebook.SelectTab(currentSection);
        else FinishClosing();
    }

    private IEnumerator AnimatePageTurn((JournalSection Section, string EntryId) destination, bool backwards)
    {
        double startedAt = Time.realtimeSinceStartupAsDouble;
        for (int i = 0; i < PageTurnFrameCount; i++)
        {
            int frame = backwards ? PageTurnFrameCount - 1 - i : i;
            notebook.SetFrame(notebook.TurnFrame(destination.Section, frame), false);
            double frameEndsAt = startedAt + BookAnimationSeconds * (i + 1) / PageTurnFrameCount;
            yield return new WaitUntil(() => Time.realtimeSinceStartupAsDouble >= frameEndsAt);
        }
        pageAnimation = null;
        ShowPage(destination);
    }

    private void StopAnimation()
    {
        if (pageAnimation == null) return;
        StopCoroutine(pageAnimation);
        pageAnimation = null;
    }

    private void ShowObjectives()
    {
        sectionTitleText.text = "Objectives";

        string objective = JournalManager.Instance.CurrentObjective;

        if (string.IsNullOrWhiteSpace(objective))
        {
            objective = "No active objective.";
        }

        entryListText.text = "Current Objective";
        entryDetailText.text = objective;
    }

    private void ShowProgress()
    {
        sectionTitleText.text = "Current Progress";
        entryListText.text = "Room Progress";

        StringBuilder progressBuilder = new StringBuilder();

        GameProgressionData gameData =
            LevelProgressionManager.Instance != null
                ? GetGameProgressionData()
                : null;

        if (gameData == null || gameData.rooms == null)
        {
            entryDetailText.text = "Progress data is unavailable.";
            return;
        }

        foreach (RoomDefinition room in gameData.rooms)
        {
            int clearedCount = 0;
            int totalCount = room.levels != null ? room.levels.Length : 0;

            if (room.levels != null)
            {
                foreach (LevelDefinition level in room.levels)
                {
                    if (LevelProgressionManager.Instance.IsLevelCleared(level.levelId))
                    {
                        clearedCount++;
                    }
                }
            }

            string roomStatus = LevelProgressionManager.Instance.GetRoomStatus(room.roomId);

            progressBuilder.AppendLine(
                $"{room.displayName}: {clearedCount}/{totalCount} — {roomStatus}"
            );
        }

        entryDetailText.text = progressBuilder.ToString();
    }

    private GameProgressionData GetGameProgressionData()
    {
        return LevelProgressionManager.Instance != null
            ? LevelProgressionManager.Instance.GetGameProgressionData()
            : null;
    }

    private void ShowEntrySection(JournalSection section, string title)
    {
        sectionTitleText.text = title;

        List<JournalEntryDefinition> entries =
            JournalManager.Instance.GetEntriesBySection(section);

        if (entries.Count == 0)
        {
            entryListText.text = "No entries unlocked.";
            entryDetailText.text = "Continue exploring to discover information.";
            return;
        }

        StringBuilder listBuilder = new StringBuilder();
        StringBuilder detailBuilder = new StringBuilder();

        foreach (JournalEntryDefinition entry in entries)
        {
            listBuilder.AppendLine($"• {entry.title}");
            detailBuilder.AppendLine(entry.title);
            detailBuilder.AppendLine(entry.body);
            if (section == JournalSection.Discoveries &&
                entry.entryId == ResearchWingMapId &&
                RoomHintCatalog.Load()?.Find(ResearchWingMapId) != null)
            {
                detailBuilder.AppendLine(
                    "<link=\"disc_lesson_table\"><color=#B5E6DE><u>VIEW MAP</u></color></link>");
                EnsureMapLinkHandler();
            }
            detailBuilder.AppendLine();
        }

        entryListText.text = listBuilder.ToString();
        entryDetailText.text = detailBuilder.ToString();
    }

    private void EnsureMapLinkHandler()
    {
        JournalMapLinkHandler handler = entryDetailText.GetComponent<JournalMapLinkHandler>();
        if (handler == null)
            handler = entryDetailText.gameObject.AddComponent<JournalMapLinkHandler>();

        entryDetailText.raycastTarget = true;
        handler.Configure(entryDetailText, TryOpenResearchWingMap);
    }

    public bool TryOpenResearchWingMap()
    {
        if (!isOpen || isClosing || pageAnimation != null || currentSection != JournalSection.Discoveries ||
            RoomHintImageUI.IsShowing || JournalManager.Instance == null ||
            !JournalManager.Instance.IsEntryUnlocked(ResearchWingMapId))
            return false;

        return RoomHintImageUI.TryShow(ResearchWingMapId);
    }

    private void OnDisable()
    {
        StopAnimation();
        if (isOpen) FinishClosing();
        UnsubscribeFromData();
    }

    private void OnDestroy()
    {
        UnsubscribeFromData();
    }
}
