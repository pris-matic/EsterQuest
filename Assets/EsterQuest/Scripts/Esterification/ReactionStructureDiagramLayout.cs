using UnityEngine;

public readonly struct ReactionStructureDiagramLayout
{
    public const float ProductHeight = 1.28f;
    public const float WaterHeight = ProductHeight;
    public const float VisibleTileFraction = 150f / 152f;
    private const float Pitch = ProductHeight * VisibleTileFraction;
    private const float Diagonal = 0.75f * Pitch;
    private const float WaterPitch = WaterHeight * VisibleTileFraction;

    public bool HasAlcoholTail { get; }

    public ReactionStructureDiagramLayout(ReactionStructureAssembly model)
    {
        HasAlcoholTail = model != null && model.IsSocketRevealed(ReactionStructureSocket.ProductAlcoholTail);
    }

    public Vector2 CenterAt(ReactionStructureSocket socket) => socket switch
    {
        ReactionStructureSocket.ProductAcidSide => new Vector2(-1.5f * Pitch, -Diagonal),
        ReactionStructureSocket.ProductCarbonyl => new Vector2(-Pitch, 0f),
        ReactionStructureSocket.ProductOxygen => Vector2.zero,
        ReactionStructureSocket.ProductAlcoholSide => HasAlcoholTail
            ? new Vector2(Pitch, 0f) : new Vector2(0.5f * Pitch, -Diagonal),
        // These mutually exclusive branches share the ring/chain's outside edge.
        // That edge leaves a full gap between the phenolic OH and the carbonyl.
        ReactionStructureSocket.ProductPhenolicOH or ReactionStructureSocket.ProductAcidTail =>
            new Vector2(-2.5f * Pitch, -Diagonal),
        ReactionStructureSocket.ProductAlcoholTail => new Vector2(1.5f * Pitch, -Diagonal),
        ReactionStructureSocket.ProductAlcoholEnd => new Vector2(2.5f * Pitch, -Diagonal),
        ReactionStructureSocket.WaterOH => new Vector2(-0.5f * WaterPitch, -4.7f),
        ReactionStructureSocket.WaterH => new Vector2(0.5f * WaterPitch, -4.7f),
        _ => Vector2.zero
    };

}
