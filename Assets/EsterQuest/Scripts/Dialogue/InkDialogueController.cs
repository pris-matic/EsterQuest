using System;
using System.Collections.Generic;
using System.Text;
using Ink.Runtime;
using UnityEngine;

public class InkDialogueController : MonoBehaviour
{
    public static InkDialogueController Instance { get; private set; }

    [Header("Ink Story")]
    [SerializeField] private TextAsset inkJsonAsset;

    public bool IsDialogueActive { get; private set; }
    public NpcInkInteractable ActiveNpc { get; private set; }

    public event Action DialogueStarted;
    public event Action DialogueEnded;

    private readonly HashSet<string> playedAutomaticDialogueKeys = new();

    private Story story;
    private DialogueBoxUI dialogueUI;
    private string speakerName;
    private string currentLine;
    private string activeKnotPath;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        InitializeStory();
    }

    private void OnDestroy()
    {
        UnsubscribeFromDialogueUI();

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool StartDialogue(
        string speaker,
        string knotPath,
        string automaticDialogueKey = null,
        NpcInkInteractable npc = null,
        EsterCheckResult? checkContext = null
    )
    {
        if (IsDialogueActive || string.IsNullOrWhiteSpace(knotPath))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(automaticDialogueKey) &&
            playedAutomaticDialogueKeys.Contains(automaticDialogueKey))
        {
            return false;
        }

        if (!InitializeStory() || !SubscribeToDialogueUI())
        {
            return false;
        }

        if (story.KnotContainerWithName(knotPath) == null)
        {
            Debug.LogError($"Ink knot was not found: {knotPath}");
            return false;
        }

        try
        {
            PushGameContextToInk(checkContext);
            story.ChoosePathString(knotPath);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Could not start Ink knot '{knotPath}': {exception.Message}"
            );
            return false;
        }

        if (!string.IsNullOrWhiteSpace(automaticDialogueKey))
        {
            playedAutomaticDialogueKeys.Add(automaticDialogueKey);
        }

        speakerName = speaker;
        currentLine = string.Empty;
        activeKnotPath = knotPath;
        ActiveNpc = npc;
        IsDialogueActive = true;
        DialogueStarted?.Invoke();
        AdvanceStory();
        return true;
    }

    public bool HasPlayedAutomaticDialogue(string dialogueKey)
    {
        return !string.IsNullOrWhiteSpace(dialogueKey) &&
            playedAutomaticDialogueKeys.Contains(dialogueKey);
    }

    public void EndDialogue()
    {
        if (!IsDialogueActive)
        {
            return;
        }

        if (dialogueUI != null && dialogueUI.IsOpen)
        {
            dialogueUI.HideDialogue();
        }
        else
        {
            FinishDialogueState();
        }
    }

    private bool InitializeStory()
    {
        if (story != null)
        {
            return true;
        }

        if (inkJsonAsset == null)
        {
            Debug.LogError("InkDialogueController has no compiled Ink JSON asset.");
            return false;
        }

        try
        {
            story = new Story(inkJsonAsset.text);
            story.onError += HandleInkError;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not create the Ink story: {exception.Message}");
            story = null;
            return false;
        }
    }

    private bool SubscribeToDialogueUI()
    {
        DialogueBoxUI currentDialogueUI = DialogueBoxUI.Instance;

        if (currentDialogueUI == null)
        {
            Debug.LogError("Ink dialogue could not find DialogueBoxUI.");
            return false;
        }

        if (dialogueUI == currentDialogueUI)
        {
            return true;
        }

        UnsubscribeFromDialogueUI();
        dialogueUI = currentDialogueUI;
        dialogueUI.AdvanceRequested += HandleAdvanceRequested;
        dialogueUI.ChoiceSelected += HandleChoiceSelected;
        dialogueUI.DialogueClosed += HandleDialogueClosed;
        return true;
    }

    private void UnsubscribeFromDialogueUI()
    {
        if (dialogueUI == null)
        {
            return;
        }

        dialogueUI.AdvanceRequested -= HandleAdvanceRequested;
        dialogueUI.ChoiceSelected -= HandleChoiceSelected;
        dialogueUI.DialogueClosed -= HandleDialogueClosed;
        dialogueUI = null;
    }

    private void HandleAdvanceRequested()
    {
        if (!IsDialogueActive || story.currentChoices.Count > 0)
        {
            return;
        }

        if (story.canContinue)
        {
            AdvanceStory();
        }
        else
        {
            EndDialogue();
        }
    }

    private void HandleChoiceSelected(int choiceIndex)
    {
        if (!IsDialogueActive ||
            choiceIndex < 0 ||
            choiceIndex >= story.currentChoices.Count)
        {
            return;
        }

        story.ChooseChoiceIndex(choiceIndex);
        AdvanceStory();
    }

    private void HandleDialogueClosed()
    {
        if (IsDialogueActive)
        {
            FinishDialogueState();
        }
    }

    private void FinishDialogueState()
    {
        IsDialogueActive = false;
        ActiveNpc = null;
        speakerName = string.Empty;
        currentLine = string.Empty;
        activeKnotPath = string.Empty;
        DialogueEnded?.Invoke();
    }

    private void AdvanceStory()
    {
        currentLine = string.Empty;

        while (story.canContinue && string.IsNullOrWhiteSpace(currentLine))
        {
            currentLine = story.Continue().Trim();
        }

        if (string.IsNullOrWhiteSpace(currentLine) &&
            !story.canContinue &&
            story.currentChoices.Count == 0)
        {
            EndDialogue();
            return;
        }

        dialogueUI.ShowControlledDialogue(
            BuildDisplayText(),
            speakerName,
            BuildActionHint()
        );
        RecordDisplayedHint();
    }

    private void RecordDisplayedHint()
    {
        if (string.IsNullOrWhiteSpace(currentLine) ||
            JournalManager.Instance == null)
            return;

        foreach (string rawTag in story.currentTags)
        {
            string tag = rawTag?.Trim();
            if (tag == null)
                continue;

            if (activeKnotPath == "fellow_labmate" &&
                tag.StartsWith("journal_hint:", StringComparison.Ordinal))
            {
                string hintId = tag.Substring("journal_hint:".Length).Trim();
                if (!string.IsNullOrWhiteSpace(hintId))
                    JournalManager.Instance.AddHint(hintId);
            }
            else if (activeKnotPath == "senior_chemist_c_room4_arrival" &&
                tag.StartsWith("journal_discovery:", StringComparison.Ordinal))
            {
                string discoveryId = tag.Substring("journal_discovery:".Length).Trim();
                if (!string.IsNullOrWhiteSpace(discoveryId))
                    JournalManager.Instance.AddDiscovery(discoveryId);
            }
        }
    }

    private string BuildDisplayText()
    {
        StringBuilder displayText = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(speakerName))
        {
            displayText.Append("<b>");
            displayText.Append(speakerName);
            displayText.AppendLine("</b>");
        }

        if (!string.IsNullOrWhiteSpace(currentLine))
        {
            displayText.AppendLine(currentLine);
        }

        if (story.currentChoices.Count > 0)
        {
            displayText.AppendLine();

            for (int index = 0; index < story.currentChoices.Count; index++)
            {
                displayText.Append(index + 1);
                displayText.Append(". ");
                displayText.AppendLine(story.currentChoices[index].text.Trim());
            }
        }

        return displayText.ToString();
    }

    private string BuildActionHint()
    {
        if (story.currentChoices.Count > 0)
        {
            return $"Press 1-{story.currentChoices.Count} to choose";
        }

        return story.canContinue
            ? "Press E to continue"
            : "Press E to close";
    }

    private void PushGameContextToInk(EsterCheckResult? checkContext)
    {
        ProgressionState progressionState =
            LevelProgressionManager.Instance != null
                ? LevelProgressionManager.Instance.State
                : null;

        string roomId = progressionState != null
            ? progressionState.currentRoomId ?? string.Empty
            : string.Empty;
        string levelId = progressionState != null
            ? progressionState.currentLevelId ?? string.Empty
            : string.Empty;
        bool objectiveComplete =
            LevelProgressionManager.Instance != null &&
            !string.IsNullOrWhiteSpace(levelId) &&
            LevelProgressionManager.Instance.IsLevelCleared(levelId);
        LabmateMistakeSnapshot mistakeSnapshot =
            LabmateMistakeTracker.Instance != null
                ? LabmateMistakeTracker.Instance.GetSnapshot(levelId)
                : new LabmateMistakeSnapshot(0, string.Empty);

        SetInkVariable("current_room", roomId);
        SetInkVariable("current_level", levelId);
        SetInkVariable(
            "current_objective",
            JournalManager.Instance != null
                ? JournalManager.Instance.CurrentObjective ?? string.Empty
                : string.Empty
        );
        SetInkVariable("objective_complete", objectiveComplete);
        int hintCount = roomId == "room4" && LabmateMistakeTracker.Instance != null
            ? LabmateMistakeTracker.Instance.GetMistakeCount(levelId,
                mistakeSnapshot.MostRecentMistakeKey)
            : mistakeSnapshot.Count;
        SetInkVariable("mistake_count", hintCount);
        SetInkVariable(
            "last_mistake",
            mistakeSnapshot.MostRecentMistakeKey);
        EsterCheckResult check = checkContext ??
            EsterCheckResult.Invalid(string.Empty);
        SetInkVariable("checked_ester", check.IsValid
            ? check.ProductName : string.Empty);
        SetInkVariable("checked_product", check.IsValid
            ? check.ProductName : string.Empty);
        SetInkVariable("checked_scent", check.IsValid
            ? check.ScentDescription : string.Empty);
        SetInkVariable("check_accepted", check.IsValid && check.IsAccepted);
        SetInkVariable("check_valid", check.IsValid);
    }

    private void SetInkVariable(string variableName, object value)
    {
        if (story.variablesState.GlobalVariableExistsWithName(variableName))
        {
            story.variablesState[variableName] = value;
        }
    }

    private static void HandleInkError(string message, Ink.ErrorType errorType)
    {
        if (errorType == Ink.ErrorType.Warning)
        {
            Debug.LogWarning($"Ink: {message}");
        }
        else
        {
            Debug.LogError($"Ink: {message}");
        }
    }
}
