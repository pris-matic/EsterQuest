using TMPro;
using UnityEngine;

// One sealed jar belongs to exactly one bench run. Its label deliberately
// withholds the chemical verdict until D checks it.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class PurificationResultSample2D : InteractableObject
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private SpriteRenderer jarVisual;
    [SerializeField] private TMP_Text jarLabel;
    private PurificationAnimationArt animationArt;
    private Material jarMaterial;
    private Transform vial;
    private Renderer[] vialLayers;
    private PurificationResultSample illustratedSample;
    private PlayerController carrier;
    private PlayerSpriteAnimator2D carryingPose;
    private SpriteRenderer playerArt;
    private float liftElapsed;
    private GameObject incomingTray;
    private Vector3 shelfPosition = new Vector3(0f, -0.65f);
    private Transform stagedVial;
    public PurificationResultSample SelectedSample { get; private set; }

    public void Configure(PurificationBenchController2D owner, SpriteRenderer visual, TMP_Text label)
    {
        bench = owner;
        jarVisual = visual;
        jarLabel = label;
        promptText = "E: take result jar to Senior Chemist D";
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    private void Update() { Refresh(); }

    internal void UseArtwork(PurificationAnimationArt art, Material material, Vector3? pickupPosition = null)
    {
        animationArt = art;
        jarMaterial = material;
        if (pickupPosition is Vector3 position)
        {
            shelfPosition = position;
            GetComponent<BoxCollider2D>().offset = position;
        }
        Refresh();
    }

    internal void StageTransferredVial(Transform arrived)
    {
        ClearStagedVial();
        stagedVial = arrived;
        arrived.SetParent(transform, true);
        arrived.localPosition = shelfPosition;
    }

    private void ClearStagedVial()
    {
        if (stagedVial == null) return;
        stagedVial.gameObject.SetActive(false);
        Destroy(stagedVial.gameObject);
        stagedVial = null;
    }

    internal void ShowIncomingTray(GameObject tray)
    {
        ClearIncomingTray();
        incomingTray = tray;
    }

    private void ClearIncomingTray()
    {
        if (incomingTray == null) return;
        incomingTray.SetActive(false);
        Destroy(incomingTray);
        incomingTray = null;
    }

    private void Refresh()
    {
        if (bench == null) return;
        bool ready = bench.CurrentSample != null && bench.CurrentSample.IsCurrent &&
            (bench.RunState == PurificationBenchRunState.AwaitingInspection ||
             bench.RunState == PurificationBenchRunState.AwaitingPresentation);
        if (jarVisual != null) jarVisual.enabled = ready && animationArt == null;
        if (animationArt != null && ready && illustratedSample != bench.CurrentSample)
            DrawResult(bench.CurrentSample);
        else if (!ready && bench.RunState != PurificationBenchRunState.StepPlayback)
            ClearStagedVial();
        if (ready || bench.RunState != PurificationBenchRunState.StepPlayback)
            ClearIncomingTray();
        if (vial != null) vial.gameObject.SetActive(ready);
        if (jarLabel != null) jarLabel.text = ready ? "RESULT JAR\nE: TAKE TO D" : "RESULT SHELF";
        var reach = GetComponent<BoxCollider2D>();
        if (reach != null) reach.enabled = ready;
        if (SelectedSample != null && !SelectedSample.IsCurrent)
        {
            if (PuzzleSelectionManager.Instance?.SelectedObject == this)
                PuzzleSelectionManager.Instance.ClearSelection();
            SelectedSample = null;
        }
    }

    private void DrawResult(PurificationResultSample sample)
    {
        if (vial != null)
        {
            vial.gameObject.SetActive(false);
            Destroy(vial.gameObject);
        }
        illustratedSample = sample;
        if (stagedVial != null)
        {
            vial = stagedVial;
            stagedVial = null;
            vialLayers = vial.GetComponentsInChildren<Renderer>();
            return;
        }
        PurificationPhase? contents = ContentsOf(sample);
        WorkupWashChoice wash = bench.WorkupChoices?.Wash ?? WorkupWashChoice.None;
        vial = PurificationStationPlayback.DrawVial(transform, animationArt, jarMaterial,
            shelfPosition, 1.18f,
            contents.HasValue ? PurificationStationPlayback.Tint(contents.Value, wash) : null,
            contents == PurificationPhase.RetainedSolid, 7,
            slurry: contents == PurificationPhase.CrystalSlurry);
        vialLayers = vial.GetComponentsInChildren<Renderer>();
    }

    private static PurificationPhase? ContentsOf(PurificationResultSample sample)
    {
        PurificationPhase? contents = null;
        foreach (var stream in sample.Result.Streams)
        {
            if (stream.Components == PurificationComponent.None ||
                stream.Destination != PurificationPortId.WorkupProductIn &&
                stream.Destination != PurificationPortId.AspirinProductIn &&
                stream.Destination != PurificationPortId.DirectReceiverIn)
                continue;
            if (contents.HasValue && contents != stream.Phase) return PurificationPhase.CrystalSlurry;
            contents = stream.Phase;
        }
        return contents;
    }

    private void LateUpdate()
    {
        bool selected = vial != null && vial.gameObject.activeSelf &&
            SelectedSample?.IsCurrent == true && PuzzleSelectionManager.Instance?.SelectedObject == this;
        if (!selected)
        {
            ReleaseCarryPose();
            return;
        }
        if (carrier == null)
        {
            carrier = FindAnyObjectByType<PlayerController>();
            playerArt = carrier != null ? carrier.transform.Find("PlayerVisual")?.GetComponent<SpriteRenderer>() : null;
            carryingPose = carrier != null ? carrier.GetComponent<PlayerSpriteAnimator2D>() : null;
            carryingPose?.SetCarryPose(this, true);
            liftElapsed = 0f;
        }
        if (carrier == null || playerArt == null) return;
        liftElapsed = Mathf.Min(0.28f, liftElapsed + Time.deltaTime);
        float blend = Mathf.SmoothStep(0f, 1f, liftElapsed / 0.28f);
        Vector2 facing = carrier.FacingDirection;
        float sideOffset = Mathf.Abs(facing.x) > Mathf.Abs(facing.y) ? -facing.x * 0.20f : 0f;
        Vector3 hands = new Vector3(playerArt.bounds.center.x + sideOffset,
            playerArt.bounds.max.y - playerArt.bounds.size.y * 0.20f);
        vial.position = Vector3.Lerp(transform.TransformPoint(shelfPosition), hands, blend);
        vial.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, blend);
        for (int i = 0; i < vialLayers.Length; i++)
        {
            vialLayers[i].sortingLayerID = playerArt.sortingLayerID;
            vialLayers[i].sortingOrder = playerArt.sortingOrder + 1 + i;
        }
    }

    private void ReleaseCarryPose()
    {
        if (carrier == null) return;
        carryingPose?.SetCarryPose(this, false);
        carrier = null;
        if (vial == null) return;
        vial.localPosition = shelfPosition;
        vial.localScale = Vector3.one;
        for (int i = 0; i < vialLayers.Length; i++)
        {
            vialLayers[i].sortingLayerID = 0;
            vialLayers[i].sortingOrder = 7 + i;
        }
    }

    private void OnDisable()
    {
        ReleaseCarryPose();
        ClearIncomingTray();
        ClearStagedVial();
    }

    public override void Interact(InteractionUI interactionUI)
    {
        if (bench == null || !bench.TryPickUp(out PurificationResultSample sample)) return;
        SelectedSample = sample;
        PuzzleSelectionManager.Instance?.SelectObject(this);
        interactionUI?.ShowMessage("Take this sealed result jar to Senior Chemist D's checking table.");
    }
}
