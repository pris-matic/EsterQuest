using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room5ChemistDDirector2D : MonoBehaviour
{
    [SerializeField] private NpcInkInteractable chemist;
    [SerializeField] private Transform firstStand;
    [SerializeField] private Transform secondStand;
    [SerializeField] private float speed = 7f;
    private PurificationBenchController2D firstBench;
    private PurificationBenchController2D secondBench;
    private PurificationBenchController2D presentingBench;
    private int presentingRunVersion;
    private bool atSecond;
    private bool traveling;
    private int waypoint;
    private readonly Vector3[] route = new Vector3[6];

    public void Configure(NpcInkInteractable npc, Transform first, Transform second)
    {
        chemist = npc;
        firstStand = first;
        secondStand = second;
    }

    private void Start()
    {
        firstBench = firstStand != null
            ? firstStand.GetComponentInParent<PurificationBenchController2D>() : null;
        secondBench = secondStand != null
            ? secondStand.GetComponentInParent<PurificationBenchController2D>() : null;
        // Migrate the original distant placeholder stand in saved scenes.
        if (firstStand != null &&
            Vector2.Distance(firstStand.position, new Vector2(12f, -4f)) < 0.1f)
            firstStand.position = new Vector3(-10.5f, -12f);
        // Saved scenes still serialize the former speed. Apply the requested
        // pacing at runtime so existing placements move at the same ratio.
        speed = Mathf.Max(speed, 7f) * 0.75f;
        atSecond = ShouldBeAtSecond();
        Transform stand = atSecond ? secondStand : firstStand;
        if (stand != null) transform.position = stand.position;
        if (atSecond) chemist?.SetDialogueKnot("senior_chemist_d_room5_level2");
    }

    private void OnDestroy()
    {
        if (InkDialogueController.Instance != null)
            InkDialogueController.Instance.DialogueEnded -= OnPresentationDialogueEnded;
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle) return;
        if (!atSecond && !traveling && ShouldBeAtSecond() && secondStand != null)
        {
            // Pass east of the first table and west of the player and labmate
            // arrival points, then cross the divider through its lower doorway.
            route[0] = firstStand.position + Vector3.right * 2f;
            route[1] = new Vector3(route[0].x, -10f);
            route[2] = new Vector3(22.5f, -10f);
            route[3] = new Vector3(22.5f, -13.2f);
            route[4] = new Vector3(secondStand.position.x + 2f, -13.2f);
            route[5] = secondStand.position;
            waypoint = 0;
            traveling = true;
            // The low aisle clears the Mentor, but a label below D would sit
            // on the south wall during the walk.
            SetNameLabelVisible(false);
        }
        if (traveling &&
            (DialogueBoxUI.Instance == null || !DialogueBoxUI.Instance.IsOpen))
        {
            transform.position = Vector3.MoveTowards(transform.position,
                route[waypoint], speed * Time.deltaTime);
            if (Vector2.Distance(transform.position, route[waypoint]) <= 0.03f)
            {
                waypoint++;
                if (waypoint == route.Length)
                {
                    traveling = false;
                    atSecond = true;
                    SetNameLabelVisible(true);
                    chemist?.SetDialogueKnot("senior_chemist_d_room5_level2");
                }
            }
        }
    }

    private void SetNameLabelVisible(bool visible)
    {
        Transform label = transform.Find("NameLabel");
        if (label != null) label.gameObject.SetActive(visible);
    }

    public static string DialogueKnotFor(PurificationChainStage stage,
        PurificationOutcome outcome, int repeatCount)
    {
        string stem;
        if (stage == PurificationChainStage.AspirinIsolation)
        {
            switch (outcome)
            {
                case PurificationOutcome.AspirinIsolated:
                    return "senior_d_room5_aspirin_success";
                case PurificationOutcome.NoCrystalsAtFilter:
                    stem = "senior_d_room5_aspirin_filter_first"; break;
                case PurificationOutcome.FilterBeforeCooling:
                    stem = "senior_d_room5_aspirin_cool_after_filter"; break;
                case PurificationOutcome.UnseparatedSlurry:
                    stem = "senior_d_room5_aspirin_bypass_slurry"; break;
                case PurificationOutcome.UnseparatedLiquid:
                    stem = "senior_d_room5_aspirin_bypass_liquid"; break;
                case PurificationOutcome.FiltrateCollected:
                    stem = "senior_d_room5_aspirin_filtrate"; break;
                case PurificationOutcome.MixedProductCollected:
                    stem = "senior_d_room5_aspirin_mixed_product"; break;
                default:
                    stem = "senior_d_room5_aspirin_fallback"; break;
            }
        }
        else
        {
            switch (outcome)
            {
                case PurificationOutcome.EsterPurified:
                    return "senior_d_room5_ester_success";
                case PurificationOutcome.EsterWrongLayer:
                    stem = "senior_d_room5_ester_wrong_layer"; break;
                case PurificationOutcome.EsterYieldReduced:
                    stem = "senior_d_room5_ester_yield"; break;
                case PurificationOutcome.EsterYieldAndWaste:
                    stem = "senior_d_room5_ester_yield_and_waste"; break;
                case PurificationOutcome.EsterResidualAcid:
                    stem = "senior_d_room5_ester_acid"; break;
                case PurificationOutcome.EsterWet:
                    stem = "senior_d_room5_ester_wet"; break;
                case PurificationOutcome.EsterUnnecessaryFilter:
                    stem = "senior_d_room5_ester_filter"; break;
                case PurificationOutcome.EsterUnnecessaryDistillation:
                    stem = "senior_d_room5_ester_distillation"; break;
                case PurificationOutcome.EsterOverprocessed:
                    stem = "senior_d_room5_ester_overprocessed"; break;
                case PurificationOutcome.ThreeFractionsRouted:
                    return "senior_chemist_d_room5_level2";
                case PurificationOutcome.StrongBaseFirst:
                    stem = "senior_d_room5_extraction_strong_first"; break;
                case PurificationOutcome.WeakBaseTwice:
                    stem = "senior_d_room5_extraction_weak_twice"; break;
                case PurificationOutcome.WrongFractionLabels:
                    stem = "senior_d_room5_extraction_wrong_jars"; break;
                case PurificationOutcome.FilterRetainsNothing:
                    stem = "senior_d_room5_extraction_filter"; break;
                case PurificationOutcome.DistillationLeavesMixedResidue:
                    stem = "senior_d_room5_extraction_distillation"; break;
                default:
                    stem = "senior_d_room5_extraction_fallback"; break;
            }
        }
        return repeatCount >= 2 ? stem + "_repeat" : stem;
    }

    public bool TryPresent(PurificationBenchController2D bench, PurificationResultSample sample)
    {
        if (firstBench == null && firstStand != null)
            firstBench = firstStand.GetComponentInParent<PurificationBenchController2D>();
        if (secondBench == null && secondStand != null)
            secondBench = secondStand.GetComponentInParent<PurificationBenchController2D>();
        if (bench == null || sample == null || !sample.IsCurrent ||
            sample.Bench != bench || chemist == null ||
            (bench == firstBench && atSecond) || (bench == secondBench && !atSecond) ||
            (bench != firstBench && bench != secondBench) || traveling ||
            Vector2.Distance(transform.position, bench == firstBench
                ? firstStand.position : secondStand.position) > 3f)
            return false;
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue == null || dialogue.IsDialogueActive ||
            !bench.BeginPresentation(sample.RunVersion)) return false;
        presentingBench = bench;
        presentingRunVersion = sample.RunVersion;
        chemist.SetDialogueKnot(DialogueKnotFor(bench == firstBench
                ? PurificationChainStage.AspirinIsolation : PurificationChainStage.Extraction,
            sample.Result.Outcome, bench.RepeatedOutcomeCount));
        dialogue.DialogueEnded += OnPresentationDialogueEnded;
        if (chemist.BeginConversation()) return true;
        dialogue.DialogueEnded -= OnPresentationDialogueEnded;
        bench.CancelPresentation(sample.RunVersion);
        presentingBench = null;
        RestoreManualKnot();
        return false;
    }

    private void OnPresentationDialogueEnded()
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue != null) dialogue.DialogueEnded -= OnPresentationDialogueEnded;
        PurificationBenchController2D bench = presentingBench;
        presentingBench = null;
        if (dialogue == null || !dialogue.LastDialogueCompletedNaturally)
        {
            bench?.CancelPresentation(presentingRunVersion);
            RestoreManualKnot();
            return;
        }
        if (bench != null && bench.FinishPresentation(presentingRunVersion) &&
            bench.LastResult != null && !bench.LastResult.Success)
            LabmateMistakeTracker.Instance?.RecordMistake(
                bench == firstBench ? "room5_level1" : "room5_level2",
                "room5:" + bench.LastResult.Outcome);
        RestoreManualKnot();
    }

    private void RestoreManualKnot()
    {
        chemist?.SetDialogueKnot(atSecond
            ? "senior_chemist_d_room5_level2" : "senior_chemist_d_room5_arrival");
    }

    private static bool ShouldBeAtSecond()
    {
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        return progress != null && progress.State != null &&
            (progress.IsLevelCleared("room5_level1") ||
             progress.State.currentLevelId == "room5_level2");
    }

    public bool CatchUpToSecondBay()
    {
        if (secondStand == null || !ShouldBeAtSecond()) return false;
        transform.position = secondStand.position;
        traveling = false;
        atSecond = true;
        waypoint = route.Length;
        SetNameLabelVisible(true);
        chemist?.SetDialogueKnot("senior_chemist_d_room5_level2");
        return true;
    }
}
