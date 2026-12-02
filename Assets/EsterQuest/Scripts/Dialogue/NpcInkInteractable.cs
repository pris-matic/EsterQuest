using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NpcInkInteractable : InteractableObject
{
    [Header("NPC Dialogue")]
    [SerializeField] private string speakerName = "NPC";
    [SerializeField] private string inkKnot;
    [SerializeField] private GameObject interactionIndicator;

    [Header("Optional Automatic Dialogue")]
    [SerializeField] private bool autoStart;
    [SerializeField] private string autoStartLevelId;
    [SerializeField] private string automaticDialogueKey;

    private bool automaticDialogueFinished;

    private void Start()
    {
        SetInteractionFocus(false);

        if (autoStart)
        {
            StartCoroutine(WaitForAutomaticDialogue());
        }
    }

    public void Configure(
        string displayName,
        string knotPath,
        GameObject indicator,
        bool shouldAutoStart = false,
        string requiredLevelId = "",
        string autoDialogueKey = ""
    )
    {
        speakerName = displayName;
        inkKnot = knotPath;
        interactionIndicator = indicator;
        autoStart = shouldAutoStart;
        autoStartLevelId = requiredLevelId;
        automaticDialogueKey = autoDialogueKey;
        promptText = $"Press E to talk to {displayName}";
        interactionMessage = $"{displayName} is not ready to talk yet.";

        SetInteractionFocus(false);
    }

    public void SetDialogueKnot(string knotPath)
    {
        if (!string.IsNullOrWhiteSpace(knotPath)) inkKnot = knotPath;
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        if (interactionIndicator != null)
        {
            // The player interactor draws the shared cue for NPCs.
            interactionIndicator.SetActive(false);
        }
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (!BeginConversation())
        {
            base.Interact(interactionUI);
        }
    }

    public bool BeginConversation(string automaticKey = null)
    {
        if (InkDialogueController.Instance == null)
        {
            Debug.LogWarning(
                $"{gameObject.name} could not find InkDialogueController."
            );
            return false;
        }

        return InkDialogueController.Instance.StartDialogue(
            speakerName,
            inkKnot,
            automaticKey,
            this
        );
    }

    private IEnumerator WaitForAutomaticDialogue()
    {
        while (!automaticDialogueFinished)
        {
            InkDialogueController controller = InkDialogueController.Instance;
            LevelProgressionManager progression =
                LevelProgressionManager.Instance;

            if (controller == null || progression == null ||
                DialogueBoxUI.Instance == null)
            {
                yield return null;
                continue;
            }

            // Adjacent rooms are loaded additively. Their introductions must
            // wait until that room actually becomes the active scene.
            if (SceneManager.GetActiveScene().handle != gameObject.scene.handle)
            {
                yield return null;
                continue;
            }

            if (controller.HasPlayedAutomaticDialogue(automaticDialogueKey))
            {
                automaticDialogueFinished = true;
                yield break;
            }

            string currentLevelId = progression.State != null
                ? progression.State.currentLevelId
                : string.Empty;

            if (!string.IsNullOrWhiteSpace(autoStartLevelId) &&
                currentLevelId != autoStartLevelId)
            {
                yield return null;
                continue;
            }

            // Let the level entry code publish its objective before Ink reads it.
            yield return null;

            if (controller.IsDialogueActive || DialogueBoxUI.Instance.IsOpen)
            {
                yield return null;
                continue;
            }

            automaticDialogueFinished = BeginConversation(
                automaticDialogueKey
            );

            if (!automaticDialogueFinished)
            {
                yield return null;
            }
        }
    }
}
