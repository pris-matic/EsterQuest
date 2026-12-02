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
        bool matched, string mistake, string feedback,
        ModeledWarmExposure exposure = ModeledWarmExposure.Controlled,
        ModeledWarmStopMethod stopMethod = ModeledWarmStopMethod.VesselLift)
    {
        productName = product ?? ""; coProductName = coproduct ?? "";
        isCrude = crude; durationSeconds = seconds; targetMatched = matched;
        mistakeKey = mistake ?? ""; feedbackMessage = feedback ?? "";
        this.exposure = exposure; this.stopMethod = stopMethod;
    }
    public string productName { get; }
    public string coProductName { get; }
    public bool isCrude { get; }
    public float durationSeconds { get; }
    public bool targetMatched { get; }
    public string mistakeKey { get; }
    public string feedbackMessage { get; }
    public ModeledWarmExposure exposure { get; }
    public ModeledWarmStopMethod stopMethod { get; }
}

public static class ReactionSetupEvaluator
{
    public static ReactionSetupValidation Evaluate(ReactionSetupDefinition definition, ReactionSetupConfiguration setup)
    {
        if (!Valid(definition)) return Reject("invalid_definition", "This station model is incomplete.");
        if (string.IsNullOrWhiteSpace(setup.startingMaterialId))
            return Reject("empty_starting_material", "Setup check failed — no starting material has been added to the vessel.");
        if (Array.IndexOf(definition.startingMaterialOptions, setup.startingMaterialId) < 0)
            return Reject("wrong_starting_material", "Setup check failed — starting material: this item does not serve an available starting-material role here.");
        string role = definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis ? "alcohol" : "acetyl donor";
        if (string.IsNullOrWhiteSpace(setup.secondReactantId))
            return Reject("empty_second_reactant", "Setup check failed — no " + role + " has been added to the vessel.");
        if (Array.IndexOf(definition.secondReactantOptions, setup.secondReactantId) < 0)
            return Reject("wrong_second_reactant", "Setup check failed — " + role + ": this item does not serve an available " + role + " role here.");
        if (string.IsNullOrWhiteSpace(setup.catalystId))
            return Reject("missing_catalyst", "Setup check failed — catalyst: no acid catalyst is set.");
        if (!IsRunnableCatalystSource(definition, setup.catalystId))
            return Reject("wrong_catalyst", "Setup check failed — catalyst: this material does not serve the acid catalyst role.");
        if (!setup.bathPlaced) return Reject("bath_unplaced", "Setup check failed — bath: the warming bath is not on the support.");
        if (!setup.vesselPrepared) return Reject("vessel_unprepared", "Setup check failed — vessel: the reaction vessel is not seated in the bath.");
        if (!setup.heaterDocked) return Reject("heater_parked", "Setup check failed — warming: the heater is parked away from the bath.");
        return new ReactionSetupValidation(true, "", "The bath is warming. Watch the status, then lift the vessel or push the heater to PARKED to finish the trial.", "");
    }

    public static ReactionSetupOutcome Simulate(ReactionSetupDefinition definition, ReactionSetupConfiguration setup)
    {
        if (!Evaluate(definition, setup).canRun)
            throw new ArgumentException("A complete modeled setup is required.", nameof(setup));
        return Simulate(definition, setup, ModeledWarmExposure.Controlled,
            ModeledWarmStopMethod.VesselLift);
    }

    public static ReactionSetupOutcome Simulate(ReactionSetupDefinition definition,
        ReactionSetupConfiguration setup, ModeledWarmExposure exposure,
        ModeledWarmStopMethod stopMethod = ModeledWarmStopMethod.VesselLift)
    {
        // The heater may already be parked when the bath has finished cooling.
        // The reagent and apparatus decision is the setup that began this run.
        var startSetup = setup;
        startSetup.heaterDocked = true;
        if (!Evaluate(definition, startSetup).canRun)
            throw new ArgumentException("A complete modeled setup is required.", nameof(setup));
        ReactionSetupOutcome chemical = SimulateChemistry(definition, startSetup);
        if (!chemical.targetMatched)
        {
            string heatNote = exposure == ModeledWarmExposure.Short
                ? " This trial also stopped before the READY cue, so starting material may remain."
                : exposure == ModeledWarmExposure.Prolonged
                    ? " This trial also stayed warm past the planned endpoint; that does not repair the wrong starting choice."
                    : "";
            return new ReactionSetupOutcome(chemical.productName,
                chemical.coProductName, chemical.isCrude, chemical.durationSeconds,
                false, chemical.mistakeKey, chemical.feedbackMessage + heatNote,
                exposure, stopMethod);
        }
        if (exposure == ModeledWarmExposure.Short)
            return new ReactionSetupOutcome(chemical.productName,
                chemical.coProductName, chemical.isCrude, chemical.durationSeconds,
                false, "short_warm", "The bath was stopped before the modeled READY cue. " +
                "This partly reacted trial can contain starting material. Present it to Senior Chemist C, then repeat the controlled warm stage.",
                exposure, stopMethod);
        if (exposure == ModeledWarmExposure.Prolonged)
        {
            bool ester = definition.taskMode == ReactionSetupTaskMode.GuidedEsterSynthesis;
            return new ReactionSetupOutcome(chemical.productName,
                chemical.coProductName, chemical.isCrude, chemical.durationSeconds,
                false, "prolonged_warm", ester
                    ? "Ethyl benzoate may still be present, but this trial stayed warm beyond the planned control window. Senior Chemist C cannot accept it as a controlled target trial; repeat the warm stage."
                    : "This aspirin-containing trial stayed warm beyond the planned control window. Its quality is uncertain; Senior Chemist C needs a controlled repeat before purification.",
                exposure, stopMethod);
        }
        return new ReactionSetupOutcome(chemical.productName,
            chemical.coProductName, chemical.isCrude, chemical.durationSeconds,
            true, "", chemical.feedbackMessage, exposure, stopMethod);
    }

    private static ReactionSetupOutcome SimulateChemistry(ReactionSetupDefinition definition,
        ReactionSetupConfiguration setup)
    {
        if (setup.catalystId == "water")
            return new ReactionSetupOutcome("", "", false,
                definition.runDurationSeconds, false, "water_instead_of_acid",
                "Water supplied no acid catalyst. This modeled trial does not support the target product; present the trial mixture to Senior Chemist C, then retry with the reaction's acid source.");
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
    private static bool IsRunnableCatalystSource(ReactionSetupDefinition definition,
        string id)
    {
        string[] sources = definition.catalystSourceIds;
        if (sources == null || sources.Length == 0)
            sources = definition.acceptedCatalystIds;
        return sources != null && Array.IndexOf(sources, id) >= 0;
    }
    private static ReactionSetupValidation Reject(string key, string message) => new ReactionSetupValidation(false, key, message, "");
}
