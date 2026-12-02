using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ReactionCombinationZone : MonoBehaviour
{
    [SerializeField] private ReactionTransformationDefinition transformation;
    [SerializeField] private ReactionPuzzleDefinition puzzleDefinition;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private bool useStructureAssembly;

    private readonly HashSet<ReactionPushToken> present =
        new HashSet<ReactionPushToken>();
    private readonly Dictionary<string, HashSet<ReactionPushToken>> occupants =
        new Dictionary<string, HashSet<ReactionPushToken>>(StringComparer.Ordinal);
    private readonly List<string> componentIds = new List<string>();
    private readonly List<string> products = new List<string>();

    public bool IsReactionReady { get; private set; }
    public bool IsTransformed { get; private set; }
    public bool HasWrongRole { get; private set; }
    public bool HasCompleteDockPair { get; private set; }
    public ReactionTransformationDefinition SelectedRecipe { get; private set; }
    public string ContactHint { get; private set; } = string.Empty;
    public IReadOnlyList<string> PresentComponentIds => componentIds;
    public IReadOnlyList<string> ProductComponentIds => products;
    public event Action ReactionReadyChanged;

    public bool TryGetSingleAcceptedDockComponent(string slotId,
        out string componentId)
    {
        componentId = string.Empty;
        ReactionSlotDefinition slot = puzzleDefinition?.FindSlot(slotId);
        if (slot == null || !occupants.TryGetValue(slotId,
                out HashSet<ReactionPushToken> dock) || dock.Count != 1)
            return false;

        foreach (ReactionPushToken token in dock)
        {
            if (token == null || !slot.Accepts(token.ComponentId)) return false;
            componentId = token.ComponentId;
            return true;
        }
        return false;
    }

    public void Configure(
        ReactionTransformationDefinition model,
        TMP_Text label = null,
        ReactionPuzzleDefinition puzzle = null)
    {
        transformation = model;
        statusLabel = label;
        puzzleDefinition = puzzle;
        ResetZone();
    }

    public void Configure(ReactionPuzzleDefinition puzzle, TMP_Text label = null)
    {
        Configure(puzzle?.TargetRecipe, label, puzzle);
    }

    public void SetStructureAssemblyMode(bool enabled)
    {
        useStructureAssembly = enabled;
        UpdateLabel();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ReactionPushToken token = other.GetComponentInParent<ReactionPushToken>();
        if (token != null) RegisterToken(token);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        ReactionPushToken token = other.GetComponentInParent<ReactionPushToken>();
        if (token != null) RemoveToken(token);
    }

    // The large model mat bounds movement. Only its smaller role docks
    // participate in readiness; touching anywhere else does nothing.
    public void RegisterToken(ReactionPushToken token)
    {
        if (token != null) present.Add(token);
    }

    public void RemoveToken(ReactionPushToken token)
    {
        // The center mat does not own occupancy of either side dock.
        if (token != null) present.Remove(token);
    }

    public void SetDockOccupant(string slotId, ReactionPushToken token,
        bool occupied)
    {
        if (string.IsNullOrWhiteSpace(slotId) || token == null || IsTransformed)
            return;
        if (puzzleDefinition != null &&
            puzzleDefinition.FindSlot(slotId) == null)
            return;

        if (!occupants.TryGetValue(slotId, out HashSet<ReactionPushToken> dock))
        {
            if (!occupied) return;
            dock = new HashSet<ReactionPushToken>();
            occupants.Add(slotId, dock);
        }

        if (occupied ? dock.Add(token) : dock.Remove(token))
            RefreshState();
    }

    public bool Activate()
    {
        if (!IsReactionReady || IsTransformed ||
            SelectedRecipe?.productComponentIds == null)
            return false;

        products.Clear();
        products.AddRange(SelectedRecipe.productComponentIds);
        IsTransformed = true;
        foreach (HashSet<ReactionPushToken> dock in occupants.Values)
            foreach (ReactionPushToken token in dock)
                token?.SetLocked(true);
        UpdateLabel();
        return true;
    }

    public void RestoreSolvedState(ReactionTransformationDefinition recipe = null)
    {
        recipe = recipe ?? puzzleDefinition?.TargetRecipe ?? transformation;
        if (recipe?.productComponentIds == null) return;
        present.Clear();
        occupants.Clear();
        componentIds.Clear();
        products.Clear();
        products.AddRange(recipe.productComponentIds);
        SelectedRecipe = recipe;
        IsReactionReady = false;
        HasWrongRole = false;
        HasCompleteDockPair = false;
        IsTransformed = true;
        ContactHint = string.Empty;
        UpdateLabel();
    }

    public void ResetZone()
    {
        foreach (ReactionInputDock2D dock in
            GetComponentsInChildren<ReactionInputDock2D>(true))
            dock.ResetTracking();
        foreach (HashSet<ReactionPushToken> dock in occupants.Values)
            foreach (ReactionPushToken token in dock)
                token?.SetLocked(false);
        present.Clear();
        occupants.Clear();
        componentIds.Clear();
        products.Clear();
        IsTransformed = false;
        IsReactionReady = false;
        HasWrongRole = false;
        HasCompleteDockPair = false;
        SelectedRecipe = null;
        ContactHint = string.Empty;
        UpdateLabel();
        ReactionReadyChanged?.Invoke();
    }

    private void RefreshState()
    {
        if (IsTransformed) return;
        bool wasReady = IsReactionReady;
        componentIds.Clear();
        HasWrongRole = false;
        HasCompleteDockPair = false;

        ReactionSlotDefinition[] slots = puzzleDefinition?.slots;
        if (slots != null && slots.Length == 2)
        {
            ReactionPushToken[] pair = new ReactionPushToken[2];
            bool exactlyOneEach = true;
            for (int index = 0; index < 2; index++)
            {
                ReactionSlotDefinition slot = slots[index];
                if (slot == null ||
                    !occupants.TryGetValue(slot.slotId, out HashSet<ReactionPushToken> dock))
                {
                    exactlyOneEach = false;
                    continue;
                }
                if (dock.Count != 1) exactlyOneEach = false;
                foreach (ReactionPushToken token in dock)
                {
                    if (token == null) continue;
                    componentIds.Add(token.ComponentId);
                    if (!slot.Accepts(token.ComponentId)) HasWrongRole = true;
                    if (dock.Count == 1) pair[index] = token;
                }
            }
            HasCompleteDockPair = exactlyOneEach && pair[0] != null &&
                pair[1] != null && pair[0] != pair[1];
        }
        else
        {
            foreach (HashSet<ReactionPushToken> dock in occupants.Values)
                foreach (ReactionPushToken token in dock)
                    if (token != null) componentIds.Add(token.ComponentId);
        }

        SelectedRecipe = HasCompleteDockPair && !HasWrongRole
            ? FindDockedRecipe() : null;
        IsReactionReady = SelectedRecipe != null;
        ContactHint = HasWrongRole
            ? "One acid model goes on the acid side; one alcohol model goes on the alcohol side."
            : string.Empty;
        if (wasReady != IsReactionReady) ReactionReadyChanged?.Invoke();
        UpdateLabel();
    }

    private ReactionTransformationDefinition FindDockedRecipe()
    {
        if (componentIds.Count != 2) return null;
        if (puzzleDefinition != null)
        {
            puzzleDefinition.TryFindRecipe(componentIds[0], componentIds[1],
                out ReactionTransformationDefinition recipe);
            return recipe;
        }
        string[] required = transformation?.reactantComponentIds;
        if (required == null || required.Length != 2) return null;
        return (required[0] == componentIds[0] && required[1] == componentIds[1]) ||
            (required[0] == componentIds[1] && required[1] == componentIds[0])
            ? transformation : null;
    }

    private void UpdateLabel()
    {
        if (statusLabel == null) return;
        statusLabel.text = IsTransformed
            ? "Products shown (simplified model)"
            : IsReactionReady
                ? useStructureAssembly
                    ? "Both whole reactants docked — use their parts at the center bench"
                    : "Both sides ready - use the heater to make ester and water"
                : HasWrongRole
                    ? ContactHint
                    : "Center one acid and one alcohol on their docks";
    }
}
