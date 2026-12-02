using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialWorkupStation2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialWorkupAction action;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private SpriteRenderer progressFill;
    [SerializeField] private SpriteRenderer placedVessel;
    [SerializeField] private TMP_Text statusLabel;
    private AspirinTrialHoldProgress hold;
    private PlayerController player;
    [SerializeField] private Vector3 fullProgressScale;
    private int startedVersion;
    private AspirinTrialWorkupAction pendingAction;
    private bool focused;

    public AspirinTrialWorkupAction Action => action;
    private AspirinTrialHoldProgress Hold =>
        hold ?? (hold = new AspirinTrialHoldProgress(1.25f));
    public bool IsHolding => Hold.IsActive;
    public override string PromptText => action == AspirinTrialWorkupAction.PlaceCooling &&
        owner != null && owner.State.WorkupStage == AspirinTrialWorkupStage.Cooled &&
        owner.State.IsWorkupCarried ? "Cooled vessel in hand · go to filter" :
        IsTapAction
        ? "E: " + Title + " (" + StateText + ")"
        : "Hold E: " + Title;

    private bool IsTapAction => action == AspirinTrialWorkupAction.PlaceCooling ||
        action == AspirinTrialWorkupAction.Restart;
    private string Title => action == AspirinTrialWorkupAction.RinseCold ? "cold rinse" :
        action == AspirinTrialWorkupAction.RinseHot ? "hot rinse" :
        action == AspirinTrialWorkupAction.FinalWashCold ? "final cold wash" :
        action == AspirinTrialWorkupAction.FinalWashHot ? "final hot wash" :
        action == AspirinTrialWorkupAction.AddWarmEthanolPortion ? "add one warm-ethanol portion" :
        action == AspirinTrialWorkupAction.SelectColdRinseWater ? "fill from ice-cold water" :
        action == AspirinTrialWorkupAction.SelectHotRinseWater ? "fill from hot water" :
        action == AspirinTrialWorkupAction.DissolveModest ? "measured solvent" :
        action == AspirinTrialWorkupAction.DissolveExcess ? "excess solvent" :
        action == AspirinTrialWorkupAction.PlaceCooling ? "cooling tray" :
        action == AspirinTrialWorkupAction.Filter ? FilterTitle :
        action == AspirinTrialWorkupAction.Dry ? "dry retained solid" :
        "restart workup";
    private string FilterTitle => owner == null ? "filter vessel" :
        owner.State.WorkupStage == AspirinTrialWorkupStage.Filtered &&
        owner.State.HasFilledWashBottle ? "apply selected rinse at filter" :
        owner.State.WorkupStage == AspirinTrialWorkupStage.Filtered ||
        owner.State.WorkupStage == AspirinTrialWorkupStage.WashedWet
            ? "dry retained solid at filter" : "filter vessel";
    private string ShortTitle => action == AspirinTrialWorkupAction.RinseCold ? "COLD" :
        action == AspirinTrialWorkupAction.RinseHot ? "HOT" :
        action == AspirinTrialWorkupAction.FinalWashCold ? "COLD WASH" :
        action == AspirinTrialWorkupAction.FinalWashHot ? "HOT WASH" :
        action == AspirinTrialWorkupAction.AddWarmEthanolPortion ? "WARM ETHANOL" :
        action == AspirinTrialWorkupAction.SelectColdRinseWater ? "ICE-COLD WATER" :
        action == AspirinTrialWorkupAction.SelectHotRinseWater ? "HOT WATER" :
        action == AspirinTrialWorkupAction.DissolveModest ? "MEASURED" :
        action == AspirinTrialWorkupAction.DissolveExcess ? "EXCESS" :
        action == AspirinTrialWorkupAction.PlaceCooling ? "COOLING" :
        action == AspirinTrialWorkupAction.Filter ? "FILTER / WASH / DRY" :
        action == AspirinTrialWorkupAction.Dry ? "DRY" : "RETRY";
    private string StateText
    {
        get
        {
            if (owner == null) return string.Empty;
            AspirinTrialState state = owner.State;
            if (action == AspirinTrialWorkupAction.PlaceCooling)
            {
                if (state.WorkupStage == AspirinTrialWorkupStage.Cooling)
                    return "CLEAR → CLOUDY " + Mathf.RoundToInt(state.WorkupCoolingFraction * 100f) + "%";
                if (state.WorkupStage == AspirinTrialWorkupStage.Cooled)
                    return state.IsWorkupCarried ? "IN HAND → FILTER" :
                        "CRYSTALS FORMED · E TAKE";
                return "E PLACE VESSEL";
            }
            if (action == AspirinTrialWorkupAction.Restart) return "E RESET CURRENT JAR";
            if (Hold.IsActive) return "HOLD " + Mathf.RoundToInt(Hold.Fraction * 100f) + "%";
            if (action == AspirinTrialWorkupAction.AddWarmEthanolPortion)
                return state.EthanolPortions == 0 ? "GRAINS · 0 PORTIONS" :
                    state.EthanolPortions == 1 ? "GRAINS REMAIN · 1 PORTION" :
                    state.EthanolPortions == 2 ? "FIRST CLEAR · 2 PORTIONS" :
                    "EXCESS · 3 PORTIONS";
            if (action == AspirinTrialWorkupAction.SelectColdRinseWater ||
                action == AspirinTrialWorkupAction.SelectHotRinseWater)
                return state.HasFilledWashBottle &&
                    state.SelectedRinseWater ==
                    (action == AspirinTrialWorkupAction.SelectColdRinseWater
                        ? AspirinTrialRinse.Cold : AspirinTrialRinse.Hot)
                    ? "BOTTLE FILLED" : "HOLD E TO FILL";
            if (action == AspirinTrialWorkupAction.Filter)
            {
                if (state.WorkupStage == AspirinTrialWorkupStage.Dry)
                    return "DRY SAMPLE READY";
                if (state.WorkupStage == AspirinTrialWorkupStage.WashedWet)
                    return "WASHED WET · HOLD TO DRY";
                if (state.WorkupStage == AspirinTrialWorkupStage.Filtered)
                    return state.HasFilledWashBottle
                        ? "BOTTLE READY · HOLD TO WASH"
                        : "WET SOLID · WASH OR HOLD TO DRY";
            }
            return owner.State.CanWorkup(SelectedAction(), out _)
                ? "HOLD E" : "WAITING";
        }
    }

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialWorkupAction operation, SpriteRenderer visual,
        SpriteRenderer progress, TMP_Text label, SpriteRenderer vessel = null)
    {
        owner = controller; action = operation; art = visual;
        progressFill = progress; statusLabel = label; placedVessel = vessel;
        if (progressFill != null) fullProgressScale = progressFill.transform.localScale;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (action == AspirinTrialWorkupAction.PlaceCooling &&
            owner.State.WorkupStage == AspirinTrialWorkupStage.Cooled &&
            owner.State.IsWorkupCarried)
        { owner.Notice("Carry the cooled vessel to the filter stand."); return; }
        AspirinTrialWorkupAction selected = SelectedAction();
        if (!owner.State.CanWorkup(selected, out string reason))
        { owner.Notice(reason); Refresh(); return; }
        if (IsTapAction)
        { owner.Workup(selected); Refresh(); return; }
        Hold.Begin();
        pendingAction = selected;
        startedVersion = owner.State.WorkupVersion;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        player?.SetMovementLocked(this, true);
        Refresh();
    }

    private AspirinTrialWorkupAction SelectedAction()
    {
        if (owner == null)
            return action;
        if (action == AspirinTrialWorkupAction.Filter)
        {
            AspirinTrialWorkupStage current = owner.State.WorkupStage;
            if (current == AspirinTrialWorkupStage.Filtered &&
                owner.State.HasFilledWashBottle)
                return owner.State.SelectedRinseWater == AspirinTrialRinse.Cold
                    ? AspirinTrialWorkupAction.FinalWashCold
                    : AspirinTrialWorkupAction.FinalWashHot;
            if (current == AspirinTrialWorkupStage.Filtered ||
                current == AspirinTrialWorkupStage.WashedWet)
                return AspirinTrialWorkupAction.Dry;
            return AspirinTrialWorkupAction.Filter;
        }
        if (action != AspirinTrialWorkupAction.PlaceCooling) return action;
        AspirinTrialWorkupStage stage = owner.State.WorkupStage;
        return stage == AspirinTrialWorkupStage.Cooling ||
            stage == AspirinTrialWorkupStage.Cooled
            ? AspirinTrialWorkupAction.TakeCooling
            : AspirinTrialWorkupAction.PlaceCooling;
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        if (!hasFocus) CancelHold();
        Refresh();
    }

    private void Update()
    {
        if (Hold.IsActive)
        {
            bool valid = focused && owner != null && owner.IsActiveRoom &&
                owner.State.WorkupVersion == startedVersion &&
                owner.State.CanWorkup(pendingAction, out _) &&
                InkDialogueController.Instance?.IsDialogueActive != true &&
                DialogueBoxUI.Instance?.IsOpen != true;
            if (!valid || Keyboard.current == null || !Keyboard.current.eKey.isPressed)
                CancelHold();
            else if (Hold.Advance(Time.deltaTime, true))
            {
                player?.SetMovementLocked(this, false);
                if (action == AspirinTrialWorkupAction.Filter &&
                    (pendingAction == AspirinTrialWorkupAction.FinalWashCold ||
                     pendingAction == AspirinTrialWorkupAction.FinalWashHot))
                    owner.ApplySelectedRinse();
                else owner.Workup(pendingAction);
            }
        }
        Refresh();
    }

    private void CancelHold()
    {
        Hold.Cancel();
        player?.SetMovementLocked(this, false);
    }

    private void OnDisable() { CancelHold(); }

    private void Refresh()
    {
        if (art != null)
            art.color = focused ? new Color(1f, 0.91f, 0.35f) :
                action == AspirinTrialWorkupAction.AddWarmEthanolPortion
                    ? new Color(0.85f, 0.55f, 0.22f) :
                action == AspirinTrialWorkupAction.PlaceCooling ||
                action == AspirinTrialWorkupAction.SelectColdRinseWater
                    ? new Color(0.27f, 0.62f, 0.84f) :
                action == AspirinTrialWorkupAction.SelectHotRinseWater
                    ? new Color(0.86f, 0.4f, 0.29f) :
                action == AspirinTrialWorkupAction.Filter
                    ? new Color(0.31f, 0.64f, 0.5f) :
                    new Color(0.55f, 0.28f, 0.55f);
        if (progressFill != null)
        {
            if (fullProgressScale.x <= 0f || fullProgressScale.y <= 0f)
            {
                Vector3 spriteSize = progressFill.sprite != null
                    ? progressFill.sprite.bounds.size : Vector3.one;
                fullProgressScale = new Vector3(1.42f / spriteSize.x,
                    0.16f / spriteSize.y, 1f);
            }
            bool cooling = action == AspirinTrialWorkupAction.PlaceCooling &&
                owner != null && owner.State.WorkupStage == AspirinTrialWorkupStage.Cooling;
            float fraction = cooling ? owner.State.WorkupCoolingFraction : Hold.Fraction;
            progressFill.enabled = Hold.IsActive || cooling;
            progressFill.transform.localScale = new Vector3(
                fullProgressScale.x * Mathf.Max(0.01f, fraction),
                fullProgressScale.y, fullProgressScale.z);
        }
        if (placedVessel != null && owner != null)
        {
            AspirinTrialWorkupStage stage = owner.State.WorkupStage;
            placedVessel.enabled = !owner.State.IsWorkupCarried &&
                (stage == AspirinTrialWorkupStage.Cooling ||
                 stage == AspirinTrialWorkupStage.Cooled);
            placedVessel.color = stage == AspirinTrialWorkupStage.Cooled
                ? new Color(0.94f, 0.9f, 0.69f)
                : new Color(0.69f, 0.82f, 0.9f);
        }
        if (statusLabel != null)
        {
            string value = ShortTitle + "\n" + StateText;
            if (statusLabel.text != value) statusLabel.text = value;
        }
    }
}
