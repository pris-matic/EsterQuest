public readonly struct EsterCheckResult
{
    public bool IsValid { get; }
    public bool IsAccepted { get; }
    public bool IsByproduct { get; }
    public string ProductId { get; }
    public string ProductName { get; }
    public string ScentDescription { get; }
    public string Message { get; }

    private EsterCheckResult(bool valid, bool accepted, bool byproduct, string productId,
        string name, string scent, string message)
    {
        IsValid = valid;
        IsAccepted = accepted;
        IsByproduct = byproduct;
        ProductId = productId ?? string.Empty;
        ProductName = name ?? string.Empty;
        ScentDescription = scent ?? string.Empty;
        Message = message ?? string.Empty;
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
                "This is not the ester I was looking for.");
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
