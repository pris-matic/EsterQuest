using System.Collections;
using TMPro;
using UnityEngine;

public enum ReactionStationAction
{
    RunModel,
    Reset
}

public sealed class ReactionPuzzleActionStation : InteractableObject
{
    [SerializeField] private ReactionPuzzleController controller;
    [SerializeField] private ReactionStationAction action;
    [TextArea(2, 4)]
    [SerializeField] private string playerThought;
    [SerializeField] private TMP_Text heaterStateLabel;
    [SerializeField] private SpriteRenderer heaterVisual;
    [SerializeField] private Sprite idleButtonSprite;
    [SerializeField] private Sprite pressedButtonSprite;
    private Coroutine buttonPress;

    private const float ButtonPressDuration = 0.16f;
    private static readonly Color HeaterOffColor = new Color(0.45f, 0.49f, 0.52f);
    private static readonly Color HeaterOnColor = new Color(0.95f, 0.55f, 0.24f);

    public ReactionStationAction Action => action;

    public void Configure(
        ReactionPuzzleController owner, ReactionStationAction stationAction,
        string successThought = null, TMP_Text heaterStateLabel = null)
    {
        UnsubscribeHeater();
        controller = owner;
        action = stationAction;
        playerThought = successThought;
        this.heaterStateLabel = heaterStateLabel;
        heaterVisual = transform.Find("Box")?.GetComponent<SpriteRenderer>();
        SubscribeHeater();
        SyncHeaterState();
    }

    private void OnEnable()
    {
        SubscribeHeater();
        SyncHeaterState();
    }

    public void ConfigureButtonArt(Sprite idle, Sprite pressed)
    {
        heaterVisual = transform.Find("Box").GetComponent<SpriteRenderer>();
        idleButtonSprite = idle;
        pressedButtonSprite = pressed;
        heaterVisual.sprite = idle;
        SyncHeaterState();
    }

    private void OnDisable()
    {
        UnsubscribeHeater();
        if (buttonPress == null) return;
        StopCoroutine(buttonPress);
        buttonPress = null;
        heaterVisual.sprite = idleButtonSprite;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (controller == null)
        {
            Show(interactionUI, "Reaction model is unavailable.");
            return;
        }

        if (Application.isPlaying && pressedButtonSprite != null && isActiveAndEnabled)
        {
            if (buttonPress != null) StopCoroutine(buttonPress);
            buttonPress = StartCoroutine(ShowButtonPress());
            GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
        }

        if (action == ReactionStationAction.Reset)
        {
            if (controller.IsSolved)
            {
                Show(interactionUI,
                    "This reaction model is complete. Review the products.");
                return;
            }

            controller.ResetAttempt();
            SyncHeaterState();
            if (pressedButtonSprite == null)
                GameAudioController.PlayCue(GameAudioController.Cue.UiClick);
            if (controller.StructureBench != null) return;
            Show(interactionUI, "Model reset to its starting layout.");
            return;
        }

        ReactionEvaluationResult result = controller.RunModel();
        SyncHeaterState();
        if (result.Status == ReactionEvaluationStatus.Produced)
            GameAudioController.PlayCue(GameAudioController.Cue.EsterificationModel);
        else if (result.Status == ReactionEvaluationStatus.HeaterTurnedOff)
            GameAudioController.PlayCue(GameAudioController.Cue.LeverSwitch);
        else if (result.Status == ReactionEvaluationStatus.Incorrect)
            GameAudioController.PlayCue(GameAudioController.Cue.GentleIncorrect);
        if (controller.StructureBench != null)
        {
            if (result.Status != ReactionEvaluationStatus.Produced)
                controller.StructureBench.Report(result.Message);
            if (result.Status == ReactionEvaluationStatus.Produced &&
                controller.CurrentRecipe != null)
                Show(interactionUI,
                    "I notice a " + controller.CurrentRecipe.scentDescription +
                    " scent. I should show B what the model made.");
            else
                Show(interactionUI, result.Message);
            return;
        }
        if (result.Status == ReactionEvaluationStatus.Produced &&
            controller.CurrentRecipe != null)
        {
            Show(interactionUI,
                "I notice a " + controller.CurrentRecipe.scentDescription +
                " scent. I should show B what the model made.");
            return;
        }

        Show(interactionUI, result.Message);
    }

    private void SyncHeaterState()
    {
        if (idleButtonSprite != null)
        {
            promptText = action == ReactionStationAction.RunModel ? "E Run" : "E Reset";
            return;
        }
        if (action != ReactionStationAction.RunModel)
        {
            promptText = "Press E to reset model";
            return;
        }
        if (controller != null && controller.StructureBench != null)
        {
            promptText = "Press E to run assembled model";
            return;
        }
        bool on = controller != null && controller.IsHeaterOn;
        promptText = on
            ? "Press E to turn heater off"
            : "Press E to turn heater on";
        if (heaterStateLabel != null)
            heaterStateLabel.text = on ? "Heater: ON" : "Heater: OFF";
        if (heaterVisual != null)
            heaterVisual.color = on ? HeaterOnColor : HeaterOffColor;
    }

    private IEnumerator ShowButtonPress()
    {
        heaterVisual.sprite = pressedButtonSprite;
        yield return new WaitForSecondsRealtime(ButtonPressDuration);
        heaterVisual.sprite = idleButtonSprite;
        buttonPress = null;
    }

    private void SubscribeHeater()
    {
        if (action == ReactionStationAction.RunModel && controller != null)
        {
            controller.HeaterStateChanged -= HandleHeaterStateChanged;
            controller.HeaterStateChanged += HandleHeaterStateChanged;
        }
    }

    private void UnsubscribeHeater()
    {
        if (controller != null)
            controller.HeaterStateChanged -= HandleHeaterStateChanged;
    }

    private void HandleHeaterStateChanged(bool _) => SyncHeaterState();

    private static void Show(
        InteractionUI interactionUI,
        string message)
    {
        if (DialogueBoxUI.Instance != null)
        {
            DialogueBoxUI.Instance.ShowPlayerMonologue(message);
        }
        else
        {
            interactionUI?.ShowMessage(message);
        }
    }
}
