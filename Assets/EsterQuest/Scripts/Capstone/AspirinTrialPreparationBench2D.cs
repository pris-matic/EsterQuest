using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AspirinTrialPreparationAction
{
    ReceiveStarter,
    TareBalance,
    AddStarter,
    RemoveStarter,
    MarkFlaskWet,
    DryFlask,
    SealAndDispatch,
    LoadSynthesis,
    ResetPreparation
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialPreparationBench2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialPreparationAction action;
    [SerializeField] private AspirinTrialHandoffBelt2D incomingBelt;
    [SerializeField] private AspirinTrialHandoffBelt2D outgoingBelt;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private TMP_Text massReadout;
    [SerializeField] private float massRateGramsPerSecond = 0.4f;
    [SerializeField] private float correctionGrams = 0.05f;
    [SerializeField] private Color idleColor = new Color(0.35f, 0.38f, 0.69f);

    private PlayerController player;
    private bool focused;
    private bool adding;
    private bool taring;
    private bool utilityStyle;
    private float tareElapsed;
    private const float TareDurationSeconds = 0.35f;
    private int startedSelectionVersion;
    private int startedPreparationVersion;

    public AspirinTrialPreparationAction Action => action;
    public bool IsAdding => adding;
    public void UseUtilityStyle()
    {
        utilityStyle = true;
        Refresh();
    }
    public override string PromptText => action == AspirinTrialPreparationAction.AddStarter
        ? (taring ? "Hold E: TARING balance" :
            "Hold E: weigh starter (" + MassText + ")")
        : "E: " + ActionText;

    private string MassText => owner == null ? "0.00 g" :
        owner.PreparationMassGrams.ToString("F2") + " g";

    private string ActionText => action == AspirinTrialPreparationAction.ReceiveStarter
        ? "receive current starter" :
        action == AspirinTrialPreparationAction.TareBalance ? "tare balance" :
        action == AspirinTrialPreparationAction.RemoveStarter
            ? "remove " + correctionGrams.ToString("F2") + " g" :
        action == AspirinTrialPreparationAction.MarkFlaskWet ? "rinse flask (leaves it wet)" :
        action == AspirinTrialPreparationAction.DryFlask ? "dry flask at rack" :
        action == AspirinTrialPreparationAction.SealAndDispatch ? "load starter into flask" :
        action == AspirinTrialPreparationAction.LoadSynthesis ? "receive loaded flask" :
        "reset preparation";

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialPreparationAction operation, SpriteRenderer visual,
        TMP_Text label, AspirinTrialHandoffBelt2D inbound = null,
        AspirinTrialHandoffBelt2D outbound = null, TMP_Text balanceDisplay = null,
        float gramsPerSecond = 0.4f, float removalGrams = 0.05f)
    {
        owner = controller;
        action = operation;
        incomingBelt = inbound;
        outgoingBelt = outbound;
        art = visual;
        statusLabel = label;
        massReadout = balanceDisplay;
        massRateGramsPerSecond = Mathf.Max(0.01f, gramsPerSecond);
        correctionGrams = Mathf.Max(0.01f, removalGrams);
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (InkDialogueController.Instance?.IsDialogueActive == true ||
            DialogueBoxUI.Instance?.IsOpen == true) return;

        bool okay;
        switch (action)
        {
            case AspirinTrialPreparationAction.ReceiveStarter:
            {
                int token = owner.State.SelectionVersion;
                if (incomingBelt == null || !incomingBelt.HasArrived(token))
                {
                    owner.Notice("Wait for the current starter at the receiving end.");
                    okay = false;
                    break;
                }
                okay = owner.ReceiveStarterAtPreparation();
                if (okay) incomingBelt.TryConsume(token);
                break;
            }
            case AspirinTrialPreparationAction.TareBalance:
                okay = owner.TarePreparationBalance();
                break;
            case AspirinTrialPreparationAction.AddStarter:
                okay = BeginAdding();
                break;
            case AspirinTrialPreparationAction.RemoveStarter:
                okay = owner.AdjustChargeMass(-correctionGrams);
                break;
            case AspirinTrialPreparationAction.MarkFlaskWet:
                okay = owner.MarkPreparationFlaskWet();
                break;
            case AspirinTrialPreparationAction.DryFlask:
                okay = owner.DryPreparationFlask();
                break;
            case AspirinTrialPreparationAction.SealAndDispatch:
                okay = SealAndDispatch();
                break;
            case AspirinTrialPreparationAction.LoadSynthesis:
            {
                int token = owner.State.PreparationVersion;
                if (outgoingBelt == null || !outgoingBelt.HasArrived(token))
                {
                    owner.Notice("Wait for the loaded flask at this receiving end.");
                    okay = false;
                    break;
                }
                if (!owner.HoldPreparedCharge())
                {
                    okay = false;
                    break;
                }
                okay = owner.LoadSynthesis();
                if (okay) outgoingBelt.TryConsume(token);
                break;
            }
            default:
                okay = owner.ResetPreparation();
                if (okay) outgoingBelt?.Invalidate();
                break;
        }
        if (!okay) ui?.ShowMessage(owner.LastNotice);
        Refresh();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        if (!focused) CancelAdding();
        Refresh();
    }

    private bool BeginAdding()
    {
        if (owner.State.CurrentStarterCarrier == null ||
            !ReferenceEquals(owner.State.ReceivedPreparationCarrier,
                owner.State.CurrentStarterCarrier))
        {
            owner.Notice("Receive the current starter at the preparation bench first.");
            return false;
        }
        if (owner.State.CurrentPreparedCharge != null)
        {
            owner.Notice("The starter is already sealed in the flask.");
            return false;
        }
        startedSelectionVersion = owner.State.SelectionVersion;
        startedPreparationVersion = owner.State.PreparationVersion;
        adding = true;
        taring = !owner.PreparationBalanceTared;
        tareElapsed = 0f;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        player?.SetMovementLocked(this, true);
        return true;
    }

    private bool SealAndDispatch()
    {
        if (outgoingBelt == null)
        {
            owner.Notice("The loaded-flask belt is not connected.");
            return false;
        }
        if (owner.State.CurrentPreparedCharge == null &&
            !owner.SealPreparedCharge()) return false;

        int token = owner.State.PreparationVersion;
        if (outgoingBelt.HasSeenVersion(token))
        {
            owner.Notice("This loaded flask has already been sent.");
            return false;
        }
        if (outgoingBelt.Dispatch(token, "LOADED FLASK",
                new Color(0.83f, 0.72f, 0.48f))) return true;
        owner.Notice("The loaded flask could not enter the belt.");
        return false;
    }

    private void Update()
    {
        AdvanceAdding(Time.deltaTime,
            Keyboard.current != null && Keyboard.current.eKey.isPressed);
        Refresh();
    }

    private void AdvanceAdding(float seconds, bool held)
    {
        if (!adding) return;
        bool valid = held && focused && owner != null && owner.IsActiveRoom &&
            owner.State.SelectionVersion == startedSelectionVersion &&
            owner.State.PreparationVersion == startedPreparationVersion &&
            (taring || owner.PreparationBalanceTared) &&
            owner.State.CurrentStarterCarrier != null &&
            ReferenceEquals(owner.State.ReceivedPreparationCarrier,
                owner.State.CurrentStarterCarrier) &&
            owner.State.CurrentPreparedCharge == null &&
            InkDialogueController.Instance?.IsDialogueActive != true &&
            DialogueBoxUI.Instance?.IsOpen != true;
        if (!valid)
        {
            CancelAdding();
            Refresh();
            return;
        }
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return;
        if (taring)
        {
            tareElapsed += seconds;
            if (tareElapsed >= TareDurationSeconds)
            {
                if (!owner.TarePreparationBalance()) CancelAdding();
                else taring = false;
            }
            // Show the completed zero reading before the next addition frame.
        }
        else if (!owner.AdjustChargeMass(massRateGramsPerSecond * seconds))
            CancelAdding();
        Refresh();
    }

    private void CancelAdding()
    {
        adding = false;
        taring = false;
        tareElapsed = 0f;
        player?.SetMovementLocked(this, false);
    }

    private void OnDisable() => CancelAdding();
    private void OnDestroy() => CancelAdding();

    private void Refresh()
    {
        if (art != null)
        {
            bool usefulNow = action == AspirinTrialPreparationAction.RemoveStarter
                ? owner != null && owner.PreparationMassGrams > 0f :
                action == AspirinTrialPreparationAction.DryFlask
                    ? owner != null && !owner.PreparationFlaskDry :
                action == AspirinTrialPreparationAction.ResetPreparation
                    ? owner != null && (owner.PreparationMassGrams > 0f ||
                        owner.State.CurrentPreparedCharge != null) : false;
            Color resting = utilityStyle && !usefulNow
                ? Color.Lerp(idleColor, Color.white, 0.55f) : idleColor;
            art.color = focused ? new Color(1f, 0.91f, 0.36f) : resting;
        }
        // Intake and correction controls may share this label in saved scenes.
        // Only the balance control owns its tare and mass presentation.
        if (massReadout != null && action == AspirinTrialPreparationAction.AddStarter)
        {
            string mass = "BALANCE " + (taring ? "TARING" : MassText) + " / POSTED 1.00 g";
            if (massReadout.text != mass) massReadout.text = mass;
        }
        if (statusLabel == null || owner == null) return;
        string next = action == AspirinTrialPreparationAction.AddStarter
            ? "BALANCE\n" + (taring ? "TARING" :
                (adding ? "FILLING " : "HOLD E · ") + MassText) :
            action == AspirinTrialPreparationAction.TareBalance
                ? "TARE BALANCE\n" + (owner.PreparationBalanceTared ? "ZEROED" : "E TARE") :
            action == AspirinTrialPreparationAction.MarkFlaskWet
                ? "RINSE FLASK\n" + (owner.PreparationFlaskDry ? "E RINSE" : "WET") :
            action == AspirinTrialPreparationAction.DryFlask
                ? "DRYING RACK\n" + (owner.PreparationFlaskDry ? "FLASK DRY" : "E DRY") :
            action == AspirinTrialPreparationAction.ReceiveStarter
                ? "STARTER INTAKE\n" + (incomingBelt != null &&
                    incomingBelt.HasArrived(owner.State.SelectionVersion) ? "E RECEIVE" : "WAITING") :
            action == AspirinTrialPreparationAction.LoadSynthesis
                ? "LOADED FLASK\n" + (outgoingBelt != null &&
                    outgoingBelt.HasArrived(owner.State.PreparationVersion) ? "E RECEIVE" : "WAITING") :
            ActionText.ToUpperInvariant() + "\nE OPERATE";
        if (statusLabel.text != next) statusLabel.text = next;
    }
}
