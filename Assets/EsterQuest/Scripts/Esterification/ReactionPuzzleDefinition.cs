using System;
using System.Collections.Generic;
using UnityEngine;

public enum ReactionPuzzleMode
{
    SlotClassification,
    PushToCombine
}

[Serializable]
public sealed class ReactionTransformationDefinition
{
    public string[] reactantComponentIds;
    public string[] productComponentIds;
    [TextArea] public string representationNote;
    public string acidDerivedFragment;
    public string alcoholDerivedFragment;
    [TextArea] public string retainedGroupNote;
    public bool isTarget;
    [TextArea] public string scentDescription;
    public string journalEntryId;
}

[CreateAssetMenu(menuName = "EsterQuest/Esterification/Reaction Puzzle")]
public sealed class ReactionPuzzleDefinition : ScriptableObject
{
    public string levelId;
    public ReactionPuzzleMode mode;
    [TextArea] public string objective;
    [TextArea] public string completionObjective;
    [TextArea] public string successMessage;
    public ReactionComponentDefinition[] components;
    public ReactionSlotDefinition[] slots;
    public ReactionTransformationDefinition[] transformations;
    public ReactionFeedbackRule[] feedbackRules;

    public ReactionTransformationDefinition TargetRecipe =>
        Array.Find(transformations ?? Array.Empty<ReactionTransformationDefinition>(),
            recipe => recipe != null && recipe.isTarget);

    public bool TryFindRecipe(string firstId, string secondId,
        out ReactionTransformationDefinition recipe)
    {
        recipe = null;
        if (string.IsNullOrWhiteSpace(firstId) ||
            string.IsNullOrWhiteSpace(secondId) || transformations == null)
            return false;
        foreach (ReactionTransformationDefinition candidate in transformations)
        {
            string[] inputs = candidate?.reactantComponentIds;
            if (inputs == null || inputs.Length != 2) continue;
            if ((inputs[0] == firstId && inputs[1] == secondId) ||
                (inputs[0] == secondId && inputs[1] == firstId))
            {
                recipe = candidate;
                return true;
            }
        }
        return false;
    }

    public bool TryValidate(out string error)
    {
        if (string.IsNullOrWhiteSpace(levelId))
        {
            error = "Level ID is blank.";
            return false;
        }

        if (!Enum.IsDefined(typeof(ReactionPuzzleMode), mode))
        {
            error = $"Unknown puzzle mode {mode}.";
            return false;
        }

        if (components == null || components.Length == 0)
        {
            error = "At least one component is required.";
            return false;
        }

        var componentIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (ReactionComponentDefinition component in components)
        {
            string id = Clean(component?.componentId);
            if (id == null)
            {
                error = "A component ID is blank.";
                return false;
            }

            if (!componentIds.Add(id))
            {
                error = $"Duplicate component ID '{id}'.";
                return false;
            }
        }

        if (slots == null || slots.Length == 0)
        {
            error = "At least one slot is required.";
            return false;
        }

        var slotIds = new HashSet<string>(StringComparer.Ordinal);
        int reactantSlots = 0;
        foreach (ReactionSlotDefinition slot in slots)
        {
            string id = Clean(slot?.slotId);
            if (id == null)
            {
                error = "A slot ID is blank.";
                return false;
            }

            if (!slotIds.Add(id))
            {
                error = $"Duplicate slot ID '{id}'.";
                return false;
            }

            if (!Enum.IsDefined(typeof(ReactionSlotRole), slot.role))
            {
                error = $"Slot '{id}' has an unknown role.";
                return false;
            }
            switch (slot.role)
            {
                case ReactionSlotRole.Reactant: reactantSlots++; break;
                case ReactionSlotRole.EsterPrediction:
                case ReactionSlotRole.CoProductPrediction:
                    error = "Reaction slots are for reactant inputs only; products are revealed by Run.";
                    return false;
            }

            if (slot.acceptedComponentIds == null ||
                slot.acceptedComponentIds.Length == 0)
            {
                error = $"Slot '{id}' has no accepted component IDs.";
                return false;
            }

            var accepted = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in slot.acceptedComponentIds)
            {
                string componentId = Clean(raw);
                if (componentId == null ||
                    !componentIds.Contains(componentId))
                {
                    error = $"Slot '{id}' references unknown component " +
                        $"'{raw}'.";
                    return false;
                }

                if (!accepted.Add(componentId))
                {
                    error = $"Slot '{id}' repeats component " +
                        $"'{componentId}'.";
                    return false;
                }
            }
        }

        if (reactantSlots != 2 || slots.Length != 2)
        {
            error = "A reaction needs exactly two reactant slots.";
            return false;
        }

        if (transformations == null || transformations.Length == 0)
        {
            error = "A reaction needs at least one transformation.";
            return false;
        }

        if (transformations != null)
        {
            int targets = 0;
            var pairIds = new HashSet<string>(StringComparer.Ordinal);
            var productJournals = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ReactionTransformationDefinition transformation in
                transformations)
            {
                if (transformation == null)
                {
                    error = "A transformation is missing.";
                    return false;
                }

                if (!ValidateTransformationSide(
                        transformation.reactantComponentIds,
                        "reactant", componentIds, out error) ||
                    !ValidateTransformationSide(
                        transformation.productComponentIds,
                        "product", componentIds, out error))
                {
                    return false;
                }

                if (transformation.reactantComponentIds.Length != 2 ||
                    transformation.productComponentIds.Length != 2)
                {
                    error = "Each recipe needs two reactants and two distinct products.";
                    return false;
                }
                if (transformation.isTarget) targets++;
                string first = transformation.reactantComponentIds[0];
                string second = transformation.reactantComponentIds[1];
                string pair = string.CompareOrdinal(first, second) < 0
                    ? first + "\0" + second : second + "\0" + first;
                if (!pairIds.Add(pair))
                {
                    error = "Duplicate unordered reactant pair.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(transformation.scentDescription))
                {
                    error = "A recipe needs a scent description.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(transformation.journalEntryId))
                {
                    error = "A recipe needs a journal entry ID.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(transformation.acidDerivedFragment))
                {
                    error = "A recipe needs an acid-derived fragment.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(transformation.alcoholDerivedFragment))
                {
                    error = "A recipe needs an alcohol-derived fragment.";
                    return false;
                }
                bool salicylicAcid = Array.Exists(
                    transformation.reactantComponentIds,
                    id => id == "salicylic_acid");
                if (salicylicAcid ==
                    string.IsNullOrWhiteSpace(transformation.retainedGroupNote))
                {
                    error = salicylicAcid
                        ? "A salicylate recipe needs a retained group note."
                        : "Only salicylate recipes may have a retained group note.";
                    return false;
                }
                string esterId = transformation.productComponentIds[0];
                if (productJournals.TryGetValue(esterId, out string previousId))
                {
                    if (previousId != transformation.journalEntryId)
                    {
                        error = "A product has conflicting journal mappings.";
                        return false;
                    }
                }
                else if (productJournals.ContainsValue(transformation.journalEntryId))
                {
                    error = "Different esters need distinct journal entries.";
                    return false;
                }
                else productJournals.Add(esterId, transformation.journalEntryId);

                if (mode == ReactionPuzzleMode.PushToCombine &&
                    string.IsNullOrWhiteSpace(
                        transformation.representationNote))
                {
                    error = "A push transformation needs a representation note.";
                    return false;
                }
            }
            if (targets != 1)
            {
                error = "Exactly one target recipe is required.";
                return false;
            }
        }

        var feedbackPairs = new HashSet<string>(StringComparer.Ordinal);
        if (feedbackRules != null)
        {
            foreach (ReactionFeedbackRule rule in feedbackRules)
            {
                string slotId = Clean(rule?.slotId);
                string componentId = Clean(rule?.componentId);
                if (slotId == null || !slotIds.Contains(slotId))
                {
                    error = $"Feedback references unknown slot '{rule?.slotId}'.";
                    return false;
                }

                if (componentId == null ||
                    !componentIds.Contains(componentId))
                {
                    error = "Feedback references unknown component " +
                        $"'{rule?.componentId}'.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(rule.mistakeKey))
                {
                    error = "Feedback mistake key is blank.";
                    return false;
                }

                if (!feedbackPairs.Add(slotId + "\0" + componentId))
                {
                    error = $"Duplicate feedback for {slotId}/{componentId}.";
                    return false;
                }
            }
        }

        error = string.Empty;
        return true;
    }

    public ReactionComponentDefinition FindComponent(string componentId)
    {
        string id = Clean(componentId);
        if (id == null || components == null)
        {
            return null;
        }

        foreach (ReactionComponentDefinition component in components)
        {
            if (string.Equals(Clean(component?.componentId), id,
                StringComparison.Ordinal))
            {
                return component;
            }
        }

        return null;
    }

    public ReactionSlotDefinition FindSlot(string slotId)
    {
        string id = Clean(slotId);
        if (id == null || slots == null)
        {
            return null;
        }

        foreach (ReactionSlotDefinition slot in slots)
        {
            if (string.Equals(Clean(slot?.slotId), id,
                StringComparison.Ordinal))
            {
                return slot;
            }
        }

        return null;
    }

    public ReactionFeedbackRule FindFeedback(
        string slotId, string componentId)
    {
        string slot = Clean(slotId);
        string component = Clean(componentId);
        if (slot == null || component == null || feedbackRules == null)
        {
            return null;
        }

        foreach (ReactionFeedbackRule rule in feedbackRules)
        {
            if (string.Equals(Clean(rule?.slotId), slot,
                    StringComparison.Ordinal) &&
                string.Equals(Clean(rule?.componentId), component,
                    StringComparison.Ordinal))
            {
                return rule;
            }
        }

        return null;
    }

    private static bool ValidateTransformationSide(
        string[] ids,
        string side,
        HashSet<string> known,
        out string error)
    {
        if (ids == null || ids.Length == 0)
        {
            error = $"Transformation {side} side is empty.";
            return false;
        }

        var encountered = new HashSet<string>(StringComparer.Ordinal);
        foreach (string raw in ids)
        {
            string id = Clean(raw);
            if (id != null && !string.Equals(raw, id, StringComparison.Ordinal))
            {
                error = $"Transformation {side} component IDs must be canonical.";
                return false;
            }

            if (id == null || !known.Contains(id))
            {
                error = $"Transformation has unknown {side} " +
                    $"component '{raw}'.";
                return false;
            }

            if (!encountered.Add(id))
            {
                error = $"Transformation has duplicate {side} " +
                    $"component '{id}'.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    private static string Clean(string id)
    {
        return string.IsNullOrWhiteSpace(id) ? null : id.Trim();
    }
}
