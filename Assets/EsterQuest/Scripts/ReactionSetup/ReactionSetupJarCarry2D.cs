using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// A bay owns its pending jar. The chemical state changes only at its vessel.
public sealed class ReactionSetupJarCarry2D : MonoBehaviour
{
    [SerializeField] private ReactionSetupController owner;
    [SerializeField] private Collider2D bayBounds;
    [SerializeField] private SpriteRenderer heldJarVisual;
    [SerializeField] private SpriteRenderer startingUsedJar;
    [SerializeField] private SpriteRenderer secondUsedJar;
    [SerializeField] private TMP_Text startingUsedLabel;
    [SerializeField] private TMP_Text secondUsedLabel;
    [SerializeField] private Sprite initialUsedJarArt;

    private PlayerSpriteAnimator2D playerAnimator;
    private Transform player;
    public ReactionSetupReagent HeldSource { get; private set; }

    public void Configure(ReactionSetupController controller, Collider2D bounds,
        SpriteRenderer heldVisual)
    {
        Unsubscribe();
        owner = controller;
        bayBounds = bounds;
        heldJarVisual = heldVisual;
        Subscribe();
        Refresh();
    }

    public void BindUsedStand(SpriteRenderer startingJar, TMP_Text startingLabel,
        SpriteRenderer secondJar, TMP_Text secondLabel)
    {
        startingUsedJar = startingJar;
        startingUsedLabel = startingLabel;
        secondUsedJar = secondJar;
        secondUsedLabel = secondLabel;
        Refresh();
    }

    private void OnEnable() { Subscribe(); Refresh(); }
    private void OnDisable() { Cancel(); Unsubscribe(); }
    private void OnDestroy() { Cancel(); Unsubscribe(); }

    private void Subscribe()
    {
        if (owner == null) return;
        owner.ConfigurationChanged -= Refresh;
        owner.ConfigurationChanged += Refresh;
        owner.AttemptReset -= OnAttemptReset;
        owner.AttemptReset += OnAttemptReset;
    }

    private void Unsubscribe()
    {
        if (owner == null) return;
        owner.ConfigurationChanged -= Refresh;
        owner.AttemptReset -= OnAttemptReset;
    }

    private void OnAttemptReset() { Cancel(); Refresh(); }

    private void Update()
    {
        if (HeldSource == null) return;
        ResolvePlayer();
        if (player != null) CancelIfOutside(player.position);
        if (HeldSource != null && Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame &&
            (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen) &&
            (InkDialogueController.Instance == null ||
             !InkDialogueController.Instance.IsDialogueActive))
            Cancel();
    }

    private void LateUpdate()
    {
        if (HeldSource == null || heldJarVisual == null) return;
        ResolvePlayer();
        if (player == null) return;
        Vector2 facing = player.GetComponent<PlayerController>()?.FacingDirection ??
            Vector2.down;
        Vector3 offset = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
            ? new Vector3(facing.x < 0f ? -0.45f : 0.45f, 0.45f)
            : new Vector3(0.35f, facing.y > 0f ? 0.72f : 0.38f);
        heldJarVisual.transform.parent.position = player.position + offset;
    }

    public bool TryPickUp(ReactionSetupReagent source, out string reason)
    {
        if (owner == null || source == null || source.Kind == ReactionSetupReagentKind.Catalyst ||
            !source.transform.IsChildOf(transform))
        { reason = "This jar is not a main reagent for this bench."; return false; }
        if (owner.Stage != ReactionSetupStage.AwaitSetup || owner.AwaitingOutcomeInspection)
        { reason = "Finish checking this batch before picking another reagent."; return false; }
        string occupied = source.Kind == ReactionSetupReagentKind.StartingMaterial
            ? owner.Configuration.startingMaterialId : owner.Configuration.secondReactantId;
        if (!string.IsNullOrEmpty(occupied) ||
            (source.Kind == ReactionSetupReagentKind.StartingMaterial && owner.StartingMaterialLocked))
        { reason = "That reagent is already in the vessel. Press RESET for a new batch."; return false; }
        string[] options = source.Kind == ReactionSetupReagentKind.StartingMaterial
            ? owner.Definition?.startingMaterialOptions : owner.Definition?.secondReactantOptions;
        if (options == null || Array.IndexOf(options, source.ReagentId) < 0)
        { reason = "This jar does not fit a reagent role at this bench."; return false; }
        if (HeldSource == source)
        { reason = "Carry this jar to the seated vessel, or press Q to return it."; return true; }
        HeldSource = source;
        JournalManager.Instance?.AddDiscovery("disc_room4_jar_selected");
        Refresh();
        reason = "Carrying " + source.DisplayName + ". Press E at the seated vessel to add it, or Q to return it.";
        return true;
    }

    public bool TryAddAtVessel(out string reason)
    {
        if (HeldSource == null)
        { reason = "Pick up a main-reagent jar from the shelf first."; return false; }
        if (owner == null)
        { reason = "The reaction vessel is unavailable."; return false; }
        if (!owner.TryAddMainReagent(HeldSource.ReagentId,
                HeldSource.Kind, out reason))
            return false;
        HeldSource = null;
        JournalManager.Instance?.AddDiscovery("disc_room4_jar_added");
        Refresh();
        return true;
    }

    public void Cancel()
    {
        HeldSource = null;
        Refresh();
    }

    public void CancelIfOutside(Vector2 position)
    {
        if (HeldSource != null && bayBounds != null &&
            !bayBounds.bounds.Contains(position))
            Cancel();
    }

    private void ResolvePlayer()
    {
        if (!Application.isPlaying) return;
        if (playerAnimator == null)
            playerAnimator = FindFirstObjectByType<PlayerSpriteAnimator2D>();
        if (player == null && playerAnimator != null)
            player = playerAnimator.transform;
    }

    private void Refresh()
    {
        if (owner != null)
        {
            Sprite startingJarArt = initialUsedJarArt;
            Sprite secondJarArt = null;
            foreach (ReactionSetupReagent source in
                GetComponentsInChildren<ReactionSetupReagent>(true))
            {
                if (source.Kind == ReactionSetupReagentKind.Catalyst) continue;
                string committed = source.Kind == ReactionSetupReagentKind.StartingMaterial
                    ? owner.Configuration.startingMaterialId : owner.Configuration.secondReactantId;
                bool used = committed == source.ReagentId;
                if (used)
                {
                    if (source.Kind == ReactionSetupReagentKind.StartingMaterial)
                        startingJarArt = source.TabletopArt ?? initialUsedJarArt;
                    else
                        secondJarArt = source.TabletopArt;
                }
                bool onShelf = source != HeldSource && !used;
                if (source.gameObject.activeSelf != onShelf)
                    source.gameObject.SetActive(onShelf);
            }
            SetUsedJar(startingUsedJar, startingUsedLabel,
                owner.Configuration.startingMaterialId, true, startingJarArt);
            SetUsedJar(secondUsedJar, secondUsedLabel,
                owner.Configuration.secondReactantId, false, secondJarArt);
        }
        if (heldJarVisual != null)
        {
            heldJarVisual.transform.parent.gameObject.SetActive(HeldSource != null);
            if (HeldSource != null)
            {
                Sprite art = HeldSource.TabletopArt;
                if (art != null) heldJarVisual.sprite = art;
                heldJarVisual.color = art != null ? Color.white : JarColor(HeldSource.ReagentId,
                    HeldSource.Kind == ReactionSetupReagentKind.StartingMaterial);
            }
        }
        ResolvePlayer();
        if (playerAnimator != null)
            playerAnimator.SetCarryPose(this, HeldSource != null);
    }

    private static void SetUsedJar(SpriteRenderer art, TMP_Text label,
        string id, bool acid, Sprite sprite)
    {
        bool hasJar = !string.IsNullOrEmpty(id);
        if (art != null)
        {
            art.transform.parent.gameObject.SetActive(hasJar);
            if (sprite != null) art.sprite = sprite;
            art.color = sprite != null ? Color.white : JarColor(id, acid);
        }
        if (label != null)
            label.text = hasJar ? id.Replace('_', ' ').ToUpperInvariant() : "EMPTY";
    }

    private static Color JarColor(string id, bool acid) => acid
        ? new Color(0.35f, 0.62f, 0.85f)
        : id == "methanol" || id == "ethanoic_acid"
            ? new Color(0.91f, 0.62f, 0.35f)
            : new Color(0.38f, 0.72f, 0.59f);
}
