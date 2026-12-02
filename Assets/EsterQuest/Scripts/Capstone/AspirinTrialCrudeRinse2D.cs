using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AspirinTrialCrudeAction
{
    AddIceWater,
    RinseCold,
    RinseHot
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialCrudeRinse2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialCrudeAction action;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private SpriteRenderer progressFill;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private Vector3 fullProgressScale;
    [SerializeField] private float rinseSeconds = 0.9f;
    [SerializeField] private Color idleColor = new Color(0.12f, 0.50f, 0.42f);

    private AspirinTrialHoldProgress hold;
    private PlayerController player;
    private AspirinTrialJar startedJar;
    private int startedSendVersion;
    private bool focused;

    public AspirinTrialCrudeAction Action => action;
    public bool IsRinsing => hold != null && hold.IsActive;
    public override string PromptText => action == AspirinTrialCrudeAction.AddIceWater
        ? "E: add ice water to the fed reaction mixture" :
        action == AspirinTrialCrudeAction.RinseCold
            ? "Hold E: first cold rinse of collected solid" :
            "Hold E: hot rinse of collected solid";

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialCrudeAction operation, SpriteRenderer visual,
        TMP_Text label, SpriteRenderer progress = null,
        float holdSeconds = 0.9f)
    {
        owner = controller;
        action = operation;
        art = visual;
        statusLabel = label;
        progressFill = progress;
        rinseSeconds = Mathf.Max(0.1f, holdSeconds);
        hold = new AspirinTrialHoldProgress(rinseSeconds);
        if (progressFill != null)
            fullProgressScale = progressFill.transform.localScale;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (InkDialogueController.Instance?.IsDialogueActive == true ||
            DialogueBoxUI.Instance?.IsOpen == true) return;

        if (action == AspirinTrialCrudeAction.AddIceWater)
        {
            if (!owner.AddWater()) ui?.ShowMessage(owner.LastNotice);
            Refresh();
            return;
        }
        AspirinTrialJar jar = owner.State.CurrentJar;
        if (jar == null || !jar.HasRetainedCrystals)
        {
            owner.Notice("Only collected retained solid can receive a first rinse.");
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        if (owner.CrudeFirstRinse != AspirinTrialRinse.Unset)
        {
            owner.Notice("The current crude solid already has its first rinse.");
            ui?.ShowMessage(owner.LastNotice);
            return;
        }

        if (hold == null) hold = new AspirinTrialHoldProgress(rinseSeconds);
        hold.Begin();
        startedJar = jar;
        startedSendVersion = owner.State.SendVersion;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        player?.SetMovementLocked(this, true);
        Refresh();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        if (!focused) CancelRinse();
        Refresh();
    }

    private void Update()
    {
        if (IsRinsing)
        {
            bool keyHeld = Keyboard.current != null && Keyboard.current.eKey.isPressed;
            bool valid = keyHeld && focused && owner != null && owner.IsActiveRoom &&
                owner.State.SendVersion == startedSendVersion &&
                ReferenceEquals(owner.State.CurrentJar, startedJar) &&
                startedJar != null && startedJar.HasRetainedCrystals &&
                owner.CrudeFirstRinse == AspirinTrialRinse.Unset &&
                InkDialogueController.Instance?.IsDialogueActive != true &&
                DialogueBoxUI.Instance?.IsOpen != true;
            if (!valid) CancelRinse();
            else if (hold.Advance(Time.deltaTime, true))
            {
                player?.SetMovementLocked(this, false);
                owner.RinseCrude(action == AspirinTrialCrudeAction.RinseCold
                    ? AspirinTrialRinse.Cold : AspirinTrialRinse.Hot);
                startedJar = null;
            }
        }
        Refresh();
    }

    private void CancelRinse()
    {
        hold?.Cancel();
        startedJar = null;
        player?.SetMovementLocked(this, false);
    }

    private void OnDisable() => CancelRinse();
    private void OnDestroy() => CancelRinse();

    private void Refresh()
    {
        if (art != null)
            art.color = focused ? new Color(1f, 0.91f, 0.36f) : idleColor;
        if (progressFill != null)
        {
            if (fullProgressScale.x <= 0f || fullProgressScale.y <= 0f)
            {
                Vector3 spriteSize = progressFill.sprite != null
                    ? progressFill.sprite.bounds.size : Vector3.one;
                fullProgressScale = new Vector3(1.4f / spriteSize.x,
                    0.16f / spriteSize.y, 1f);
            }
            progressFill.enabled = IsRinsing;
            progressFill.transform.localScale = new Vector3(
                fullProgressScale.x * Mathf.Max(0.01f,
                    hold == null ? 0f : hold.Fraction),
                fullProgressScale.y, fullProgressScale.z);
        }
        if (statusLabel == null || owner == null) return;
        string next = action == AspirinTrialCrudeAction.AddIceWater
            ? "ICE WATER\n" + (owner.IsWaterAdded ? "ADDED" : "E ADD") :
            (action == AspirinTrialCrudeAction.RinseCold
                ? "FIRST COLD RINSE\n" : "HOT RINSE\n") +
            (IsRinsing ? "HOLD " + Mathf.RoundToInt(hold.Fraction * 100f) + "%" :
                owner.CrudeFirstRinse == AspirinTrialRinse.Unset
                    ? "HOLD E" : owner.CrudeFirstRinse.ToString().ToUpperInvariant());
        if (statusLabel.text != next) statusLabel.text = next;
    }
}
