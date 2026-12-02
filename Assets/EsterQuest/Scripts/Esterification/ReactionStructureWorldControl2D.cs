using TMPro;
using UnityEngine;

public enum ReactionStructureControlKind
{
    SplitAcid,
    SplitAlcohol,
    Piece,
    Socket
}

public sealed class ReactionStructureWorldControl2D : InteractableObject
{
    internal const float TrayTileHeight = 1.65f;
    [SerializeField] private ReactionStructureBench2D bench;
    [SerializeField] private ReactionStructureControlKind kind;
    [SerializeField] private int index;
    [SerializeField] private TMP_Text label;
    [SerializeField] private SpriteRenderer tile;
    [SerializeField] private Color baseColor = Color.gray;
    private SpriteRenderer focusFace;
    private Color faceColor;
    private bool focused;
    private bool available;

    public ReactionStructureControlKind Kind => kind;
    public int Index => index;
    public override string PromptText => IsFixedGuidePoint
        ? "This guide group is fixed in place"
        : available ? base.PromptText
        : IsPlacedPiece ? "This group is already attached"
        : kind == ReactionStructureControlKind.Piece
            ? "Dock the source cart to reveal this group"
            : IsWaterPoint ? "Dock the water contributor's source cart first"
                : "This bond point is not ready yet";

    private bool IsWaterPoint => kind == ReactionStructureControlKind.Socket &&
        (index == (int)ReactionStructureSocket.WaterOH ||
         index == (int)ReactionStructureSocket.WaterH);

    private bool IsFixedGuidePoint => kind == ReactionStructureControlKind.Socket &&
        bench != null &&
        bench.Model.IsFixedSocket((ReactionStructureSocket)index);

    private bool IsPlacedPiece
    {
        get
        {
            if (kind != ReactionStructureControlKind.Piece || bench == null)
                return false;
            for (int piece = 0; piece < bench.Model.Pieces.Count; piece++)
                if ((int)bench.Model.Pieces[piece].Role == index &&
                    bench.Model.IsPlaced(piece)) return true;
            return false;
        }
    }

    public void Configure(ReactionStructureBench2D owner,
        ReactionStructureControlKind controlKind, int controlIndex,
        TMP_Text caption, SpriteRenderer renderer, Color color)
    {
        bench = owner;
        kind = controlKind;
        index = controlIndex;
        label = caption;
        tile = renderer;
        baseColor = color;
        promptText = kind == ReactionStructureControlKind.SplitAcid
            ? "Press E to split the docked acid"
            : kind == ReactionStructureControlKind.SplitAlcohol
                ? "Press E to split the docked alcohol"
                : kind == ReactionStructureControlKind.Piece
                    ? "Press E to select or return this molecular group"
                    : "Press E to attach or remove a group at this bond point";
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (!available)
        {
            bench?.Report(IsFixedGuidePoint
                ? "This guide group is already fixed in place."
                : IsPlacedPiece
                ? "This group is already attached. Use its bond point to move it."
                : kind == ReactionStructureControlKind.Piece
                ? "Dock this piece's source molecule first."
                : IsWaterPoint
                    ? "Dock the acid or alcohol that supplies this water piece first."
                    : "Dock the molecule that supplies this bond point first.");
            return;
        }
        bench?.Use(this);
    }

    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus;
        ApplyTint();
    }

    internal void ShowPiece(string caption, Sprite sprite, Color ink, bool active, bool selected)
    {
        available = active;
        if (label != null)
        {
            label.text = caption;
            label.color = ink;
            label.fontSize = caption.Length >= 6 ? 2.6f : 3f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }
        if (tile != null && sprite != null)
        {
            tile.sprite = sprite;
            float scale = TrayTileHeight / sprite.bounds.size.y;
            tile.transform.localScale = new Vector3(scale, scale, 1f);
        }
        focusFace = tile;
        faceColor = selected ? new Color(1f, 0.92f, 0.72f)
            : sprite != null ? Color.white : baseColor;
        ApplyTint();
    }

    internal ReactionStructureWorldControl2D CopyFor(int newIndex, string objectName, Vector3 offset)
    {
        var copy = Instantiate(this, transform.parent);
        copy.name = objectName;
        copy.transform.position = transform.position + offset;
        copy.index = newIndex;
        return copy;
    }

    public void ShowSocket(Vector3 position, float height, bool active, SpriteRenderer face)
    {
        available = active;
        transform.position = position;
        if (TryGetComponent(out BoxCollider2D trigger))
        {
            trigger.offset = Vector2.zero;
            trigger.size = new Vector2(height * 0.85f, height * 0.72f);
        }
        if (tile != null) tile.enabled = false;
        if (label != null) label.enabled = false;
        focusFace = face;
        if (face != null) faceColor = face.color;
        ApplyTint();
    }

    private void ApplyTint()
    {
        if (focusFace != null)
            focusFace.color = focused
                ? Color.Lerp(faceColor, new Color(1f, 0.90f, 0.60f, 1f), 0.45f)
                : faceColor;
    }
}
