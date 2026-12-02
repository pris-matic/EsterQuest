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
    public bool LastDialogueCompletedNaturally { get; private set; }
    public NpcInkInteractable ActiveNpc { get; private set; }

    public event Action DialogueStarted;
    public event Action DialogueEnded;

    private readonly HashSet<string> playedAutomaticDialogueKeys = new();

    private Story story;
    private DialogueBoxUI dialogueUI;
    private string speakerName;
    private string currentLine;
    private string activeKnotPath;
    private bool endingNaturally;
    private bool showingPlayerChoice;
    private NpcSpriteAnimator2D speakingAnimator;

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
        RestoreNpcFacing();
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
            PushGameContextToInk(checkContext, knotPath);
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
        LastDialogueCompletedNaturally = false;
        endingNaturally = false;
        showingPlayerChoice = false;
        IsDialogueActive = true;
        if (npc != null && npc.TryGetComponent(out speakingAnimator))
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null) speakingAnimator.FaceDuringConversation(player.transform.position);
        }
        DialogueStarted?.Invoke();
        AdvanceStory();
        return true;
    }

    public bool HasPlayedAutomaticDialogue(string dialogueKey)
    {
        return !string.IsNullOrWhiteSpace(dialogueKey) &&
            playedAutomaticDialogueKeys.Contains(dialogueKey);
    }

    // Read a dialogue variable for non-puzzle context when needed.
    public bool TryGetStringVariable(string name, out string value)
    {
        value = string.Empty;
        if (!InitializeStory() || string.IsNullOrWhiteSpace(name) ||
            !story.variablesState.GlobalVariableExistsWithName(name)) return false;
        value = story.variablesState[name]?.ToString() ?? string.Empty;
        return true;
    }

    public void EndDialogue()
    {
        CloseDialogue(false);
    }

    private void CompleteDialogue()
    {
        CloseDialogue(true);
    }

    private void CloseDialogue(bool naturally)
    {
        if (!IsDialogueActive)
        {
            return;
        }

        endingNaturally = naturally;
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
        dialogueUI.AdvanceRequested += AdvanceDialogue;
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

        dialogueUI.AdvanceRequested -= AdvanceDialogue;
        dialogueUI.ChoiceSelected -= HandleChoiceSelected;
        dialogueUI.DialogueClosed -= HandleDialogueClosed;
        dialogueUI = null;
    }

    public void AdvanceDialogue()
    {
        if (!IsDialogueActive)
        {
            return;
        }

        if (showingPlayerChoice)
        {
            showingPlayerChoice = false;
            AdvanceStory();
            return;
        }

        if (story.currentChoices.Count > 0)
            return;

        if (story.canContinue)
        {
            AdvanceStory();
        }
        else
        {
            CompleteDialogue();
        }
    }

    private void HandleChoiceSelected(int choiceIndex)
    {
        if (!IsDialogueActive || showingPlayerChoice ||
            choiceIndex < 0 ||
            choiceIndex >= story.currentChoices.Count)
        {
            return;
        }

        string choiceText = story.currentChoices[choiceIndex].text.Trim();
        story.ChooseChoiceIndex(choiceIndex);
        showingPlayerChoice = true;
        dialogueUI.ShowControlledDialogue(
            $"<b>Player</b>\n{choiceText}",
            "Player",
            "Press E to continue",
            null,
            GetPlayerChoiceMood(choiceText));
    }

    private static DialoguePortraitMood GetPlayerChoiceMood(string choiceText)
    {
        if (choiceText.EndsWith("?", StringComparison.Ordinal))
            return DialoguePortraitMood.Thinking;

        if (choiceText.StartsWith("I am ready", StringComparison.OrdinalIgnoreCase) ||
            choiceText.Equals("I'll take a look around.", StringComparison.OrdinalIgnoreCase) ||
            choiceText.Equals("I'll begin.", StringComparison.OrdinalIgnoreCase))
            return DialoguePortraitMood.Happy;

        return DialoguePortraitMood.Neutral;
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
        LastDialogueCompletedNaturally = endingNaturally;
        endingNaturally = false;
        IsDialogueActive = false;
        RestoreNpcFacing();
        ActiveNpc = null;
        speakerName = string.Empty;
        currentLine = string.Empty;
        activeKnotPath = string.Empty;
        showingPlayerChoice = false;
        DialogueEnded?.Invoke();
    }

    private void RestoreNpcFacing()
    {
        if (speakingAnimator != null) speakingAnimator.EndConversationFacing();
        speakingAnimator = null;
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
            CompleteDialogue();
            return;
        }

        string currentSpeaker = GetCurrentSpeaker();
        dialogueUI.ShowControlledDialogue(
            BuildDisplayText(currentSpeaker),
            currentSpeaker,
            BuildActionHint(),
            GetCurrentChoices(),
            GetCurrentPortraitMood(currentSpeaker)
        );
        RecordDisplayedHint();
    }

    private string GetCurrentSpeaker()
    {
        const string prefix = "speaker:";
        foreach (string rawTag in story.currentTags)
        {
            string tag = rawTag?.Trim();
            if (tag?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) != true) continue;
            string speaker = tag.Substring(prefix.Length).Trim();
            if (speaker.Length > 0) return speaker;
        }
        return speakerName;
    }

    private DialoguePortraitMood GetCurrentPortraitMood(string currentSpeaker)
    {
        foreach (string rawTag in story.currentTags)
        {
            string tag = rawTag?.Trim();
            if (tag == null ||
                !tag.StartsWith("portrait:", StringComparison.OrdinalIgnoreCase))
                continue;

            string name = tag.Substring("portrait:".Length).Trim();
            if (Enum.TryParse(name, true, out DialoguePortraitMood mood))
                return mood;
        }

        if (activeKnotPath == "fellow_labmate")
        {
            if (story.variablesState["objective_complete"] is bool complete &&
                complete)
                return DialoguePortraitMood.Happy;
            if (story.variablesState["mistake_count"] is int mistakes &&
                mistakes > 0)
                return DialoguePortraitMood.Thinking;
        }

        if (currentSpeaker == "Mentor" &&
            activeKnotPath != "mentor_room6_intro" &&
            activeKnotPath.StartsWith("mentor_room6_", StringComparison.Ordinal))
            return DialoguePortraitMood.Thinking;

        return DialoguePortraitMood.Neutral;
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
            else if (tag.StartsWith("journal_discovery:", StringComparison.Ordinal))
            {
                string discoveryId = tag.Substring("journal_discovery:".Length).Trim();
                if (!string.IsNullOrWhiteSpace(discoveryId))
                    JournalManager.Instance.AddDiscovery(discoveryId);
            }
            else if (tag == "journal_room3_reveal:last" &&
                LastAcceptedEster() is CheckedEsterObservation accepted)
                JournalManager.Instance.AddDiscovery(accepted.journalId);
            else if (tag == "journal_room3_reveal:all" &&
                LevelProgressionManager.Instance?.State.checkedEsters is
                    List<CheckedEsterObservation> results)
            {
                foreach (CheckedEsterObservation result in results)
                    JournalManager.Instance.AddDiscovery(result.journalId);
            }
        }
    }

    private string BuildDisplayText(string currentSpeaker)
    {
        StringBuilder displayText = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(currentSpeaker))
        {
            displayText.Append("<b>");
            displayText.Append(currentSpeaker);
            displayText.AppendLine("</b>");
        }

        if (!string.IsNullOrWhiteSpace(currentLine))
        {
            displayText.AppendLine(currentLine);
        }

        return displayText.ToString();
    }

    private IReadOnlyList<string> GetCurrentChoices()
    {
        if (story.currentChoices.Count == 0)
            return null;

        List<string> choices = new List<string>(story.currentChoices.Count);
        foreach (Choice choice in story.currentChoices)
            choices.Add(choice.text.Trim());
        return choices;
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

    private void PushGameContextToInk(EsterCheckResult? checkContext, string knotPath)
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
        if (roomId == "room2" && knotPath == "senior_chemist_a_room2_arrival")
        {
            string zone = FindAnyObjectByType<RoomCameraZoneBinder>()?.CurrentZone?.ZoneId;
            if (zone != null && zone.StartsWith("room2_", StringComparison.Ordinal))
                levelId = "room2_level" + zone.Substring("room2_".Length);
        }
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
        SetInkVariable("room4_crude_ready",
            progressionState?.room4CrudeState == Room4CrudeState.ReadyForPickup);
        int hintCount = LabmateMistakeTracker.Instance != null
            ? LabmateMistakeTracker.Instance.GetMistakeCount(levelId,
                mistakeSnapshot.MostRecentMistakeKey)
            : 0;
        SetInkVariable("mistake_count", hintCount);
        SetInkVariable(
            "last_mistake",
            mistakeSnapshot.MostRecentMistakeKey);
        int activeStation = 0;
        int room6HandoffDestination = 0;
        bool room6ReviewComplete = false;
        if (roomId == "room6")
        {
            AspirinTrialController2D trial =
                FindFirstObjectByType<AspirinTrialController2D>();
            if (trial != null && trial.IsActiveRoom)
            {
                AspirinTrialState state = trial.State;
                activeStation = state.ActiveStation;
                if (state.ObjectivePhase == AspirinTrialPhase.FeedReaction)
                    room6HandoffDestination = 4;
                else if (state.CurrentJar != null &&
                    state.FedPolishingJar != state.CurrentJar)
                    room6HandoffDestination = state.CurrentJar.HasRetainedCrystals ? 5 : 6;
                room6ReviewComplete = state.MentorHasCurrentSample ||
                    (objectiveComplete && state.CurrentStarterCarrier == null &&
                     state.HeldStarterCandidate == AspirinTrialStarter.None);
            }
        }
        SetInkVariable("room6_active_station", activeStation);
        SetInkVariable("room6_handoff_destination", room6HandoffDestination);
        SetInkVariable("room6_review_complete", room6ReviewComplete);
        EsterCheckResult check = checkContext ??
            EsterCheckResult.Invalid(string.Empty);
        SetInkVariable("checked_ester", check.IsValid
            ? check.ProductName : string.Empty);
        SetInkVariable("checked_product", check.IsValid
            ? check.ProductName : string.Empty);
        SetInkVariable("checked_scent", check.IsValid
            ? check.ScentDescription : string.Empty);
        SetInkVariable("checked_ester_mismatch", check.MismatchedSides.ToString());
        SetInkVariable("check_accepted", check.IsValid && check.IsAccepted);
        SetInkVariable("check_valid", check.IsValid);
        bool room3Finished = LevelProgressionManager.Instance?.IsLevelCleared("room3_level3") == true;
        SetInkVariable("room3_last_checked_ester",
            room3Finished ? LastAcceptedEster()?.productName ?? string.Empty : string.Empty);
        string esterRecap = string.Empty;
        if (room3Finished && progressionState?.checkedEsters is List<CheckedEsterObservation> observations)
            esterRecap = string.Join(", ", observations.ConvertAll(item => item.productName));
        SetInkVariable("room3_checked_ester_recap", esterRecap);
    }

    private static CheckedEsterObservation LastAcceptedEster() =>
        LevelProgressionManager.Instance?.State.checkedEsters?.FindLast(item => item.accepted);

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
