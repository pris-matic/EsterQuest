using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AspirinTrialDosingAction
{
    MeasurePartner,
    DiscardMeasuredPartner,
    PourPartner,
    AddCatalystDrop,
    SelectPhosphoricSource,
    SelectWaterSource,
    ChargeCatalystDropper
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialDosingStand2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialDosingAction action;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private SpriteRenderer cylinderFill;
    [SerializeField] private SpriteRenderer flaskFill;
    [SerializeField] private SpriteRenderer pourBeat;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private float millilitresPerSecond = 0.8f;
    [SerializeField] private float cylinderDisplayCapacityMl = 4f;
    [SerializeField] private Vector3 fullCylinderScale;
    [SerializeField] private Vector3 fullFlaskScale;
    [SerializeField] private Color idleColor = new Color(0.66f, 0.35f, 0.17f);

    private PlayerController player;
    private bool focused;
    private bool measuring;
    private bool dropping;
    private bool utilityStyle;
    private float dropElapsed;
    private float pourBeatUntil;
    private const float DropIntervalSeconds = 0.55f;
    private AspirinTrialPreparedCharge startedDropCharge;
    private int startedDropSelectionVersion;
    private int startedDropPreparationVersion;
    private int startedSelectionVersion;
    private int startedPreparationVersion;
    private int startedInputVersion;

    public AspirinTrialDosingAction Action => action;
    public bool IsMeasuring => measuring;
    public bool IsDropping => dropping;
    public void UseUtilityStyle()
    {
        utilityStyle = true;
        Refresh();
    }
    public override string PromptText => action == AspirinTrialDosingAction.MeasurePartner
        ? "Hold E: fill cylinder (" + MeasuredText + ")"
        : action == AspirinTrialDosingAction.DiscardMeasuredPartner
            ? "E: discard measured liquid before pouring" :
        action == AspirinTrialDosingAction.PourPartner
            ? "E: pour measured liquid into flask" :
        action == AspirinTrialDosingAction.SelectPhosphoricSource
            ? "E: choose phosphoric acid source" :
        action == AspirinTrialDosingAction.SelectWaterSource
            ? "E: choose water source" :
        action == AspirinTrialDosingAction.ChargeCatalystDropper
            ? "E: charge the dropper from the selected source" :
            "E: one catalyst drop; hold E: counted drops";

    private string MeasuredText => owner == null ? "0.00 mL" :
        owner.MeasuredPartnerVolumeMl.ToString("F2") + " mL";

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialDosingAction operation, SpriteRenderer visual,
        TMP_Text label, SpriteRenderer liquidFill = null,
        float mlPerSecond = 0.8f, float displayCapacityMl = 4f)
    {
        owner = controller;
        action = operation;
        art = visual;
        statusLabel = label;
        cylinderFill = liquidFill;
        millilitresPerSecond = Mathf.Max(0.01f, mlPerSecond);
        cylinderDisplayCapacityMl = Mathf.Max(2f, displayCapacityMl);
        if (cylinderFill != null)
            fullCylinderScale = cylinderFill.transform.localScale;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public void BindPourVisual(SpriteRenderer fill, SpriteRenderer beat)
    {
        // The saved empty flask is deliberately scaled almost flat. A scene
        // refresh must not reinterpret that empty height as the full height.
        if (fill != null && (flaskFill != fill ||
            fullFlaskScale.x <= 0f || fullFlaskScale.y <= 0f))
            fullFlaskScale = fill.transform.localScale;
        flaskFill = fill;
        pourBeat = beat;
        if (pourBeat != null) pourBeat.enabled = false;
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
            case AspirinTrialDosingAction.MeasurePartner:
                okay = BeginMeasuring();
                break;
            case AspirinTrialDosingAction.DiscardMeasuredPartner:
                okay = owner.DiscardMeasuredPartner();
                break;
            case AspirinTrialDosingAction.PourPartner:
                okay = owner.PourPartner();
                if (okay && pourBeat != null)
                {
                    pourBeat.enabled = true;
                    pourBeatUntil = Time.time + 0.55f;
                }
                break;
            case AspirinTrialDosingAction.SelectPhosphoricSource:
                okay = owner.SelectCatalystSource(AspirinTrialCatalyst.PhosphoricAcid);
                break;
            case AspirinTrialDosingAction.SelectWaterSource:
                okay = owner.SelectCatalystSource(AspirinTrialCatalyst.Water);
                break;
            case AspirinTrialDosingAction.ChargeCatalystDropper:
                okay = owner.ChargeCatalystDropper();
                break;
            default:
                okay = BeginDropping();
                break;
        }
        if (!okay) ui?.ShowMessage(owner.LastNotice);
        Refresh();
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        if (!focused)
        {
            CancelMeasuring();
            CancelDropping();
        }
        Refresh();
    }

    private bool BeginMeasuring()
    {
        if (owner.State.LoadedSynthesisCharge == null)
        {
            owner.Notice("Load the measured starter flask first.");
            return false;
        }
        if (owner.State.Partner == AspirinTrialPartner.None)
        {
            owner.Notice("Dock a partner liquid beside the flask first.");
            return false;
        }
        if (owner.State.WarmStage != ModeledWarmStage.Idle)
        {
            owner.Notice("The flask is warming. Reset the rig before changing its contents.");
            return false;
        }
        startedSelectionVersion = owner.State.SelectionVersion;
        startedPreparationVersion = owner.State.PreparationVersion;
        startedInputVersion = owner.State.InputVersion;
        measuring = true;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        player?.SetMovementLocked(this, true);
        return true;
    }

    private void Update()
    {
        if (pourBeat != null && pourBeat.enabled && Time.time >= pourBeatUntil)
            pourBeat.enabled = false;
        if (measuring)
        {
            bool keyHeld = Keyboard.current != null && Keyboard.current.eKey.isPressed;
            bool valid = keyHeld && focused && owner != null && owner.IsActiveRoom &&
                owner.State.SelectionVersion == startedSelectionVersion &&
                owner.State.PreparationVersion == startedPreparationVersion &&
                owner.State.InputVersion == startedInputVersion &&
                owner.State.LoadedSynthesisCharge != null &&
                owner.State.WarmStage == ModeledWarmStage.Idle &&
                InkDialogueController.Instance?.IsDialogueActive != true &&
                DialogueBoxUI.Instance?.IsOpen != true;
            if (!valid) CancelMeasuring();
            else if (!owner.MeasurePartnerVolume(millilitresPerSecond * Time.deltaTime))
                CancelMeasuring();
        }
        AdvanceDropping(Time.deltaTime,
            Keyboard.current != null && Keyboard.current.eKey.isPressed);
        Refresh();
    }

    private bool BeginDropping()
    {
        if (dropping) return true;
        if (!owner.AddCatalystDrop()) return false;
        if (owner.CatalystDropCount >= 5) return true;
        startedDropCharge = owner.State.LoadedSynthesisCharge;
        startedDropSelectionVersion = owner.State.SelectionVersion;
        startedDropPreparationVersion = owner.State.PreparationVersion;
        dropElapsed = 0f;
        dropping = true;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        player?.SetMovementLocked(this, true);
        return true;
    }

    private void AdvanceDropping(float seconds, bool held)
    {
        if (!dropping) return;
        // Each committed drop changes InputVersion. Only upstream identity and
        // preparation changes invalidate this hold.
        bool valid = held && focused && owner != null && owner.IsActiveRoom &&
            owner.State.SelectionVersion == startedDropSelectionVersion &&
            owner.State.PreparationVersion == startedDropPreparationVersion &&
            startedDropCharge != null &&
            ReferenceEquals(owner.State.LoadedSynthesisCharge, startedDropCharge) &&
            ReferenceEquals(owner.State.CurrentPreparedCharge, startedDropCharge) &&
            owner.State.WarmStage == ModeledWarmStage.Idle &&
            InkDialogueController.Instance?.IsDialogueActive != true &&
            DialogueBoxUI.Instance?.IsOpen != true;
        if (!valid)
        {
            CancelDropping();
            return;
        }
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f)
            return;
        dropElapsed += seconds;
        if (dropElapsed < DropIntervalSeconds) return;
        // Never catch up several drops after a slow frame: the player must
        // see each count before another can be committed.
        dropElapsed = 0f;
        if (!owner.AddCatalystDrop() || owner.CatalystDropCount >= 5)
            CancelDropping();
    }

    private void CancelDropping()
    {
        dropping = false;
        dropElapsed = 0f;
        startedDropCharge = null;
        player?.SetMovementLocked(this, false);
    }

    private void CancelMeasuring()
    {
        measuring = false;
        player?.SetMovementLocked(this, false);
    }

    private void OnDisable()
    {
        CancelMeasuring();
        CancelDropping();
    }

    private void OnDestroy()
    {
        CancelMeasuring();
        CancelDropping();
    }

    private void Refresh()
    {
        if (art != null)
        {
            Color resting = utilityStyle && owner != null &&
                owner.MeasuredPartnerVolumeMl <= 0f
                    ? Color.Lerp(idleColor, Color.white, 0.55f) : idleColor;
            art.color = focused ? new Color(1f, 0.91f, 0.36f) : resting;
        }
        if (cylinderFill != null && owner != null)
        {
            Vector3 full = fullCylinderScale;
            if (full.x <= 0f || full.y <= 0f)
            {
                Vector3 spriteSize = cylinderFill.sprite != null
                    ? cylinderFill.sprite.bounds.size : Vector3.one;
                full = new Vector3(0.5f / spriteSize.x,
                    1.4f / spriteSize.y, 1f);
                fullCylinderScale = full;
            }
            float fraction = Mathf.Clamp01(owner.MeasuredPartnerVolumeMl /
                cylinderDisplayCapacityMl);
            cylinderFill.enabled = owner.MeasuredPartnerVolumeMl > 0f;
            cylinderFill.transform.localScale = new Vector3(full.x,
                Mathf.Max(0.01f, full.y * fraction), full.z);
        }
        if (flaskFill != null && owner != null)
        {
            float fraction = Mathf.Clamp01(owner.PouredPartnerVolumeMl / 4f);
            flaskFill.enabled = owner.PouredPartnerVolumeMl > 0f;
            flaskFill.transform.localScale = new Vector3(fullFlaskScale.x,
                Mathf.Max(0.01f, fullFlaskScale.y * fraction), fullFlaskScale.z);
            flaskFill.color = owner.CatalystDropCount > 0
                ? new Color(0.75f, 0.72f, 0.56f)
                : new Color(0.35f, 0.74f, 0.87f);
        }
        if (statusLabel == null || owner == null) return;
        string next = action == AspirinTrialDosingAction.MeasurePartner
            ? "CYLINDER " + MeasuredText + "\nPOSTED 2.00 mL" :
            action == AspirinTrialDosingAction.DiscardMeasuredPartner
                ? "DISCARD TO WASTE\n" + MeasuredText :
            action == AspirinTrialDosingAction.PourPartner
                ? "POURED " + owner.PouredPartnerVolumeMl.ToString("F2") + " mL\nE POUR" :
            action == AspirinTrialDosingAction.SelectPhosphoricSource
                ? "PHOSPHORIC ACID\nSOURCE BOTTLE" :
            action == AspirinTrialDosingAction.SelectWaterSource
                ? "WATER\nSOURCE BOTTLE" :
            action == AspirinTrialDosingAction.ChargeCatalystDropper
                ? "DROPPER " + (owner.State.ChargedCatalyst == AspirinTrialCatalyst.None
                    ? "EMPTY" : owner.State.ChargedCatalyst.ToString().ToUpperInvariant()) :
            "DOSE " + owner.CatalystDropCount + " / 5 DROPS";
        if (statusLabel.text != next) statusLabel.text = next;
    }
}
