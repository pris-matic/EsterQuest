using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ReactionPuzzleController : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private ReactionPuzzleDefinition definition;
    [SerializeField] private ReactionSlot[] physicalSlots;
    [SerializeField] private ReactionCombinationZone combinationZone;
    [SerializeField] private ReactionTransformationPresenter presenter;
    [SerializeField] private ReactionStructureBench2D structureBench;
    [SerializeField] private ReactionComponentToken[] selectableTokens;
    [SerializeField] private ReactionPushToken[] pushTokens;
    [SerializeField] private GameObject[] revealOnSolved;
    [SerializeField] private LevelProgressionManager progression;
    [SerializeField] private LabmateMistakeTracker mistakeTracker;
    [SerializeField] private JournalManager journalManager;

    private bool isSolved;
    private bool wrongRoleRecorded;
    public ReactionTransformationDefinition CurrentRecipe { get; private set; }
    public ProducedEsterSample ProducedSample => presenter != null ? presenter.Sample : null;

    public bool IsSolved => isSolved;
    public bool IsHeaterOn { get; private set; }
    public ReactionPuzzleDefinition Definition => definition;
    public ReactionStructureBench2D StructureBench => structureBench;
    public string LastPlacementFeedback { get; private set; } = string.Empty;
    public event Action Solved;
    public event Action<ReactionTransformationDefinition> ProductProduced;
    public event Action<bool> HeaterStateChanged;

    public void BindServices(
        LevelProgressionManager progress,
        LabmateMistakeTracker mistakes,
        JournalManager journal = null)
    {
        progression = progress;
        mistakeTracker = mistakes;
        journalManager = journal;
    }

    public void Configure(
        ReactionPuzzleDefinition puzzle,
        ReactionSlot[] slots,
        ReactionCombinationZone zone,
        ReactionTransformationPresenter transformationPresenter,
        ReactionComponentToken[] tokens,
        ReactionPushToken[] pushed,
        GameObject[] reveal = null)
    {
        definition = puzzle;
        physicalSlots = slots ?? Array.Empty<ReactionSlot>();
        combinationZone = zone;
        presenter = transformationPresenter;
        selectableTokens = tokens ?? Array.Empty<ReactionComponentToken>();
        pushTokens = pushed ?? Array.Empty<ReactionPushToken>();
        revealOnSolved = reveal ?? Array.Empty<GameObject>();
        isSolved = false;
        SetHeaterOn(false);
        wrongRoleRecorded = false;
        CurrentRecipe = null;
        structureBench = null;
        foreach (GameObject target in revealOnSolved)
        {
            if (target != null)
            {
                target.SetActive(false);
            }
        }
    }

    public void AttachStructureBench(ReactionStructureBench2D bench)
    {
        structureBench = bench;
    }

    private void Start()
    {
        LevelProgressionManager progress =
            progression != null ? progression : LevelProgressionManager.Instance;
        if (definition != null && progress != null &&
            progress.IsLevelCleared(
                definition.levelId))
        {
            SetHeaterOn(false);
            isSolved = true;
            if (definition.TargetRecipe != null)
            {
                CurrentRecipe = definition.TargetRecipe;
                if (definition.mode == ReactionPuzzleMode.PushToCombine)
                    combinationZone?.RestoreSolvedState(CurrentRecipe);
                presenter?.Show(CurrentRecipe, pushTokens, this, definition);
            }

            LockTokens();
            RevealSolvedObjects();
        }
    }

    public bool PlaceToken(
        ReactionComponentToken token, ReactionSlot slot)
    {
        LastPlacementFeedback = string.Empty;
        if (isSolved || CurrentRecipe != null)
        {
            LastPlacementFeedback = "Reset the model before changing its inputs.";
            return false;
        }
        if (definition == null ||
            definition.mode != ReactionPuzzleMode.SlotClassification &&
                definition.mode != ReactionPuzzleMode.PushToCombine ||
            token == null || slot == null ||
            Array.IndexOf(selectableTokens, token) < 0 ||
            Array.IndexOf(physicalSlots, slot) < 0 ||
            definition.FindComponent(token.ComponentId) == null ||
            definition.FindSlot(slot.SlotId) == null)
        {
            return false;
        }

        ReactionSlotDefinition slotDefinition = definition.FindSlot(slot.SlotId);
        if (!slotDefinition.Accepts(token.ComponentId))
        {
            ReactionFeedbackRule rule = definition.FindFeedback(
                slot.SlotId, token.ComponentId);
            LastPlacementFeedback = !string.IsNullOrWhiteSpace(rule?.message)
                ? rule.message
                : "This component does not belong on that side of the reaction.";
            string key = !string.IsNullOrWhiteSpace(rule?.mistakeKey)
                ? rule.mistakeKey
                : definition.levelId + ":" +
                  (slotDefinition.role == ReactionSlotRole.Reactant
                      ? "nonreacting_pair" : "prediction");
            LabmateMistakeTracker tracker = mistakeTracker != null
                ? mistakeTracker : LabmateMistakeTracker.Instance;
            tracker?.RecordMistake(definition.levelId, key);
            return false;
        }

        foreach (ReactionSlot current in physicalSlots)
        {
            if (current != null && current.Occupant == token)
            {
                current.Occupant = null;
            }
        }

        if (slot.Occupant != null && slot.Occupant != token)
        {
            slot.Occupant.ResetToHome();
        }

        slot.Occupant = token;
        token.transform.position = slot.transform.position;
        return true;
    }

    public string GetObjectiveOnEntry()
    {
        if (definition == null) return string.Empty;
        LevelProgressionManager progress = progression != null
            ? progression : LevelProgressionManager.Instance;
        if (isSolved || (progress != null &&
            progress.IsLevelCleared(definition.levelId)))
            return definition.completionObjective;
        return definition.objective;
    }

    public ReactionEvaluationResult Evaluate()
    {
        LevelProgressionManager progress =
            progression != null ? progression : LevelProgressionManager.Instance;
        if (isSolved || (definition != null && progress != null &&
            progress.IsLevelCleared(definition.levelId)))
        {
            isSolved = true;
            return new ReactionEvaluationResult(
                ReactionEvaluationStatus.AlreadySolved,
                "This reaction model is complete. Review the products.");
        }
        if (CurrentRecipe != null)
            return new ReactionEvaluationResult(
                ReactionEvaluationStatus.AlreadyProduced,
                "An ester sample is already on the shelf. Present it or reset the model.");
        if (definition == null)
            return new ReactionEvaluationResult(
                ReactionEvaluationStatus.InvalidSetup, "Reaction definition is missing.");
        if (!definition.TryValidate(out string error))
            return new ReactionEvaluationResult(ReactionEvaluationStatus.InvalidSetup, error);
        if (presenter == null)
            return new ReactionEvaluationResult(ReactionEvaluationStatus.InvalidSetup,
                "The product shelf is missing.");

        string firstInput;
        string secondInput;
        if (definition.mode == ReactionPuzzleMode.PushToCombine)
        {
            if (combinationZone == null)
                return new ReactionEvaluationResult(ReactionEvaluationStatus.InvalidSetup,
                    "The reaction model zone is missing.");
            if (combinationZone.HasWrongRole)
                return RecordWrongRoleMistake();
            if (!combinationZone.HasCompleteDockPair)
                return new ReactionEvaluationResult(ReactionEvaluationStatus.Incomplete,
                    "Push one acid into its dock and one alcohol into its dock.");
            firstInput = combinationZone.PresentComponentIds[0];
            secondInput = combinationZone.PresentComponentIds[1];
        }
        else
        {
            var inputs = new List<string>(2);
            foreach (ReactionSlotDefinition slotDefinition in definition.slots)
            {
                if (slotDefinition.role != ReactionSlotRole.Reactant) continue;
                ReactionSlot slot = FindPhysicalSlot(slotDefinition.slotId);
                if (slot == null) return new ReactionEvaluationResult(
                    ReactionEvaluationStatus.InvalidSetup,
                    $"Slot '{slotDefinition.slotId}' is missing.");
                if (slot.Occupant == null) return new ReactionEvaluationResult(
                    ReactionEvaluationStatus.Incomplete,
                    $"Place a component in {slotDefinition.label}.");
                inputs.Add(slot.Occupant.ComponentId);
            }
            firstInput = inputs[0];
            secondInput = inputs[1];
        }

        if (!definition.TryFindRecipe(firstInput, secondInput,
            out ReactionTransformationDefinition recipe))
            return RecordGeneralMistake("nonreacting_pair",
                "This pair does not form one of the modeled esters. Compare their functional groups.");
        if (definition.mode == ReactionPuzzleMode.PushToCombine &&
            (!combinationZone.IsReactionReady || combinationZone.SelectedRecipe != recipe))
            return new ReactionEvaluationResult(ReactionEvaluationStatus.Incomplete,
                "Set one acid and one alcohol in their docks, then build the model.");

        if (structureBench != null && !structureBench.CanRun(out string assemblyFeedback))
        {
            if (structureBench.Model.HasCompleteAttempt)
            {
                JournalManager failureJournal = journalManager != null
                    ? journalManager : JournalManager.Instance;
                failureJournal?.AddDiscovery("disc_room3_invalid_structure");
                return RecordGeneralMistake("invalid_structure",
                    "The model ran, but these groups do not connect as an ester. " +
                    assemblyFeedback + " Rearrange the groups and try again.");
            }
            return new ReactionEvaluationResult(ReactionEvaluationStatus.Incomplete,
                assemblyFeedback);
        }

        if (definition.mode == ReactionPuzzleMode.PushToCombine &&
            !combinationZone.Activate())
            return new ReactionEvaluationResult(ReactionEvaluationStatus.InvalidSetup,
                "The authored pair could not run.");
        CurrentRecipe = recipe;
        if (definition.mode == ReactionPuzzleMode.PushToCombine && structureBench == null)
            SetHeaterOn(true);
        presenter.Show(recipe, pushTokens, this, definition);
        structureBench?.MarkProduced();
        JournalManager observations = journalManager != null
            ? journalManager : JournalManager.Instance;
        if (observations != null)
        {
            observations.AddDiscovery("disc_room3_esterification_pattern");
        }
        ProductProduced?.Invoke(recipe);
        return new ReactionEvaluationResult(
            ReactionEvaluationStatus.Produced,
            string.IsNullOrWhiteSpace(definition.successMessage)
                ? "The model produced an ester and water. Present the ester to Chemist B."
                : definition.successMessage);
    }

    public ReactionEvaluationResult ToggleHeater()
    {
        if (IsHeaterOn)
        {
            SetHeaterOn(false);
            return new ReactionEvaluationResult(
                ReactionEvaluationStatus.HeaterTurnedOff,
                "Heater off. The ester and water remain on the shelf.");
        }

        return Evaluate();
    }

    public ReactionEvaluationResult RunModel() =>
        structureBench != null ? Evaluate() : ToggleHeater();

    public void ResetAttempt()
    {
        if (isSolved)
        {
            return;
        }

        if (PuzzleSelectionManager.Instance != null)
        {
            PuzzleSelectionManager.Instance.ClearSelection();
        }

        CurrentRecipe = null;
        SetHeaterOn(false);
        wrongRoleRecorded = false;

        foreach (ReactionSlot slot in physicalSlots)
        {
            if (slot != null)
            {
                slot.Occupant = null;
            }
        }

        foreach (ReactionComponentToken token in selectableTokens)
        {
            token?.ResetToHome();
        }

        combinationZone?.ResetZone();
        structureBench?.ResetBench();
        presenter?.ResetPresentation(pushTokens);
        foreach (ReactionPushToken token in pushTokens)
        {
            token?.ResetToHome();
        }

    }

    public EsterCheckResult CheckSample(ProducedEsterSample sample)
    {
        LevelProgressionManager progress = progression != null
            ? progression : LevelProgressionManager.Instance;
        if (definition == null || isSolved ||
            (progress != null && progress.IsLevelCleared(definition.levelId)) ||
            CurrentRecipe == null ||
            sample == null || sample != ProducedSample ||
            sample.Owner != this || !sample.IsActiveSample ||
            sample.ComponentId != CurrentRecipe.productComponentIds[0])
            return EsterCheckResult.Invalid("Present a produced ester sample from this chamber.");

        bool accepted = CurrentRecipe == definition.TargetRecipe;
        EsterCheckResult result = EsterCheckResult.ForRecipe(
            definition, CurrentRecipe, accepted);
        progress?.RecordCheckedEster(CurrentRecipe.journalEntryId, result);
        (journalManager != null ? journalManager : JournalManager.Instance)
            ?.AddDiscovery("disc_room3_checked_sample");
        if (!accepted)
        {
            LabmateMistakeTracker tracker = mistakeTracker != null
                ? mistakeTracker : LabmateMistakeTracker.Instance;
            tracker?.RecordMistake(definition.levelId,
                definition.levelId + ":checked:" + sample.ComponentId);
            return result;
        }

        isSolved = true;
        LockTokens();
        RevealSolvedObjects();
        progress?.CompleteLevel(definition.levelId);
        JournalManager objectives = journalManager != null
            ? journalManager : JournalManager.Instance;
        if (!string.IsNullOrWhiteSpace(definition.completionObjective))
            objectives?.SetObjective(definition.completionObjective);
        Solved?.Invoke();
        return result;
    }

    private ReactionEvaluationResult RecordGeneralMistake(string suffix,
        string message)
    {
        string key = definition.levelId + ":" + suffix;
        LabmateMistakeTracker tracker = mistakeTracker != null
            ? mistakeTracker : LabmateMistakeTracker.Instance;
        tracker?.RecordMistake(definition.levelId, key);
        return new ReactionEvaluationResult(
            ReactionEvaluationStatus.Incorrect, message, key);
    }

    private ReactionEvaluationResult RecordWrongRoleMistake()
    {
        string key = definition.levelId + ":wrong_role";
        if (!wrongRoleRecorded)
        {
            LabmateMistakeTracker tracker = mistakeTracker != null
                ? mistakeTracker : LabmateMistakeTracker.Instance;
            tracker?.RecordMistake(definition.levelId, key);
            wrongRoleRecorded = true;
        }
        return new ReactionEvaluationResult(ReactionEvaluationStatus.Incorrect,
            "One acid model goes on the acid side; one alcohol model goes on the alcohol side.",
            key);
    }

    private void SetHeaterOn(bool on)
    {
        if (IsHeaterOn == on) return;
        IsHeaterOn = on;
        HeaterStateChanged?.Invoke(on);
    }

    private ReactionSlot FindPhysicalSlot(string id)
    {
        foreach (ReactionSlot slot in physicalSlots)
        {
            if (slot != null && string.Equals(
                slot.SlotId, id, StringComparison.Ordinal))
            {
                return slot;
            }
        }

        return null;
    }

    private void LockTokens()
    {
        foreach (ReactionPushToken token in pushTokens)
        {
            token?.SetLocked(true);
        }
    }

    private void RevealSolvedObjects()
    {
        foreach (GameObject target in revealOnSolved)
        {
            if (target != null)
            {
                target.SetActive(true);
            }
        }
    }
}
