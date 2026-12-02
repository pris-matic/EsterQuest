using System;
using System.Collections.Generic;

// A net-connectivity model. It deliberately does not simulate an acid-catalyzed mechanism.
public enum ReactionStructurePieceRole
{
    AcidSide,
    Carbonyl,
    CarboxylOH,
    PhenolicOH,
    AlcoholH,
    AlcoholOxygen,
    AlcoholSide,
    AcidTail,
    AlcoholTail,
    AlcoholEnd
}

public enum ReactionStructureSocket
{
    ProductAcidSide,
    ProductCarbonyl,
    ProductOxygen,
    ProductAlcoholSide,
    ProductPhenolicOH,
    WaterOH,
    WaterH,
    ProductAcidTail,
    ProductAlcoholTail,
    ProductAlcoholEnd
}

public sealed class ReactionStructurePiece
{
    public string SourceId { get; }
    public string Label { get; }
    public ReactionStructurePieceRole Role { get; }

    public ReactionStructurePiece(string sourceId, string label,
        ReactionStructurePieceRole role)
    {
        SourceId = sourceId;
        Label = label;
        Role = role;
    }
}

public sealed class ReactionStructureAssembly
{
    private readonly List<ReactionStructurePiece> pieces = new List<ReactionStructurePiece>(10);
    private readonly Dictionary<ReactionStructureSocket, int> placed =
        new Dictionary<ReactionStructureSocket, int>();
    private readonly HashSet<ReactionStructureSocket> fixedGuideSockets =
        new HashSet<ReactionStructureSocket>();
    private int selected = -1;
    private int guidanceLevel = 2;
    internal static readonly ReactionStructureSocket[] Sockets =
        (ReactionStructureSocket[])Enum.GetValues(typeof(ReactionStructureSocket));

    public string AcidId { get; private set; } = string.Empty;
    public string AlcoholId { get; private set; } = string.Empty;
    public bool AcidSplit => !string.IsNullOrEmpty(AcidId);
    public bool AlcoholSplit => !string.IsNullOrEmpty(AlcoholId);
    public int SelectedPieceIndex => selected;
    public int PlacedCount => placed.Count;
    public bool HasCompleteAttempt => AcidId.Length > 0 &&
        AlcoholId.Length > 0 && pieces.Count > 0 && placed.Count == pieces.Count;
    public IReadOnlyList<ReactionStructurePiece> Pieces => pieces;

    public void SetGuidanceLevel(int level)
    {
        guidanceLevel = level;
        if (guidanceLevel != 1) return;
        SeedGuidedSide(true);
        SeedGuidedSide(false);
    }

    public bool SetAcid(string acidId)
    {
        acidId = acidId ?? string.Empty;
        if (acidId.Length > 0 && !TryAcid(acidId, out _, out _)) return false;
        if (acidId == AcidId) return true;
        ReplaceSide(true, acidId);
        return true;
    }

    public bool SetAlcohol(string alcoholId)
    {
        alcoholId = alcoholId ?? string.Empty;
        if (alcoholId.Length > 0 && !TryAlcohol(alcoholId, out _)) return false;
        if (alcoholId == AlcoholId) return true;
        ReplaceSide(false, alcoholId);
        return true;
    }

    public bool LoadPair(string acidId, string alcoholId)
    {
        return SetAcid(acidId) && SetAlcohol(alcoholId) &&
            AcidId.Length > 0 && AlcoholId.Length > 0;
    }

    public void Clear()
    {
        AcidId = string.Empty;
        AlcoholId = string.Empty;
        selected = -1;
        placed.Clear();
        fixedGuideSockets.Clear();
        pieces.Clear();
    }

    public bool SplitAcid()
    {
        // Pieces are exposed as soon as their own cart is docked.
        return false;
    }

    public bool SplitAlcohol()
    {
        // Kept temporarily for callers in older saved scenes.
        return false;
    }

    public bool SelectPiece(int index)
    {
        if (index < 0 || index >= pieces.Count || IsPlaced(index)) return false;
        selected = selected == index ? -1 : index;
        return true;
    }

    internal void CancelSelection() => selected = -1;

    public bool UseSocket(ReactionStructureSocket socket)
    {
        if (!IsSocketRevealed(socket)) return false;
        if (selected >= 0)
        {
            if (placed.ContainsKey(socket)) return false;
            placed[socket] = selected;
            selected = -1;
            return true;
        }
        return !fixedGuideSockets.Contains(socket) && placed.Remove(socket);
    }

    public int GetPieceAt(ReactionStructureSocket socket) =>
        placed.TryGetValue(socket, out int index) ? index : -1;

    public bool IsFixedSocket(ReactionStructureSocket socket) =>
        fixedGuideSockets.Contains(socket);

    internal bool IsSocketRevealed(ReactionStructureSocket socket) =>
        IndexOfRole(RoleFor(socket)) >= 0;

    internal bool HasCorrectPieceAt(ReactionStructureSocket socket) =>
        placed.TryGetValue(socket, out int index) && pieces[index].Role == RoleFor(socket);

    internal string WrongPlacementHint(ReactionStructureSocket socket) =>
        GetPieceAt(socket) >= 0 && !HasCorrectPieceAt(socket) ? ConnectionHint(socket) : null;

    public bool IsPlaced(int pieceIndex)
    {
        foreach (int index in placed.Values)
            if (index == pieceIndex) return true;
        return false;
    }

    public bool CanRun(out string reason)
    {
        if (AcidId.Length == 0 || AlcoholId.Length == 0)
        {
            reason = "Dock one intact acid and one intact alcohol first.";
            return false;
        }
        foreach (ReactionStructureSocket socket in Sockets)
        {
            reason = WrongPlacementHint(socket);
            if (reason != null) return false;
        }
        if (placed.Count != pieces.Count)
        {
            reason = guidanceLevel == 1
                ? "Attach the remaining carbon-side groups to complete the ester."
                : "Place every piece in the ester or water collector.";
            return false;
        }
        reason = string.Empty;
        return true;
    }

    private void ReplaceSide(bool acidSide, string id)
    {
        var retained = new Dictionary<ReactionStructureSocket,
            ReactionStructurePieceRole>();
        var retainedFixed = new HashSet<ReactionStructureSocket>();
        foreach (KeyValuePair<ReactionStructureSocket, int> entry in placed)
        {
            ReactionStructurePiece piece = pieces[entry.Value];
            if (IsAcidRole(piece.Role) != acidSide)
            {
                retained.Add(entry.Key, piece.Role);
                if (fixedGuideSockets.Contains(entry.Key))
                    retainedFixed.Add(entry.Key);
            }
        }
        ReactionStructurePieceRole? retainedSelection = null;
        if (selected >= 0 && IsAcidRole(pieces[selected].Role) != acidSide)
            retainedSelection = pieces[selected].Role;

        if (acidSide) AcidId = id;
        else AlcoholId = id;
        pieces.Clear();
        placed.Clear();
        fixedGuideSockets.Clear();
        selected = -1;
        AddAcidPieces();
        AddAlcoholPieces();
        foreach (KeyValuePair<ReactionStructureSocket,
            ReactionStructurePieceRole> entry in retained)
        {
            if (!IsSocketRevealed(entry.Key)) continue;

            int index = IndexOfRole(entry.Value);
            if (index >= 0)
            {
                placed.Add(entry.Key, index);
                if (retainedFixed.Contains(entry.Key))
                    fixedGuideSockets.Add(entry.Key);
            }
        }
        if (retainedSelection.HasValue)
            selected = IndexOfRole(retainedSelection.Value);

        if (guidanceLevel == 1 && id.Length > 0)
            SeedGuidedSide(acidSide);
    }

    private void AddAcidPieces()
    {
        if (!TryAcid(AcidId, out string side, out bool phenolic)) return;
        pieces.Add(new ReactionStructurePiece(AcidId, side,
            ReactionStructurePieceRole.AcidSide));
        pieces.Add(new ReactionStructurePiece(AcidId, "C(=O)",
            ReactionStructurePieceRole.Carbonyl));
        pieces.Add(new ReactionStructurePiece(AcidId, "carboxyl –OH",
            ReactionStructurePieceRole.CarboxylOH));
        if (AcidId == "propanoic_acid")
            pieces.Add(new ReactionStructurePiece(AcidId, "CH3",
                ReactionStructurePieceRole.AcidTail));
        if (phenolic)
            pieces.Add(new ReactionStructurePiece(AcidId, "ring –OH",
                ReactionStructurePieceRole.PhenolicOH));
    }

    private void AddAlcoholPieces()
    {
        if (!TryAlcohol(AlcoholId, out string side)) return;
        pieces.Add(new ReactionStructurePiece(AlcoholId, "hydroxyl H",
            ReactionStructurePieceRole.AlcoholH));
        pieces.Add(new ReactionStructurePiece(AlcoholId, "–O–",
            ReactionStructurePieceRole.AlcoholOxygen));
        pieces.Add(new ReactionStructurePiece(AlcoholId, side,
            ReactionStructurePieceRole.AlcoholSide));
        string tail = AlcoholId switch
        {
            "ethanol" => "CH3",
            "propan_1_ol" => "CH2",
            "benzyl_alcohol" => "C6H5",
            _ => null
        };
        if (tail != null)
            pieces.Add(new ReactionStructurePiece(AlcoholId, tail,
                ReactionStructurePieceRole.AlcoholTail));
        if (AlcoholId == "propan_1_ol")
            pieces.Add(new ReactionStructurePiece(AlcoholId, "CH3",
                ReactionStructurePieceRole.AlcoholEnd));
    }

    private void SeedGuidePiece(ReactionStructurePieceRole role,
        ReactionStructureSocket socket)
    {
        if (placed.ContainsKey(socket)) return;
        int index = IndexOfRole(role);
        if (index < 0) return;
        placed.Add(socket, index);
        fixedGuideSockets.Add(socket);
    }

    private void SeedGuidedSide(bool acidSide)
    {
        if (acidSide && AcidId.Length > 0)
        {
            SeedGuidePiece(ReactionStructurePieceRole.Carbonyl,
                ReactionStructureSocket.ProductCarbonyl);
            SeedGuidePiece(ReactionStructurePieceRole.CarboxylOH,
                ReactionStructureSocket.WaterOH);
        }
        else if (!acidSide && AlcoholId.Length > 0)
        {
            SeedGuidePiece(ReactionStructurePieceRole.AlcoholOxygen,
                ReactionStructureSocket.ProductOxygen);
            SeedGuidePiece(ReactionStructurePieceRole.AlcoholH,
                ReactionStructureSocket.WaterH);
        }
    }

    internal int IndexOfRole(ReactionStructurePieceRole role)
    {
        for (int index = 0; index < pieces.Count; index++)
            if (pieces[index].Role == role) return index;
        return -1;
    }

    internal static bool IsAcidRole(ReactionStructurePieceRole role) =>
        role <= ReactionStructurePieceRole.PhenolicOH || role == ReactionStructurePieceRole.AcidTail;

    internal static ReactionStructurePieceRole RoleFor(ReactionStructureSocket socket)
    {
        switch (socket)
        {
            case ReactionStructureSocket.ProductAcidSide:
                return ReactionStructurePieceRole.AcidSide;
            case ReactionStructureSocket.ProductCarbonyl:
                return ReactionStructurePieceRole.Carbonyl;
            case ReactionStructureSocket.ProductOxygen:
                return ReactionStructurePieceRole.AlcoholOxygen;
            case ReactionStructureSocket.ProductAlcoholSide:
                return ReactionStructurePieceRole.AlcoholSide;
            case ReactionStructureSocket.ProductPhenolicOH:
                return ReactionStructurePieceRole.PhenolicOH;
            case ReactionStructureSocket.WaterOH:
                return ReactionStructurePieceRole.CarboxylOH;
            case ReactionStructureSocket.ProductAcidTail:
                return ReactionStructurePieceRole.AcidTail;
            case ReactionStructureSocket.ProductAlcoholTail:
                return ReactionStructurePieceRole.AlcoholTail;
            case ReactionStructureSocket.ProductAlcoholEnd:
                return ReactionStructurePieceRole.AlcoholEnd;
            default:
                return ReactionStructurePieceRole.AlcoholH;
        }
    }

    private static string ConnectionHint(ReactionStructureSocket socket)
    {
        switch (socket)
        {
            case ReactionStructureSocket.ProductAcidSide:
                return "The chain attached directly to C(=O) must come from the acid cart.";
            case ReactionStructureSocket.ProductCarbonyl:
                return "The acid's carbonyl belongs at the C=O center.";
            case ReactionStructureSocket.ProductOxygen:
                return "The bridge oxygen between C=O and the next chain comes from the alcohol cart.";
            case ReactionStructureSocket.ProductAlcoholSide:
                return "The chain after the bridge oxygen must come from the alcohol cart.";
            case ReactionStructureSocket.ProductAcidTail:
                return "Finish the acid-side carbon chain with its terminal CH3.";
            case ReactionStructureSocket.ProductAlcoholTail:
                return "Check what attaches to the carbon after the ester oxygen.";
            case ReactionStructureSocket.ProductAlcoholEnd:
                return "Put the terminal CH3 at the end of the alcohol-side chain.";
            case ReactionStructureSocket.ProductPhenolicOH:
            case ReactionStructureSocket.WaterOH:
                return "The carboxyl –OH forms water; a ring –OH stays on the ring.";
            default:
                return "The alcohol's hydroxyl H belongs in water.";
        }
    }

    private static bool TryAcid(string id, out string side, out bool phenolic)
    {
        phenolic = false;
        switch (id)
        {
            case "ethanoic_acid": side = "CH3–"; return true;
            case "propanoic_acid": side = "CH2"; return true;
            case "benzoic_acid": side = "C6H5–"; return true;
            case "salicylic_acid":
                side = "C6H4–";
                phenolic = true;
                return true;
            default: side = string.Empty; return false;
        }
    }

    private static bool TryAlcohol(string id, out string side)
    {
        switch (id)
        {
            case "methanol": side = "–CH3"; return true;
            case "ethanol":
            case "propan_1_ol":
            case "benzyl_alcohol": side = "CH2"; return true;
            default: side = string.Empty; return false;
        }
    }
}
