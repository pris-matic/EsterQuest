using System;
using TMPro;
using UnityEngine;

public sealed class ReactionStructureDiagram2D : MonoBehaviour
{
    [SerializeField] private Material bondMaterial;
    [SerializeField] private TMP_FontAsset atomFont;
    [SerializeField] private Sprite neutralHexagon;
    [SerializeField] private Sprite acidHexagon;
    [SerializeField] private Sprite alcoholHexagon;

    private static readonly Color AcidInk = new Color32(125, 31, 41, 255);
    private static readonly Color AlcoholInk = new Color32(26, 64, 130, 255);
    private static readonly Color GreyInk = new Color32(68, 65, 64, 255);
    private static readonly Color WrongInk = new Color32(139, 65, 25, 255);
    private static readonly Vector2[] Corners =
    {
        new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(1f, -0.5f),
        new Vector2(0f, -1f), new Vector2(-1f, -0.5f), new Vector2(-1f, 0.5f)
    };

    private static Material fallbackBondMaterial;
    private readonly SpriteRenderer[] socketFaces = new SpriteRenderer[ReactionStructureAssembly.Sockets.Length];
    private Transform drawing;

    public void Configure(Material material, TMP_FontAsset font,
        Sprite neutral, Sprite acid, Sprite alcohol)
    {
        bondMaterial = material;
        atomFont = font;
        neutralHexagon = neutral;
        acidHexagon = acid;
        alcoholHexagon = alcohol;
    }

    public ReactionStructureDiagramLayout Refresh(ReactionStructureAssembly model,
        int guidanceLevel, ReactionTransformationDefinition target)
    {
        drawing = ClearDrawing(transform, "DrawnMolecule");
        Array.Clear(socketFaces, 0, socketFaces.Length);
        var layout = new ReactionStructureDiagramLayout(model);
        if (model == null) return layout;

        bool guided = guidanceLevel == 2;
        if (guided && !model.AcidSplit && !model.AlcoholSplit)
        {
            string[] inputs = target?.reactantComponentIds;
            if (inputs != null && inputs.Length == 2)
            {
                var example = new ReactionStructureAssembly();
                if (example.LoadPair(inputs[0], inputs[1]) || example.LoadPair(inputs[1], inputs[0]))
                {
                    layout = new ReactionStructureDiagramLayout(example);
                    DrawSlots(drawing, example, layout, true, preview: true);
                }
            }
        }
        else
        {
            DrawSlots(drawing, model, layout, guided);
        }
        return layout;
    }

    internal SpriteRenderer SocketFace(ReactionStructureSocket socket) => socketFaces[(int)socket];

    internal Sprite TrayFace(ReactionStructurePiece piece, bool used) => used
        ? neutralHexagon : IsAcid(piece) ? acidHexagon : alcoholHexagon;

    internal static Color TrayInk(ReactionStructurePiece piece, bool used) =>
        used ? GreyInk : IsAcid(piece) ? AcidInk : AlcoholInk;

    internal static string TrayCaption(ReactionStructurePiece piece) => piece.Role switch
    {
        ReactionStructurePieceRole.CarboxylOH => "Acid\nOH",
        ReactionStructurePieceRole.PhenolicOH => "Ring\nOH",
        _ => Formula(piece)
    };

    internal void DrawTrayRing(ReactionStructurePiece piece, Vector3 worldCenter, float height, bool used)
    {
        if (!IsRing(Formula(piece))) return;
        Vector2 center = transform.InverseTransformPoint(worldCenter);
        Color ink = TrayInk(piece, used);
        DrawRingLines(drawing, center, height, ink);
    }

    internal void DrawCarriedPiece(Transform parent, ReactionStructurePiece piece)
    {
        Transform root = ClearDrawing(parent, "CarriedHexagon");
        if (piece == null) return;
        const float height = 1f;
        Vector2 center = Vector2.zero;
        Vector2? hydroxyl = piece.Role is ReactionStructurePieceRole.CarboxylOH or
            ReactionStructurePieceRole.PhenolicOH ? WaterOxygenOffset(height) : null;
        DrawPart(root, "Held", piece, center, height, false, false, hydroxyl);
    }

    private void DrawSlots(Transform root, ReactionStructureAssembly model,
        ReactionStructureDiagramLayout layout, bool guide, bool preview = false)
    {
        foreach (ReactionStructureSocket socket in ReactionStructureAssembly.Sockets)
        {
            const float height = ReactionStructureDiagramLayout.ProductHeight;
            bool water = socket is ReactionStructureSocket.WaterOH or ReactionStructureSocket.WaterH;
            if (!model.IsSocketRevealed(socket) || (preview && water)) continue;
            int placed = model.GetPieceAt(socket);
            bool ghost = guide && placed < 0 && !water;
            int index = ghost ? model.IndexOfRole(ReactionStructureAssembly.RoleFor(socket)) : placed;
            ReactionStructurePiece piece = index >= 0 ? model.Pieces[index] : null;
            bool wrong = placed >= 0 && !model.HasCorrectPieceAt(socket);
            Vector2 center = layout.CenterAt(socket);
            // The inset shows that a misplaced tile has not joined its neighbors.
            float faceHeight = wrong ? height * 0.79f : height;
            Vector2? hydroxylOxygen = piece?.Role is ReactionStructurePieceRole.CarboxylOH or
                ReactionStructurePieceRole.PhenolicOH ? WaterOxygenOffset(faceHeight) : null;
            SpriteRenderer face = DrawPart(root, socket.ToString(), piece, center,
                faceHeight, ghost, wrong, hydroxylOxygen);
            if (!preview) socketFaces[(int)socket] = face;
        }
    }

    private SpriteRenderer DrawPart(Transform root, string id, ReactionStructurePiece piece,
        Vector2 center, float height, bool guide, bool wrong, Vector2? hydroxylOxygen = null)
    {
        bool empty = piece == null;
        bool acid = !empty && IsAcid(piece);
        Color ink = wrong ? WrongInk : guide || empty ? GreyInk : acid ? AcidInk : AlcoholInk;
        Sprite sprite = guide || empty ? neutralHexagon : acid ? acidHexagon : alcoholHexagon;
        Color tint = empty ? new Color(1f, 1f, 1f, 0.60f)
            : guide ? new Color(1f, 1f, 1f, 0.84f)
            : wrong ? new Color(1f, 0.81f, 0.60f) : Color.white;
        if (piece?.Role == ReactionStructurePieceRole.Carbonyl)
        {
            SpriteRenderer carbonyl = DrawTile(root, id, null, center, height, sprite, tint, ink);
            Vector2 carbon = center + CarbonylCarbonOffset(height);
            Vector2 oxygen = center + Vector2.up * (0.30f * height);
            DrawFormula(root, carbon, height, "C", ink);
            DrawFormula(root, oxygen, height, "O", ink);
            Vector2 gap = Vector2.up * (0.115f * height);
            Vector2 stroke = Vector2.right * (0.033f * height);
            DrawLine(root, "CarbonylDoubleBond", carbon + gap - stroke, oxygen - gap - stroke,
                0.025f * height, ink);
            DrawLine(root, "CarbonylDoubleBond", carbon + gap + stroke, oxygen - gap + stroke,
                0.025f * height, ink);
            return carbonyl;
        }
        if (hydroxylOxygen.HasValue)
        {
            SpriteRenderer hydroxyl = DrawTile(root, id, null, center, height, sprite, tint, ink);
            Vector2 oxygen = center + hydroxylOxygen.Value;
            Vector2 hydrogen = center - hydroxylOxygen.Value;
            DrawFormula(root, oxygen, height, "O", ink);
            DrawFormula(root, hydrogen, height, "H", ink);
            DrawLink(root, id + "_OHBond", hydrogen, oxygen, height, ink);
            return hydroxyl;
        }
        return DrawTile(root, id, empty ? "+" : Formula(piece), center, height, sprite, tint, ink);
    }

    private SpriteRenderer DrawTile(Transform parent, string id, string caption, Vector2 center,
        float height, Sprite sprite, Color tint, Color ink)
    {
        Transform item = NewChild(parent, "Tile_" + id);
        item.localPosition = center;
        var face = item.gameObject.AddComponent<SpriteRenderer>();
        face.sprite = sprite;
        if (sprite != null)
        {
            float scale = height / sprite.bounds.size.y;
            item.localScale = new Vector3(scale, scale, 1f);
        }
        face.color = tint;
        face.sortingOrder = 8;
        if (!string.IsNullOrEmpty(caption)) DrawFormula(parent, center, height, caption, ink);
        if (IsRing(caption)) DrawRingLines(parent, center, height, ink);
        return face;
    }

    private void DrawFormula(Transform parent, Vector2 center, float height, string caption, Color ink)
    {
        var item = new GameObject("Formula_" + caption, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        item.transform.localPosition = center;
        var label = item.AddComponent<TextMeshPro>();
        label.font = atomFont != null ? atomFont : TMP_Settings.defaultFontAsset;
        label.text = caption;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.fontSize = (caption.Length > 7 ? 1.4f : caption.Length > 4 ? 1.63f : 1.91f) * height;
        label.rectTransform.sizeDelta = new Vector2(height, height);
        label.color = ink;
        label.GetComponent<MeshRenderer>().sortingOrder = 10;
    }

    private void DrawRingLines(Transform parent, Vector2 center, float height, Color ink)
    {
        const float inset = 0.84f;
        const float trim = 0.09f;
        float radius = height * 0.5f * ReactionStructureDiagramLayout.VisibleTileFraction * inset;
        for (int edge = 0; edge < Corners.Length; edge += 2)
        {
            Vector2 start = center + Vector2.Lerp(Corners[edge], Corners[edge + 1], trim) * radius;
            Vector2 end = center + Vector2.Lerp(Corners[edge], Corners[edge + 1], 1f - trim) * radius;
            DrawLine(parent, "RingLine", start, end, height * 0.022f, ink);
        }
    }

    private void DrawLink(Transform root, string name, Vector2 first, Vector2 second,
        float height, Color ink)
    {
        Vector2 pad = (second - first).normalized * (0.13f * height);
        DrawLine(root, name, first + pad, second - pad, height * 0.032f, ink);
    }

    private static Vector2 CarbonylCarbonOffset(float height) => Vector2.down * (0.06f * height);
    private static Vector2 WaterOxygenOffset(float height) => Vector2.right * (0.22f * height);
    private void DrawLine(Transform parent, string name, Vector2 start, Vector2 end, float width, Color ink)
    {
        var line = NewChild(parent, name).gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = bondMaterial != null ? bondMaterial : FallbackMaterial();
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = ink;
        line.sortingOrder = 9;
    }

    private static Transform ClearDrawing(Transform parent, string name)
    {
        Transform root = parent.Find(name);
        if (root == null) return NewChild(parent, name);
        for (int index = root.childCount - 1; index >= 0; index--)
        {
            GameObject old = root.GetChild(index).gameObject;
            old.SetActive(false);
            if (Application.isPlaying) Destroy(old);
            else DestroyImmediate(old);
        }
        return root;
    }

    private static Transform NewChild(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static bool IsRing(string label) => label == "C6H5" || label == "C6H4";
    private static bool IsAcid(ReactionStructurePiece piece) => ReactionStructureAssembly.IsAcidRole(piece.Role);

    private static string Formula(ReactionStructurePiece piece) => piece.Role switch
    {
        ReactionStructurePieceRole.Carbonyl => "C=O",
        ReactionStructurePieceRole.CarboxylOH or ReactionStructurePieceRole.PhenolicOH => "OH",
        ReactionStructurePieceRole.AlcoholH => "H",
        ReactionStructurePieceRole.AlcoholOxygen => "O",
        _ => piece.Label.Trim('\u2013')
    };

    private static Material FallbackMaterial()
    {
        if (fallbackBondMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) fallbackBondMaterial = new Material(shader);
        }
        return fallbackBondMaterial;
    }
}
