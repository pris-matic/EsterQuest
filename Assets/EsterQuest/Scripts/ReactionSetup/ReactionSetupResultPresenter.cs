using TMPro;
using UnityEngine;

public sealed class ReactionSetupResultPresenter : MonoBehaviour
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private TMP_Text setupStatusLabel;
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField] private SpriteRenderer heaterGlow;
    [SerializeField] private SpriteRenderer bubbles;
    [SerializeField] private SpriteRenderer bubblesRight;
    [SerializeField] private SpriteRenderer housing;
    [SerializeField] private SpriteRenderer idleDisplay;
    [SerializeField] private SpriteRenderer heatingDisplay;
    [SerializeField] private SpriteRenderer correctDisplay;
    [SerializeField] private SpriteRenderer wrongDisplay;
    [SerializeField] private SpriteRenderer resultStructure;
    private Vector3 leftBubbleRest;
    private Vector3 rightBubbleRest;
    private void Awake() { CaptureBubblePositions(); }
    public void ConfigureOwner(ReactionSetupController owner) { controller = owner; Refresh(); }
    public void Configure(TMP_Text status, TMP_Text result)
    { setupStatusLabel = status; resultLabel = result; ShowSetup(default); Show(null); Refresh(); }
    public void Configure(TMP_Text status, TMP_Text result, bool ignored) { Configure(status, result); }
    public void ConfigureEffects(SpriteRenderer heater, SpriteRenderer bubbleEffect)
    { ConfigureEffects(heater, bubbleEffect, null); }
    public void ConfigureEffects(SpriteRenderer heater, SpriteRenderer bubbleLeft, SpriteRenderer bubbleTwin)
    {
        heaterGlow = heater; bubbles = bubbleLeft; bubblesRight = bubbleTwin;
        CaptureBubblePositions();
        SetHeatState(false, 0f);
    }
    public void ConfigureVisualSlots(SpriteRenderer frame, SpriteRenderer idle,
        SpriteRenderer heating, SpriteRenderer correct, SpriteRenderer wrong,
        SpriteRenderer structure)
    {
        housing = frame;
        idleDisplay = idle;
        heatingDisplay = heating;
        correctDisplay = correct;
        wrongDisplay = wrong;
        resultStructure = structure;
        RefreshVisualSlots();
    }
    private void CaptureBubblePositions()
    {
        if (bubbles != null) leftBubbleRest = bubbles.transform.localPosition;
        if (bubblesRight != null) rightBubbleRest = bubblesRight.transform.localPosition;
    }
    private void LateUpdate() { Refresh(); }
    public void Refresh()
    {
        if (controller == null) return;
        ShowSetup(controller.Configuration);
        Show(controller.LatestOutcome, controller.Stage == ReactionSetupStage.Complete);
        SetHeatState(controller.IsHeating, controller.HeatProgress01);
        RefreshVisualSlots();
    }
    public void SetHeatState(bool active, float progress)
    {
        if (heaterGlow != null) heaterGlow.enabled = active;
        if (bubbles != null) bubbles.enabled = active;
        if (bubblesRight != null) bubblesRight.enabled = active;
        if (active)
        {
            if (bubbles != null) bubbles.transform.localPosition = leftBubbleRest +
                Vector3.up * (0.08f * Mathf.Sin(Time.time * 3.2f));
            if (bubblesRight != null) bubblesRight.transform.localPosition = rightBubbleRest +
                Vector3.up * (0.08f * Mathf.Sin(Time.time * 3.2f + 1.6f));
        }
        else
        {
            if (bubbles != null) bubbles.transform.localPosition = leftBubbleRest;
            if (bubblesRight != null) bubblesRight.transform.localPosition = rightBubbleRest;
        }
        if (active && setupStatusLabel != null) setupStatusLabel.text = "MODEL WARMING";
    }
    public void ShowSetup(ReactionSetupConfiguration setup)
    {
        if (setupStatusLabel == null) return;
        bool ready = controller != null &&
            ReactionSetupEvaluator.Evaluate(controller.Definition, setup).canRun;
        setupStatusLabel.text = ready ? "READY TO CHECK" : "SETUP INCOMPLETE";
    }
    public void Show(ReactionSetupOutcome outcome, bool completed = false)
    {
        if (resultLabel == null) return;
        if (outcome == null)
        {
            if (completed && setupStatusLabel != null) setupStatusLabel.text = "PREVIOUS RUN SAVED";
            resultLabel.text = completed ? "PREVIOUS PROGRESS SAVED" : "CHECK TARGET + SETUP";
            return;
        }
        if (setupStatusLabel != null)
            setupStatusLabel.text = outcome.targetMatched ? "MODEL RUN COMPLETE" : "TARGET NOT MADE";
        resultLabel.text = !outcome.targetMatched
            ? string.IsNullOrEmpty(outcome.productName)
                ? "ASPIRIN TARGET NOT MADE"
                : outcome.productName.ToUpperInvariant() + "\nTARGET DIFFERS"
            : controller == null || !controller.IsOutcomeInspectionComplete
                ? outcome.isCrude
                    ? "CRUDE ASPIRIN\nINSPECT BOTH JARS"
                    : "ETHYL BENZOATE\nINSPECT BOTH JARS"
                : outcome.isCrude
                    ? "CRUDE ASPIRIN\nCOLLECT VIAL"
                    : "ETHYL BENZOATE\nTARGET MATCHED";
    }
    private void RefreshVisualSlots()
    {
        if (housing != null) housing.enabled = true;
        bool warming = controller != null && controller.IsHeating;
        ReactionSetupOutcome outcome = controller != null ? controller.LatestOutcome : null;
        bool savedCorrect = controller != null &&
            controller.Stage == ReactionSetupStage.Complete && outcome == null;
        if (idleDisplay != null) idleDisplay.enabled = !warming &&
            outcome == null && !savedCorrect;
        if (heatingDisplay != null) heatingDisplay.enabled = warming;
        if (correctDisplay != null) correctDisplay.enabled = !warming &&
            ((outcome != null && outcome.targetMatched) || savedCorrect);
        if (wrongDisplay != null) wrongDisplay.enabled = !warming &&
            outcome != null && !outcome.targetMatched;
        if (resultStructure != null) resultStructure.enabled = !warming &&
            ((outcome != null && !string.IsNullOrEmpty(outcome.productName)) ||
             savedCorrect);
    }
}
