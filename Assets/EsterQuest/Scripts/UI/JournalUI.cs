using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class JournalUI : MonoBehaviour
{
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
    private JournalSection currentSection = JournalSection.Objectives;
    private bool isSubscribedToProgression;

    private void Awake()
    {
        if (journalPanel != null)
        {
            journalPanel.SetActive(false);
        }
    }

    private void Start()
    {
        objectivesButton.onClick.AddListener(() => ShowSection(JournalSection.Objectives));
        progressButton.onClick.AddListener(() => ShowSection(JournalSection.Progress));
        chemistryNotesButton.onClick.AddListener(() => ShowSection(JournalSection.ChemistryNotes));
        discoveriesButton.onClick.AddListener(() => ShowSection(JournalSection.Discoveries));
        feedbackHintsButton.onClick.AddListener(() => ShowSection(JournalSection.FeedbackAndHints));
        closeButton.onClick.AddListener(CloseJournal);
        SubscribeToProgression();
    }

    private void SubscribeToProgression()
    {
        if (isSubscribedToProgression ||
            LevelProgressionManager.Instance == null)
        {
            return;
        }

        LevelProgressionManager.Instance.OnProgressionUpdated +=
            RefreshOpenJournalSection;

        isSubscribedToProgression = true;
    }

    private void UnsubscribeFromProgression()
    {
        if (!isSubscribedToProgression ||
            LevelProgressionManager.Instance == null)
        {
            return;
        }

        LevelProgressionManager.Instance.OnProgressionUpdated -=
            RefreshOpenJournalSection;

        isSubscribedToProgression = false;
    }

    private void RefreshOpenJournalSection()
    {
        if (!isOpen)
        {
            return;
        }

        ShowSection(currentSection);
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.jKey.wasPressedThisFrame)
        {
            ToggleJournal();
        }

        if (isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseJournal();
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
        if (journalPanel == null || isOpen ||
            (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen))
        {
            return;
        }

        isOpen = true;
        journalPanel.SetActive(true);

        if (objectivePanel != null)
        {
            objectivePanel.SetActive(false);
        }

        if (feedbackPopupPanel != null)
        {
            feedbackPopupPanel.SetActive(false);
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
            interactionUI.HideMessage();
        }

        ShowSection(currentSection);
    }

    public void CloseJournal()
    {
        if (journalPanel == null || !isOpen)
        {
            return;
        }

        isOpen = false;
        journalPanel.SetActive(false);

        if (objectivePanel != null)
        {
            objectivePanel.SetActive(true);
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

    public void ShowSection(JournalSection section)
    {
        currentSection = section;

        if (JournalManager.Instance == null)
        {
            sectionTitleText.text = "Journal Unavailable";
            entryListText.text = "JournalManager is missing.";
            entryDetailText.text = string.Empty;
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
        sectionTitleText.text = "Progress";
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
            detailBuilder.AppendLine();
        }

        entryListText.text = listBuilder.ToString();
        entryDetailText.text = detailBuilder.ToString();
    }

    private void OnDestroy()
    {
        UnsubscribeFromProgression();
    }
}