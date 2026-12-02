using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class EsterCheckTable : InteractableObject
{
    [SerializeField] private ReactionPuzzleController controller;
    [SerializeField] private Transform snapPoint;
    [SerializeField] private NpcInkInteractable checker;
    [SerializeField] private Room3ChemistBDirector director;

    private ProducedEsterSample submittedSample;
    private readonly HashSet<ProducedEsterSample> checkedSamples =
        new HashSet<ProducedEsterSample>();
    private Vector3 shelfPosition;
    private SpriteRenderer shelfArt;
    private bool dialoguePending;
    private EsterCheckResult lastResult;

    public EsterCheckResult LastResult => lastResult;

    public void Configure(ReactionPuzzleController owner, Transform sampleSnap,
        NpcInkInteractable chemist, Room3ChemistBDirector chemistDirector)
    {
        controller = owner;
        snapPoint = sampleSnap;
        checker = chemist;
        director = chemistDirector;
        promptText = "Press E to present selected reaction product";
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public override void Interact(InteractionUI interactionUI)
    {
        ProducedEsterSample sample = PuzzleSelectionManager.Instance != null
            ? PuzzleSelectionManager.Instance.SelectedObject as ProducedEsterSample
            : null;
        EsterCheckResult result = Submit(sample);
        if (!result.IsValid)
        {
            if (DialogueBoxUI.Instance != null)
                DialogueBoxUI.Instance.ShowPlayerMonologue(result.Message);
            else interactionUI?.ShowMessage(result.Message);
        }
    }

    public EsterCheckResult Submit(ProducedEsterSample sample)
    {
        if (controller == null)
            return EsterCheckResult.Invalid("The checking table is unavailable.");
        if (dialoguePending ||
            (DialogueBoxUI.Instance != null && DialogueBoxUI.Instance.IsOpen) ||
            (InkDialogueController.Instance != null &&
                InkDialogueController.Instance.IsDialogueActive))
            return EsterCheckResult.Invalid("Finish the conversation first.");
        int levelIndex = LevelIndex();
        if (director != null && !director.IsAtTable(levelIndex))
            return EsterCheckResult.Invalid("Wait for Senior Chemist B to reach this table.");
        if (sample == null)
            return EsterCheckResult.Invalid("Select a produced reaction product first.");
        if (checkedSamples.Contains(sample))
            return EsterCheckResult.Invalid("This sample has already been checked. Reset to make another.");

        EsterCheckResult result = sample.Role == ProducedOutputRole.Byproduct
            ? CheckByproduct(sample)
            : controller.CheckSample(sample);
        if (!result.IsValid) return result;
        GameAudioController.PlayCue(result.IsAccepted
            ? GameAudioController.Cue.GentleSuccess : GameAudioController.Cue.GentleIncorrect);
        lastResult = result;
        checkedSamples.Add(sample);
        submittedSample = sample;
        shelfPosition = sample.transform.position;
        shelfArt = sample.Support;
        sample.transform.position = snapPoint != null
            ? snapPoint.position : transform.position;
        if (shelfArt != null && transform.Find("SolidTable/Visual") is Transform support)
            sample.SetSupport(support.GetComponent<SpriteRenderer>());
        PuzzleSelectionManager.Instance?.ClearSelection();

        if (result.IsAccepted && director != null && levelIndex < 2)
            director.QueueAdvance(levelIndex + 1);

        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue != null && dialogue.StartDialogue("Senior Chemist B",
            result.IsByproduct ? "senior_chemist_b_room3_byproduct" :
                "senior_chemist_b_room3_check", null, checker, result))
        {
            dialoguePending = true;
            dialogue.DialogueEnded += OnDialogueEnded;
        }
        else
        {
            Debug.LogWarning("Senior Chemist B's check dialogue could not start.");
            if (result.IsAccepted)
            {
                director?.BeginQueuedTravelNow();
                ShowAcceptedReflection();
            }
            else ReturnRejectedSample();
        }
        return result;
    }

    private EsterCheckResult CheckByproduct(ProducedEsterSample sample)
    {
        ReactionTransformationDefinition recipe = controller.CurrentRecipe;
        string[] products = recipe?.productComponentIds;
        if (sample.Owner != controller || !sample.IsActiveSample ||
            sample.BatchEster == null ||
            sample.BatchEster != controller.ProducedSample ||
            products == null)
            return EsterCheckResult.Invalid(
                "Present a produced reaction product from this chamber.");

        for (int index = 1; index < products.Length; index++)
        {
            if (sample.ComponentId == products[index])
                return EsterCheckResult.ForByproduct(
                    controller.Definition, sample.ComponentId);
        }

        return EsterCheckResult.Invalid(
            "Present a produced reaction product from this chamber.");
    }

    private void OnDialogueEnded()
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue != null) dialogue.DialogueEnded -= OnDialogueEnded;
        dialoguePending = false;
        if (lastResult.IsAccepted) ShowAcceptedReflection();
        else ReturnRejectedSample();
    }

    private void ShowAcceptedReflection()
    {
        string thought = CompletionReflectionFor(controller?.Definition?.levelId);
        if (!string.IsNullOrEmpty(thought))
            DialogueBoxUI.Instance?.ShowPlayerMonologue(thought);
    }

    private static string CompletionReflectionFor(string levelId)
    {
        switch (levelId)
        {
            case "room3_level1":
                return "Oh, the ethyl side is there now. And a little water jar came out too.";
            case "room3_level2":
                return "Moving one carbon from one side to the other keeps the same formula. I can see where the pieces connect differently now.";
            case "room3_level3":
                return "The extra OH stayed on the ring. I hadn't noticed that before.";
            default:
                return string.Empty;
        }
    }

    private void ReturnRejectedSample()
    {
        if (submittedSample != null && submittedSample.IsActiveSample)
        {
            submittedSample.transform.position = shelfPosition;
            submittedSample.SetSupport(shelfArt);
        }
        submittedSample = null;
        shelfArt = null;
    }

    private int LevelIndex()
    {
        string id = controller?.Definition?.levelId;
        if (id == "room3_level2") return 1;
        if (id == "room3_level3") return 2;
        return 0;
    }

    private void OnDestroy()
    {
        if (InkDialogueController.Instance != null)
            InkDialogueController.Instance.DialogueEnded -= OnDialogueEnded;
    }
}
