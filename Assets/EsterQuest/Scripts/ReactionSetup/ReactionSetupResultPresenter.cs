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
    [SerializeField] private TMP_Text structureReadout;
    [SerializeField] private Sprite targetStructure;
    [SerializeField] private Sprite methylBenzoateStructure;
    [SerializeField] private ReactionSetupHeaterCarriage2D carriage;
    [SerializeField] private SpriteRenderer heaterArt;
    [SerializeField] private Sprite idleHeaterArt;
    [SerializeField] private Sprite activeHeaterArt;
    [SerializeField] private SpriteRenderer bathArt;
    [SerializeField] private Sprite idleBathArt;
    [SerializeField] private Sprite activeBathArt;
    [SerializeField] private Transform seatedVessel;
    [SerializeField] private Transform seatedBath;
    private float seatOffset;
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
        UpdateApparatusArt();
        RefreshVisualSlots();
    }

    private void UpdateApparatusArt()
    {
        if (carriage == null) return;
        bool docked = ((Vector2)carriage.transform.position - carriage.DockPosition).sqrMagnitude < 0.0025f;
        bool heating = controller.IsHeating && controller.WarmStage != ModeledWarmStage.Cooling;
        bool ripples = controller.IsHeating && Mathf.FloorToInt(Time.time * 5f) % 3 != 0;
        heaterArt.sprite = heating ? activeHeaterArt : idleHeaterArt;
        bathArt.sprite = ripples ? activeBathArt : idleBathArt;
        seatOffset = Application.isPlaying && controller.Configuration.bathPlaced
            ? Mathf.MoveTowards(seatOffset, docked ? 0.26f : 0f, 2.6f * Time.deltaTime)
            : 0f;
        seatedBath.localPosition = Vector3.up * seatOffset;
        seatedVessel.localPosition = Vector3.up * seatOffset;
    }
    public void SetHeatState(bool active, float progress)
    {
        ModeledWarmStage stage = controller != null ? controller.WarmStage :
            ModeledWarmStage.Idle;
        bool cooling = stage == ModeledWarmStage.Cooling;
        if (heaterGlow != null) heaterGlow.enabled = active && !cooling;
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
        if (active && setupStatusLabel != null)
            setupStatusLabel.text = cooling ? "COOLING — VESSEL STILL WARM" :
                stage == ModeledWarmStage.Prolonged ?
                    "PROLONGED WARMING — STOP HEAT" :
                stage == ModeledWarmStage.Ready ? "READY — STOP HEAT" :
                    "WARMING";
        if (active && resultLabel != null)
            resultLabel.text = cooling ? "BATH COOLING\nLIFT TO STOP NOW" :
                "LIFT VESSEL OR\nPARK HEATER";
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
            setupStatusLabel.text = outcome.mistakeKey == "short_warm"
                ? "EARLY STOP — TRIAL READY"
                : outcome.mistakeKey == "prolonged_warm"
                    ? "PROLONGED WARM — CHECK WITH C"
                    : outcome.targetMatched ? "MODEL RUN COMPLETE" : "TARGET NOT MADE";
        if (outcome.mistakeKey == "short_warm" ||
            outcome.mistakeKey == "prolonged_warm")
        {
            resultLabel.text = "PRESENT PRODUCT JAR\nTO CHEMIST C";
            return;
        }
        resultLabel.text = !outcome.targetMatched
            ? string.IsNullOrEmpty(outcome.productName)
                ? "ASPIRIN TARGET NOT MADE"
                : outcome.productName.ToUpperInvariant() + "\nTARGET DIFFERS"
            : controller == null || !controller.IsOutcomeInspectionComplete
                ? outcome.isCrude
                    ? "CRUDE ASPIRIN\nCHECK PRODUCT JAR"
                    : "ETHYL BENZOATE\nCHECK PRODUCT JAR"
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
        if (controller == null || controller.Definition == null) return;
        bool guided = controller.Definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis;
        string targetProduct = guided ? "Ethyl benzoate" : "Aspirin";
        string product = outcome == null ? targetProduct : outcome.productName;
        Sprite diagram = product == targetProduct ? targetStructure :
            product == "Methyl benzoate" ? methylBenzoateStructure : null;
        if (resultStructure != null)
        {
            resultStructure.enabled = diagram != null;
            resultStructure.sprite = diagram;
        }
        if (structureReadout == null) return;
        string caption = outcome == null && !savedCorrect ? "TARGET STRUCTURE" : "RESULT STRUCTURE";
        string formula = Room4OutcomeShelf2D.StructureFor(product);
        structureReadout.text = diagram != null && resultStructure != null ? caption :
            string.IsNullOrEmpty(formula) ? "NO STRUCTURE READOUT" : caption + "\n" + formula;
    }
}
