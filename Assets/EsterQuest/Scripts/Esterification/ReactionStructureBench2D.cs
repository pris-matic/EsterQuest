using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DefaultExecutionOrder(50)]
public sealed class ReactionStructureBench2D : MonoBehaviour
{
    [SerializeField] private ReactionCombinationZone zone;
    [SerializeField] private ReactionPuzzleDefinition definition;
    [SerializeField] private ReactionPuzzleController controller;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private TMP_Text runStatusLabel;
    [SerializeField] private TMP_Text carriedPieceLabel;
    [SerializeField] private int guidanceLevel = 1;
    [SerializeField] private TMP_Text acidWholeLabel;
    [SerializeField] private TMP_Text alcoholWholeLabel;
    [SerializeField] private ReactionStructureWorldControl2D[] pieceControls;
    [SerializeField] private ReactionStructureWorldControl2D[] socketControls;
    [SerializeField] private ReactionStructureDiagram2D diagram;

    private readonly ReactionStructureAssembly model = new ReactionStructureAssembly();
    private string status = "Dock a whole acid or alcohol to reveal its groups.";
    private PlayerSpriteAnimator2D carryAnimator;
    private RoomCameraZone2D playerBay;
    private SortingGroup heldSorting;
    private ReactionStructurePiece heldPiece;
    private Vector3 liftOrigin;
    private float liftElapsed;

    public ReactionStructureAssembly Model => model;

    public void Configure(ReactionCombinationZone inputZone,
        ReactionPuzzleDefinition puzzle, ReactionPuzzleController owner,
        TMP_Text message, TMP_Text runMessage, TMP_Text carriedPiece,
        int level, TMP_Text acidWhole, TMP_Text alcoholWhole,
        ReactionStructureWorldControl2D[] pieces,
        ReactionStructureWorldControl2D[] sockets,
        ReactionStructureDiagram2D moleculeDiagram)
    {
        zone = inputZone;
        definition = puzzle;
        controller = owner;
        statusLabel = message;
        runStatusLabel = runMessage;
        carriedPieceLabel = carriedPiece;
        guidanceLevel = level;
        acidWholeLabel = acidWhole;
        alcoholWholeLabel = alcoholWhole;
        pieceControls = pieces;
        socketControls = sockets;
        diagram = moleculeDiagram;
        model.SetGuidanceLevel(guidanceLevel);
        SyncPair();
        Refresh();
    }

    private void Start()
    {
        foreach (RoomCameraZone2D candidate in FindObjectsByType<RoomCameraZone2D>())
        {
            if (candidate.gameObject.scene != gameObject.scene || !candidate.Contains(transform.position))
                continue;
            playerBay = candidate;
            break;
        }
        model.SetGuidanceLevel(guidanceLevel);
        SyncPair();
        Refresh();
    }

    private void Update()
    {
        SyncPair();
    }

    private void LateUpdate()
    {
        if (heldPiece == null || carriedPieceLabel == null) return;
        if (carryAnimator == null) ResolveCarryAnimator();
        if (carryAnimator == null) return;
        bool leftBay = playerBay != null && !playerBay.Contains(carryAnimator.transform.position);
        bool canceled = Keyboard.current?.escapeKey.wasPressedThisFrame == true &&
            DialogueBoxUI.Instance?.IsOpen != true;
        if (leftBay || canceled)
        {
            model.CancelSelection();
            status = "Group returned to its tray.";
            Refresh();
            return;
        }
        if (!carryAnimator.TryGetHexagonGrip(out Vector3 grip, out float angle, out float height,
            out int layer, out int order)) return;

        const float liftDuration = 0.22f;
        liftElapsed = Mathf.Min(liftDuration, liftElapsed + Time.deltaTime);
        float lift = Mathf.SmoothStep(0f, 1f, liftElapsed / liftDuration);
        Transform art = carriedPieceLabel.transform;
        Vector3 position = Vector3.Lerp(liftOrigin, grip, lift);
        position.y += Mathf.Sin(lift * Mathf.PI) * height * 0.30f;
        art.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle * lift));
        float scale = Mathf.Lerp(ReactionStructureWorldControl2D.TrayTileHeight, height, lift);
        Vector3 parentScale = art.parent.lossyScale;
        art.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, 1f);
        heldSorting.sortingLayerID = layer;
        heldSorting.sortingOrder = order;
    }

    private void OnDisable()
    {
        model.CancelSelection();
        if (carryAnimator != null) carryAnimator.SetCarryPose(this, false);
        if (carriedPieceLabel != null) carriedPieceLabel.gameObject.SetActive(false);
        heldPiece = null;
    }

    private void ResolveCarryAnimator()
    {
        GameObject actor = GameObject.FindGameObjectWithTag("Player");
        if (actor != null && actor.TryGetComponent(out carryAnimator))
            carryAnimator.SetCarryPose(this, heldPiece != null);
    }

    public void Use(ReactionStructureWorldControl2D control)
    {
        SyncPair();
        if (controller != null &&
            (controller.CurrentRecipe != null || controller.IsSolved))
        {
            status = "The sample is on the output shelf. Present it or reset.";
            Refresh();
            return;
        }
        if (model.Pieces.Count == 0)
        {
            status = "Dock a whole acid or alcohol to reveal its groups.";
            Refresh();
            return;
        }
        if (control == null) return;
        switch (control.Kind)
        {
            case ReactionStructureControlKind.Piece:
                int pieceIndex = model.IndexOfRole((ReactionStructurePieceRole)control.Index);
                if (pieceIndex < 0)
                    status = "Dock that molecule to reveal this group.";
                else if (!model.SelectPiece(pieceIndex))
                    status = "That group is already attached. Use its bond point to remove it.";
                else
                    status = model.SelectedPieceIndex < 0
                        ? "Group returned to its tray."
                        : "Holding " + model.Pieces[pieceIndex].Label +
                          ". Attach it to a bond point in the center.";
                break;
            case ReactionStructureControlKind.Socket:
                ReactionStructureSocket socket = (ReactionStructureSocket)control.Index;
                if (model.IsFixedSocket(socket))
                {
                    status = "This guide group is already fixed in place.";
                    break;
                }
                int previous = model.GetPieceAt(socket);
                bool carrying = model.SelectedPieceIndex >= 0;
                if (!model.UseSocket(socket))
                {
                    status = previous >= 0 ? "This socket is occupied. Return its group first."
                        : "Pick a group from the tray first.";
                    break;
                }

                status = carrying
                    ? model.WrongPlacementHint(socket) ?? "Group attached. Continue building the model."
                    : "Group returned to the tray.";
                break;
        }
        Refresh();
    }

    public bool CanRun(out string feedback)
    {
        SyncPair();
        bool ready = model.CanRun(out feedback);
        if (!ready)
        {
            status = feedback;
            Refresh();
        }
        return ready;
    }

    public void ResetBench()
    {
        model.Clear();
        status = "Dock a whole acid or alcohol to reveal its groups.";
        Refresh();
    }

    public void MarkProduced()
    {
        status = "The assembled model made an ester and water. Take the sample to B.";
        Refresh();
    }

    public void Report(string feedback)
    {
        status = feedback ?? string.Empty;
        Refresh();
    }

    private void SyncPair()
    {
        if (zone == null) return;
        string acid = zone.TryGetSingleAcceptedDockComponent("acid",
            out string acidId) ? acidId : string.Empty;
        string alcohol = zone.TryGetSingleAcceptedDockComponent("alcohol",
            out string alcoholId) ? alcoholId : string.Empty;
        if (model.AcidId == acid && model.AlcoholId == alcohol) return;
        bool acidChanged = model.AcidId != acid;
        bool alcoholChanged = model.AlcoholId != alcohol;
        bool acidAccepted = model.SetAcid(acid);
        bool alcoholAccepted = model.SetAlcohol(alcohol);
        if (!acidAccepted || !alcoholAccepted)
            status = "This docked molecule has no structure model.";
        else if (acid.Length > 0 && alcohol.Length > 0)
            status = acidChanged || alcoholChanged
                ? guidanceLevel == 1
                    ? "Water formed automatically. Attach the remaining groups to the ester."
                    : "Both trays are ready. Attach their groups to the molecule and water."
                : status;
        else if (acid.Length > 0 || alcohol.Length > 0)
            status = "This molecule's parts are ready. Dock the other reactant when ready.";
        else
            status = "Dock a whole acid or alcohol to reveal its groups.";
        Refresh();
    }

    private void Refresh()
    {
        if (statusLabel != null) statusLabel.text = status;
        if (runStatusLabel != null) runStatusLabel.text = status;
        AddChainControls(ReactionStructurePieceRole.AcidTail, ReactionStructureSocket.ProductAcidTail,
            ReactionStructurePieceRole.AcidSide, ReactionStructureSocket.ProductAcidSide, new Vector3(0f, -2.4f));
        AddChainControls(ReactionStructurePieceRole.AlcoholTail, ReactionStructureSocket.ProductAlcoholTail,
            ReactionStructurePieceRole.AlcoholSide, ReactionStructureSocket.ProductAlcoholSide, new Vector3(0f, -2.4f));
        AddChainControls(ReactionStructurePieceRole.AlcoholEnd, ReactionStructureSocket.ProductAlcoholEnd,
            ReactionStructurePieceRole.AlcoholSide, ReactionStructureSocket.ProductAlcoholSide, new Vector3(-3f, -2.4f));
        ReactionStructureDiagramLayout layout = diagram != null
            ? diagram.Refresh(model, guidanceLevel, definition?.TargetRecipe)
            : new ReactionStructureDiagramLayout(model);
        RefreshHeldPiece();
        if (acidWholeLabel != null)
            acidWholeLabel.text = WholeLabel(model.AcidId);
        if (alcoholWholeLabel != null)
            alcoholWholeLabel.text = WholeLabel(model.AlcoholId);
        if (pieceControls != null)
        {
            for (int index = 0; index < pieceControls.Length; index++)
            {
                ReactionStructureWorldControl2D control = pieceControls[index];
                if (control == null) continue;
                int pieceIndex = model.IndexOfRole((ReactionStructurePieceRole)control.Index);
                bool revealed = pieceIndex >= 0;
                control.gameObject.SetActive(revealed);
                if (!revealed) continue;

                ReactionStructurePiece piece = model.Pieces[pieceIndex];
                bool used = model.IsPlaced(pieceIndex);
                control.ShowPiece(ReactionStructureDiagram2D.TrayCaption(piece),
                    diagram?.TrayFace(piece, used), ReactionStructureDiagram2D.TrayInk(piece, used),
                    !used, model.SelectedPieceIndex == pieceIndex);
                diagram?.DrawTrayRing(piece, control.transform.position,
                    ReactionStructureWorldControl2D.TrayTileHeight, used);
            }
        }
        if (socketControls != null)
        {
            foreach (ReactionStructureWorldControl2D control in socketControls)
            {
                if (control == null) continue;
                ReactionStructureSocket socket =
                    (ReactionStructureSocket)control.Index;
                bool revealed = model.IsSocketRevealed(socket);
                control.gameObject.SetActive(revealed ||
                    (socket <= ReactionStructureSocket.WaterH && socket != ReactionStructureSocket.ProductPhenolicOH));
                bool available = revealed && !model.IsFixedSocket(socket);
                const float height = ReactionStructureDiagramLayout.ProductHeight;
                Vector3 center = diagram != null ? diagram.transform.TransformPoint(layout.CenterAt(socket))
                    : control.transform.position;
                control.ShowSocket(center, height, available, diagram?.SocketFace(socket));
            }
        }
    }

    private void RefreshHeldPiece()
    {
        if (carriedPieceLabel == null) return;
        int selected = model.SelectedPieceIndex;
        ReactionStructurePiece next = selected >= 0 ? model.Pieces[selected] : null;
        carriedPieceLabel.enabled = false;
        if (next == heldPiece) return;

        heldPiece = next;
        carriedPieceLabel.gameObject.SetActive(next != null);
        if (next != null)
        {
            if (!carriedPieceLabel.TryGetComponent(out heldSorting))
                heldSorting = carriedPieceLabel.gameObject.AddComponent<SortingGroup>();
            var source = pieceControls == null ? null : Array.Find(pieceControls,
                control => control != null && control.Index == (int)next.Role);
            liftOrigin = source != null ? source.transform.position : transform.position;
            carriedPieceLabel.transform.SetPositionAndRotation(liftOrigin, Quaternion.identity);
            liftElapsed = 0f;
            diagram?.DrawCarriedPiece(carriedPieceLabel.transform, next);
        }
        if (!Application.isPlaying) return;
        if (carryAnimator == null && next != null) ResolveCarryAnimator();
        else if (carryAnimator != null) carryAnimator.SetCarryPose(this, next != null);
    }

    private void AddChainControls(ReactionStructurePieceRole role, ReactionStructureSocket socket,
        ReactionStructurePieceRole trayTemplate, ReactionStructureSocket socketTemplate, Vector3 trayOffset)
    {
        if (!model.IsSocketRevealed(socket)) return;
        AddControl(ref pieceControls, (int)role, (int)trayTemplate, "LooseGroup_" + role, trayOffset);
        AddControl(ref socketControls, (int)socket, (int)socketTemplate, "Socket_" + socket, Vector3.zero);
    }

    private static void AddControl(ref ReactionStructureWorldControl2D[] controls, int index,
        int templateIndex, string objectName, Vector3 offset)
    {
        if (controls == null || Array.Exists(controls, control => control != null && control.Index == index))
            return;
        var template = Array.Find(controls, control => control != null && control.Index == templateIndex);
        if (template == null) return;
        var copy = template.CopyFor(index, objectName, offset);
        Array.Resize(ref controls, controls.Length + 1);
        controls[^1] = copy;
    }

    private string WholeLabel(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return "WHOLE MOLECULE\nAWAITING CART";
        ReactionComponentDefinition component = definition?.FindComponent(id);
        return (component != null
            ? component.displayName + "\n" + StructureFormula(id) : id) +
            "\nPARTS AVAILABLE";
    }

    private static string StructureFormula(string id)
    {
        switch (id)
        {
            case "ethanoic_acid": return "CH3–C(=O)–OH";
            case "propanoic_acid": return "CH3CH2–C(=O)–OH";
            case "benzoic_acid": return "C6H5–C(=O)–OH";
            case "salicylic_acid": return "o-HO–C6H4–C(=O)–OH";
            case "methanol": return "H–O–CH3";
            case "ethanol": return "H–O–CH2CH3";
            case "propan_1_ol": return "H–O–CH2CH2CH3";
            case "benzyl_alcohol": return "H–O–CH2C6H5";
            default: return id;
        }
    }

    private string SocketLabel(ReactionStructureSocket socket)
    {
        if (guidanceLevel >= 3)
        {
            switch (socket)
            {
                case ReactionStructureSocket.ProductAcidSide: return "PRODUCT 1";
                case ReactionStructureSocket.ProductCarbonyl: return "PRODUCT 2";
                case ReactionStructureSocket.ProductOxygen: return "PRODUCT 3";
                case ReactionStructureSocket.ProductAlcoholSide: return "PRODUCT 4";
                case ReactionStructureSocket.ProductPhenolicOH: return "RING SITE";
                case ReactionStructureSocket.WaterOH: return "WATER A";
                default: return "WATER B";
            }
        }
        if (guidanceLevel == 2)
        {
            switch (socket)
            {
                case ReactionStructureSocket.ProductAcidSide: return "PRODUCT R";
                case ReactionStructureSocket.ProductCarbonyl: return "PRODUCT C=O";
                case ReactionStructureSocket.ProductOxygen: return "PRODUCT O";
                case ReactionStructureSocket.ProductAlcoholSide: return "PRODUCT R'";
                case ReactionStructureSocket.WaterOH: return "WATER OH";
                default: return "WATER H";
            }
        }
        switch (socket)
        {
            case ReactionStructureSocket.ProductAcidSide: return "ESTER: ACID SIDE";
            case ReactionStructureSocket.ProductCarbonyl: return "ESTER: C(=O)";
            case ReactionStructureSocket.ProductOxygen: return "ESTER: O";
            case ReactionStructureSocket.ProductAlcoholSide: return "ESTER: ALCOHOL SIDE";
            case ReactionStructureSocket.ProductPhenolicOH: return "RING: PHENOL OH";
            case ReactionStructureSocket.WaterOH: return "WATER: ACID OH";
            default: return "WATER: ALCOHOL H";
        }
    }
}
