using UnityEngine;

// The product must be checked before a run is accepted or revised. Either
// modeled coproduct may also be discussed with Chemist C, but is optional.
public sealed class Room4OutcomeShelf2D : MonoBehaviour
{
    [SerializeField] private ReactionSetupController controller;
    [SerializeField] private Room4OutcomeSample2D productJar;
    [SerializeField] private Room4OutcomeSample2D coproductJar;
    private bool subscribed;
    private bool restored;
    private bool productInspected;
    public int RunVersion { get; private set; }

    public void Configure(ReactionSetupController owner,
        Room4OutcomeSample2D product, Room4OutcomeSample2D coproduct)
    {
        Unsubscribe();
        controller = owner;
        productJar = product;
        coproductJar = coproduct;
        Invalidate();
        Subscribe();
    }

    private void OnEnable() { Subscribe(); }
    private void OnDisable() { Unsubscribe(); }
    private void Start() { RestoreCompletedOutput(); }
    private void Update() { if (!restored) RestoreCompletedOutput(); }

    private void Subscribe()
    {
        if (subscribed || controller == null) return;
        controller.RunCompleted += OnRunCompleted;
        controller.ConfigurationChanged += OnConfigurationChanged;
        controller.AttemptReset += Invalidate;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed || controller == null) return;
        controller.RunCompleted -= OnRunCompleted;
        controller.ConfigurationChanged -= OnConfigurationChanged;
        controller.AttemptReset -= Invalidate;
        subscribed = false;
    }

    private void OnConfigurationChanged()
    {
        if (controller != null && controller.LatestOutcome == null &&
            controller.Stage != ReactionSetupStage.Complete)
            Invalidate();
    }

    private void OnRunCompleted(ReactionSetupOutcome outcome)
    {
        restored = true;
        ShowOutput(outcome, animate: true);
    }

    private void ShowOutput(ReactionSetupOutcome outcome, bool animate)
    {
        Invalidate();
        if (outcome == null) return;
        float? productArrival = animate ? 0f : null;
        float? coproductArrival = animate ? 0.19f : null;
        if (outcome.mistakeKey == "water_instead_of_acid")
        {
            productJar.Configure(this, "Trial mixture", string.Empty,
                "senior_chemist_c_room4_water_catalyst",
                outcome.feedbackMessage, RunVersion, arrivalDelay: productArrival);
            return;
        }
        bool aspirinBay = controller.Definition.taskMode ==
            ReactionSetupTaskMode.AspirinSynthesis;
        if (aspirinBay && string.IsNullOrEmpty(outcome.productName))
        {
            bool startingMaterial = outcome.mistakeKey == "wrong_starting_material";
            productJar.Configure(this, "Trial mixture", string.Empty,
                startingMaterial
                    ? "senior_chemist_c_room4_wrong_starting_material"
                    : "senior_chemist_c_room4_wrong_donor",
                startingMaterial
                    ? "This completed run did not establish an identified product. Benzoic acid lacks the ring OH needed for the target change."
                    : "This completed run did not establish an identified product. Ethanoic acid did not serve as the modeled acetyl donor.",
                RunVersion, arrivalDelay: productArrival);
            return;
        }
        string structure = StructureFor(outcome.productName);
        string productKnot = outcome.mistakeKey == "short_warm"
            ? "senior_chemist_c_room4_short_warm"
            : outcome.mistakeKey == "prolonged_warm"
                ? aspirinBay
                    ? "senior_chemist_c_room4_prolonged_aspirin"
                    : "senior_chemist_c_room4_prolonged_ester"
            : aspirinBay
                ? "senior_chemist_c_room4_aspirin"
                : outcome.targetMatched
                    ? "senior_chemist_c_room4_ethyl_benzoate"
                    : "senior_chemist_c_room4_methyl_benzoate";
        productJar.Configure(this, aspirinBay ? "Crude aspirin" : outcome.productName,
            structure, productKnot, outcome.feedbackMessage, RunVersion,
            ReferenceScentFor(outcome.productName), productArrival);
        if (coproductJar != null && !string.IsNullOrEmpty(outcome.coProductName))
            coproductJar.Configure(this, outcome.coProductName,
                StructureFor(outcome.coProductName), aspirinBay
                    ? "senior_chemist_c_room4_ethanoic_acid"
                    : "senior_chemist_c_room4_water",
                aspirinBay
                    ? "Ethanoic acid is the coproduct; the aspirin remains crude."
                    : "Water is a coproduct of the esterification model.", RunVersion,
                arrivalDelay: coproductArrival);
    }

    public void Invalidate()
    {
        RunVersion++;
        productInspected = false;
        if (productJar != null) productJar.Invalidate();
        if (coproductJar != null) coproductJar.Invalidate();
    }

    public bool RecordInspection(Room4OutcomeSample2D sample)
    {
        if (sample == null || !sample.IsCurrent || sample.Shelf != this)
            return false;
        if (sample != productJar && sample != coproductJar) return false;
        if (sample == productJar) productInspected = true;
        if (productInspected && productJar != null && productJar.IsCurrent)
            controller?.CompleteAfterInspection(controller.LatestOutcome);
        return true;
    }

    public bool IsOptionalCoproduct(Room4OutcomeSample2D sample) =>
        sample != null && sample == coproductJar;

    private void RestoreCompletedOutput()
    {
        if (restored || controller == null || controller.Definition == null) return;
        if (controller.LatestOutcome != null)
        {
            restored = true;
            ShowOutput(controller.LatestOutcome, animate: false);
            return;
        }
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (progress == null) return;
        restored = true;
        bool aspirinBay = controller.Definition.taskMode ==
            ReactionSetupTaskMode.AspirinSynthesis;
        if (aspirinBay && progress.State.room4CrudeState != Room4CrudeState.NotProduced)
            ShowOutput(new ReactionSetupOutcome("Aspirin", "Ethanoic acid", true,
                0f, true, "", "Crude aspirin was produced in this room."), animate: false);
        else if (!aspirinBay && progress.IsLevelCleared(controller.Definition.levelId))
            ShowOutput(new ReactionSetupOutcome("Ethyl benzoate", "Water", false,
                0f, true, "", "Ethyl benzoate matched the target."), animate: false);
    }

    public static string StructureFor(string name)
    {
        switch (name)
        {
            case "Ethyl benzoate": return "C6H5-C(=O)-O-CH2-CH3";
            case "Methyl benzoate": return "C6H5-C(=O)-O-CH3";
            case "Water": return "H-O-H";
            case "Aspirin": return "C6H4(O-C(=O)-CH3)-COOH";
            case "Ethanoic acid": return "CH3-C(=O)-OH";
            default: return string.Empty;
        }
    }

    private static string ReferenceScentFor(string name)
    {
        switch (name)
        {
            case "Ethyl benzoate": return "warm, heavy, floral-fruity";
            case "Methyl benzoate": return "heavy floral with fruity undertones";
            default: return string.Empty;
        }
    }
}
