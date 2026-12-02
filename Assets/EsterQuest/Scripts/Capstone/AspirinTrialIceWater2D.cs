using TMPro;
using UnityEngine;

// A single versioned ice-water container is taken from the source and placed
// at the Station 4 quench. The trial state still owns the chemistry result.
[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialIceWater2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialIceWater2D source;
    [SerializeField] private bool isSource;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private TMP_Text status;

    private int carriedRunVersion = -1;
    private GameObject carriedVisual;

    public bool IsSource => isSource;
    public bool HasCurrentContainer => isSource && owner != null &&
        carriedRunVersion == owner.State.RunVersion &&
        ReferenceEquals(owner.State.FedReaction, owner.State.CurrentReaction) &&
        !owner.IsWaterAdded;
    public override string PromptText => isSource
        ? "E: take ice water for the current reaction vial"
        : "E: place ice water at the quench receiver";

    public void Configure(AspirinTrialController2D controller, bool sourceRole,
        AspirinTrialIceWater2D sourceStation, SpriteRenderer visual,
        TMP_Text label)
    {
        owner = controller;
        isSource = sourceRole;
        source = sourceRole ? this : sourceStation;
        art = visual;
        status = label;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (isSource)
        {
            if (!ReferenceEquals(owner.State.FedReaction,
                    owner.State.CurrentReaction) || owner.State.CurrentReaction == null)
            {
                ui?.ShowMessage("Wait for the current vial at the isolation feed.");
                return;
            }
            if (owner.IsWaterAdded)
            {
                ui?.ShowMessage("Ice water has already been placed for this vial.");
                return;
            }
            carriedRunVersion = owner.State.RunVersion;
            ShowCarriedVisual();
            owner.Notice("Take this ice water to the quench receiver beside the incoming vial.");
        }
        else
        {
            if (source == null || !source.HasCurrentContainer)
            {
                ui?.ShowMessage("Take ice water from the source first.");
                return;
            }
            if (owner.AddWater()) source.ClearContainer();
            else ui?.ShowMessage(owner.LastNotice);
        }
        Refresh();
        source?.Refresh();
    }

    private void Update()
    {
        if (isSource && carriedRunVersion >= 0 && !HasCurrentContainer)
            ClearContainer();
        Refresh();
    }

    private void ShowCarriedVisual()
    {
        if (carriedVisual != null || art == null || art.sprite == null) return;
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;
        carriedVisual = new GameObject("HeldIceWaterContainer");
        carriedVisual.transform.SetParent(player.transform, false);
        carriedVisual.transform.localPosition = new Vector3(0.65f, 0.85f, 0f);
        SpriteRenderer held = carriedVisual.AddComponent<SpriteRenderer>();
        held.sprite = art.sprite;
        held.color = new Color(0.34f, 0.77f, 0.96f);
        held.sortingOrder = 14;
        carriedVisual.transform.localScale = new Vector3(0.42f, 0.57f, 1f);
    }

    private void ClearContainer()
    {
        carriedRunVersion = -1;
        if (carriedVisual == null) return;
        if (Application.isPlaying) Destroy(carriedVisual);
        else DestroyImmediate(carriedVisual);
        carriedVisual = null;
    }

    private void OnDisable()
    {
        if (isSource) ClearContainer();
    }

    private void Refresh()
    {
        if (status == null || owner == null) return;
        string next = isSource
            ? "ICE WATER\n" + (HasCurrentContainer ? "IN HAND" : "E TAKE")
            : "QUENCH RECEIVER\n" + (owner.IsWaterAdded ? "WATER ADDED" :
                source != null && source.HasCurrentContainer ? "E PLACE" :
                "NEEDS ICE WATER");
        if (status.text != next) status.text = next;
    }
}
