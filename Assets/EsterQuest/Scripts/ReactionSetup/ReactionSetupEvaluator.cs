using System;

public enum ReactionSetupEsterAmount
{
    Some,
    More
}

public sealed class ReactionSetupValidation
{
    internal ReactionSetupValidation(bool canRun, string mistakeKey,
        string message, string productName)
    {
        this.canRun = canRun;
        this.mistakeKey = mistakeKey ?? string.Empty;
        this.message = message ?? string.Empty;
        this.productName = productName ?? string.Empty;
    }

    public bool canRun { get; }
    public string mistakeKey { get; }
    public string message { get; }
    public string productName { get; }
}

public sealed class ReactionSetupOutcome
{
    internal ReactionSetupOutcome(ReactionSetupEsterAmount esterLevel,
        bool waterInReaction, bool waterCollected, bool reactantsRemain,
        string productName, float durationSeconds,
        bool sampleWaterReducedByDrying = false)
    {
        this.esterLevel = esterLevel;
        this.waterInReaction = waterInReaction;
        this.waterCollected = waterCollected;
        this.reactantsRemain = reactantsRemain;
        this.productName = productName ?? string.Empty;
        this.durationSeconds = durationSeconds;
        this.sampleWaterReducedByDrying = sampleWaterReducedByDrying;
    }

    public ReactionSetupEsterAmount esterLevel { get; }
    public bool waterInReaction { get; }
    public bool waterCollected { get; }
    public bool reactantsRemain { get; }
    public string productName { get; }
    public float durationSeconds { get; }
    public bool sampleWaterReducedByDrying { get; }

    internal ReactionSetupOutcome WithDriedSample()
    {
        return new ReactionSetupOutcome(esterLevel, waterInReaction,
            waterCollected, reactantsRemain, productName, durationSeconds, true);
    }
}

public static class ReactionSetupEvaluator
{
    public static ReactionSetupValidation Evaluate(
        ReactionSetupDefinition definition,
        ReactionSetupConfiguration configuration,
        ReactionSetupRunKind runKind)
    {
        if (definition == null)
            return Reject("This station has no reaction definition.");
        if (definition.runDurationSeconds <= 0f)
            return Reject("This station has no valid model heating time.");
        if (configuration.heaterMode == ReactionSetupHeaterMode.OpenFlame)
            return Reject("Use the controlled electric heater; vapors must not meet a flame.",
                "open_flame");
        if (!configuration.condenserOpen)
            return Reject("Keep the condenser top open while the model heats.",
                "closed_condenser");
        if (configuration.heaterMode != ReactionSetupHeaterMode.Electric)
            return Reject("Turn on the controlled electric heater to begin a run.");

        if (string.IsNullOrWhiteSpace(configuration.acidId) ||
            string.IsNullOrWhiteSpace(configuration.alcoholId))
            return Reject("Choose an acid and an alcohol for the fresh charge.");

        definition.TryGetProductName(configuration.acidId,
            configuration.alcoholId, out string productName);
        if (!string.Equals(configuration.acidId, definition.targetAcidId,
                StringComparison.Ordinal))
        {
            string key = configuration.acidId == "propanoic_acid"
                ? "propanoic_acid" : string.Empty;
            return Reject(WrongProductMessage("acid", productName),
                key, productName);
        }
        if (!string.Equals(configuration.alcoholId, definition.targetAlcoholId,
                StringComparison.Ordinal))
        {
            string key = configuration.alcoholId == "phenethyl_alcohol"
                ? "phenethyl_alcohol" : string.Empty;
            return Reject(WrongProductMessage("alcohol", productName),
                key, productName);
        }
        if (string.IsNullOrEmpty(productName))
            return Reject("This station has no product rule for its target pair.");

        ReactionSetupRouteSnapshot route = configuration.route;
        if (route == null)
            return Reject("Join the flow channels before running the model.",
                "unjoined_route", productName);
        if (route.kind == ReactionSetupRouteKind.Invalid)
            return Reject(string.IsNullOrWhiteSpace(route.diagnostic)
                ? "The flow layout is ambiguous or loops back on itself."
                : route.diagnostic, string.Empty, productName);
        if (route.kind == ReactionSetupRouteKind.LosesMaterial)
            return Reject("Useful condensed liquid reaches waste instead of the flask.",
                "material_loss", productName);
        if (route.kind == ReactionSetupRouteKind.Disconnected)
        {
            string key = route.mistakeKey == "missing_organic_return"
                ? "missing_organic_return" : "unjoined_route";
            return Reject(route.diagnostic, key, productName);
        }

        if (runKind == ReactionSetupRunKind.Baseline)
        {
            if (route.kind != ReactionSetupRouteKind.ReturnAll)
                return Reject("First run the ordinary reflux circuit for comparison.",
                    string.Empty, productName);
            return Accept("The ordinary reflux route is ready for one fresh charge.",
                productName);
        }
        if (runKind == ReactionSetupRunKind.CollectWater)
        {
            if (route.kind == ReactionSetupRouteKind.ReturnAll ||
                !route.waterRetained)
                return Reject("The water still returns to the flask; collect it during the run.",
                    "missing_water_collector", productName);
            if (!route.organicReturns ||
                route.kind != ReactionSetupRouteKind.CollectWaterReturnOrganic)
                return Reject("The trap's upper organic liquid still needs a return path.",
                    "missing_organic_return", productName);
            return Accept("The trap retains water and organic liquid returns to the flask.",
                productName);
        }

        return Reject("This comparison stage is unknown.", string.Empty,
            productName);
    }

    public static ReactionSetupOutcome Simulate(
        ReactionSetupDefinition definition,
        ReactionSetupRouteSnapshot route)
    {
        return Simulate(definition, route,
            definition == null ? 0f : definition.runDurationSeconds);
    }

    internal static ReactionSetupOutcome Simulate(
        ReactionSetupDefinition definition,
        ReactionSetupRouteSnapshot route, float durationSeconds)
    {
        if (definition == null)
            throw new ArgumentNullException(nameof(definition));
        if (route == null ||
            (route.kind != ReactionSetupRouteKind.ReturnAll &&
             route.kind != ReactionSetupRouteKind.CollectWaterReturnOrganic))
            throw new ArgumentException("A completed, valid flow route is required.",
                nameof(route));
        if (durationSeconds <= 0f)
            throw new ArgumentException("The model heating time must be positive.",
                nameof(durationSeconds));

        bool collected = route.kind ==
            ReactionSetupRouteKind.CollectWaterReturnOrganic;
        return new ReactionSetupOutcome(
            collected ? ReactionSetupEsterAmount.More : ReactionSetupEsterAmount.Some,
            !collected, collected, true, definition.targetEsterName,
            durationSeconds);
    }

    private static ReactionSetupValidation Accept(string message, string productName)
    {
        return new ReactionSetupValidation(true, string.Empty, message, productName);
    }

    private static ReactionSetupValidation Reject(string message,
        string mistakeKey = "", string productName = "")
    {
        return new ReactionSetupValidation(false, mistakeKey, message, productName);
    }

    private static string WrongProductMessage(string reagent, string productName)
    {
        return string.IsNullOrWhiteSpace(productName)
            ? "That " + reagent + " does not match this station's target ester."
            : "That pair could form " + productName +
                ", a different ester from this station's target.";
    }
}
