using System;

public sealed class ReactionSetupValidation
{
    internal ReactionSetupValidation(bool canRun, string mistakeKey, string message, string productName)
    { this.canRun = canRun; this.mistakeKey = mistakeKey ?? ""; this.message = message ?? ""; this.productName = productName ?? ""; }
    public bool canRun { get; }
    public string mistakeKey { get; }
    public string message { get; }
    public string productName { get; }
}

public sealed class ReactionSetupOutcome
{
    internal ReactionSetupOutcome(string product, string coproduct, bool crude, float seconds,
        bool matched, string mistake, string feedback)
    {
        productName = product ?? ""; coProductName = coproduct ?? "";
        isCrude = crude; durationSeconds = seconds; targetMatched = matched;
        mistakeKey = mistake ?? ""; feedbackMessage = feedback ?? "";
    }
    public string productName { get; }
    public string coProductName { get; }
    public bool isCrude { get; }
    public float durationSeconds { get; }
    public bool targetMatched { get; }
    public string mistakeKey { get; }
    public string feedbackMessage { get; }
}

public static class ReactionSetupEvaluator
{
    public static ReactionSetupValidation Evaluate(ReactionSetupDefinition definition, ReactionSetupConfiguration setup)
    {
        if (!Valid(definition)) return Reject("invalid_definition", "This station model is incomplete.");
        if (string.IsNullOrWhiteSpace(setup.startingMaterialId))
            return Reject("empty_starting_material", "Setup check failed — starting material: this port is empty.");
        if (Array.IndexOf(definition.startingMaterialOptions, setup.startingMaterialId) < 0)
            return Reject("wrong_starting_material", "Setup check failed — starting material: this item does not serve an available starting-material role here.");
        string role = definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis ? "alcohol" : "acetyl donor";
        if (string.IsNullOrWhiteSpace(setup.secondReactantId))
            return Reject("empty_second_reactant", "Setup check failed — " + role + ": this port is empty.");
        if (Array.IndexOf(definition.secondReactantOptions, setup.secondReactantId) < 0)
            return Reject("wrong_second_reactant", "Setup check failed — " + role + ": this item does not serve an available " + role + " role here.");
        if (string.IsNullOrWhiteSpace(setup.catalystId))
            return Reject("missing_catalyst", "Setup check failed — catalyst: no acid catalyst is set.");
        if (Array.IndexOf(definition.acceptedCatalystIds, setup.catalystId) < 0)
            return Reject("wrong_catalyst", "Setup check failed — catalyst: this material does not serve the acid catalyst role.");
        if (!setup.bathPlaced) return Reject("bath_unplaced", "Setup check failed — bath: the warming bath is not on the support.");
        if (!setup.vesselPrepared) return Reject("vessel_unprepared", "Setup check failed — vessel: the reaction vessel is not seated in the bath.");
        if (!setup.heaterDocked) return Reject("heater_parked", "Setup check failed — warming: the heater is parked away from the bath.");
        return new ReactionSetupValidation(true, "", "Apparatus and occupied roles are ready to test. The warm run will reveal whether the product matches the target.", "");
    }

    public static ReactionSetupOutcome Simulate(ReactionSetupDefinition definition, ReactionSetupConfiguration setup)
    {
        if (!Evaluate(definition, setup).canRun)
            throw new ArgumentException("A complete modeled setup is required.", nameof(setup));
        if (definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis)
        {
            if (setup.secondReactantId == "ethanol")
                return new ReactionSetupOutcome("Ethyl benzoate", "Water", false,
                    definition.runDurationSeconds, true, "",
                    "Ethyl benzoate and water formed. The alcohol-derived group matches the target.");
            return new ReactionSetupOutcome("Methyl benzoate", "Water", false,
                definition.runDurationSeconds, false, "wrong_second_reactant",
                "The warm run formed methyl benzoate and water. An ester formed, but its alcohol-derived group has one carbon while the ethyl benzoate target has two. Compare the structures and retry.");
        }
        if (setup.startingMaterialId != definition.targetStartingMaterialId)
            return new ReactionSetupOutcome("", "", false, definition.runDurationSeconds,
                false, "wrong_starting_material",
                "The modeled warm run did not produce the aspirin target. Compare the starting material's ring-attached OH with the target change, then retry.");
        if (setup.secondReactantId != definition.targetSecondReactantId)
            return new ReactionSetupOutcome("", "", false, definition.runDurationSeconds,
                false, "wrong_second_reactant",
                "The modeled warm run did not produce the aspirin target. Compare the second reactant's acetyl-transfer ability with the target change, then retry.");
        return new ReactionSetupOutcome("Aspirin", "Ethanoic acid", true,
            definition.runDurationSeconds, true, "",
            "Crude aspirin and ethanoic acid formed. Collect the crude sample from the output shelf.");
    }

    private static bool Valid(ReactionSetupDefinition d)
    {
        if (d == null || string.IsNullOrWhiteSpace(d.levelId) || d.runDurationSeconds <= 0f ||
            float.IsNaN(d.runDurationSeconds) || float.IsInfinity(d.runDurationSeconds) ||
            d.acceptedCatalystIds == null || d.startingMaterialOptions == null ||
            d.secondReactantOptions == null)
            return false;
        bool aspirin = d.taskMode == ReactionSetupTaskMode.AspirinSynthesis;
        if (d.taskMode != ReactionSetupTaskMode.GuidedEsterSynthesis && !aspirin) return false;
        if (d.targetStartingMaterialId != (aspirin ? "salicylic_acid" : "benzoic_acid") ||
            d.targetSecondReactantId != (aspirin ? "ethanoic_anhydride" : "ethanol")) return false;
        if (Array.IndexOf(d.startingMaterialOptions, d.targetStartingMaterialId) < 0 ||
            Array.IndexOf(d.secondReactantOptions, d.targetSecondReactantId) < 0) return false;
        bool hasExpected = false;
        foreach (string id in d.acceptedCatalystIds)
        {
            if (id != "phosphoric_acid" && id != "sulfuric_acid") return false;
            if (id == (aspirin ? "phosphoric_acid" : "sulfuric_acid")) hasExpected = true;
        }
        return hasExpected;
    }
    private static ReactionSetupValidation Reject(string key, string message) => new ReactionSetupValidation(false, key, message, "");
}
