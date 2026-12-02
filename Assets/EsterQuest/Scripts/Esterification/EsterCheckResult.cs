using System;

public enum EsterSideMismatch
{
    Unknown,
    None,
    Acid,
    Alcohol,
    Both
}

public readonly struct EsterCheckResult
{
    public bool IsValid { get; }
    public bool IsAccepted { get; }
    public bool IsByproduct { get; }
    public string ProductId { get; }
    public string ProductName { get; }
    public string ScentDescription { get; }
    public string Message { get; }
    public EsterSideMismatch MismatchedSides { get; }

    private EsterCheckResult(bool valid, bool accepted, bool byproduct, string productId,
        string name, string scent, string message,
        EsterSideMismatch mismatchedSides = EsterSideMismatch.Unknown)
    {
        IsValid = valid;
        IsAccepted = accepted;
        IsByproduct = byproduct;
        ProductId = productId ?? string.Empty;
        ProductName = name ?? string.Empty;
        ScentDescription = scent ?? string.Empty;
        Message = message ?? string.Empty;
        MismatchedSides = mismatchedSides;
    }

    public static EsterCheckResult Invalid(string message) =>
        new EsterCheckResult(false, false, false, string.Empty, string.Empty,
            string.Empty, message);

    public static EsterCheckResult ForRecipe(ReactionPuzzleDefinition definition,
        ReactionTransformationDefinition recipe, bool accepted)
    {
        string productId = recipe.productComponentIds[0];
        string name = definition.FindComponent(productId)?.displayName ?? productId;
        return new EsterCheckResult(true, accepted, false, productId, name,
            recipe.scentDescription,
            accepted ? "This is the ester I was looking for." :
                "This is not the ester I was looking for.",
            CompareSides(recipe, definition.TargetRecipe));
    }

    private static EsterSideMismatch CompareSides(
        ReactionTransformationDefinition recipe, ReactionTransformationDefinition target)
    {
        if (target == null ||
            string.IsNullOrWhiteSpace(recipe.acidDerivedFragment) ||
            string.IsNullOrWhiteSpace(recipe.alcoholDerivedFragment) ||
            string.IsNullOrWhiteSpace(target.acidDerivedFragment) ||
            string.IsNullOrWhiteSpace(target.alcoholDerivedFragment))
            return EsterSideMismatch.Unknown;

        bool acidMatches = string.Equals(recipe.acidDerivedFragment.Trim(),
            target.acidDerivedFragment.Trim(), StringComparison.Ordinal);
        bool alcoholMatches = string.Equals(recipe.alcoholDerivedFragment.Trim(),
            target.alcoholDerivedFragment.Trim(), StringComparison.Ordinal);
        if (acidMatches)
            return alcoholMatches ? EsterSideMismatch.None : EsterSideMismatch.Alcohol;
        return alcoholMatches ? EsterSideMismatch.Acid : EsterSideMismatch.Both;
    }

    public static EsterCheckResult ForByproduct(
        ReactionPuzzleDefinition definition, string componentId)
    {
        string name = definition?.FindComponent(componentId)?.displayName ??
            componentId;
        return new EsterCheckResult(true, false, true, componentId, name,
            string.Empty, "This is a reaction by-product.");
    }
}
