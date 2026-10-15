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
    private string secondManualKnot;
    private bool atSecond;
    private bool traveling;
    private int waypoint;
    private readonly Vector3[] route = new Vector3[4];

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
        if (firstBench != null) firstBench.ResultShown += OnFirstResultShown;
        if (secondBench != null) secondBench.ResultShown += OnSecondResultShown;
        // Migrate the original distant placeholder stand in saved scenes.
        if (firstStand != null &&
            Vector2.Distance(firstStand.position, new Vector2(12f, -4f)) < 0.1f)
            firstStand.position = new Vector3(-6.5f, -9f);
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
        if (firstBench != null) firstBench.ResultShown -= OnFirstResultShown;
        if (secondBench != null) secondBench.ResultShown -= OnSecondResultShown;
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle) return;
        if (!atSecond && !traveling && ShouldBeAtSecond() && secondStand != null)
        {
            route[0] = new Vector3(-6.5f, -12.5f);
            route[1] = new Vector3(16f, -12.5f);
            route[2] = new Vector3(20f, -10f);
            route[3] = secondStand.position;
            waypoint = 0;
            traveling = true;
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
                    chemist?.SetDialogueKnot("senior_chemist_d_room5_level2");
                }
            }
        }
        TryBeginSecondBayIntroduction();
    }

    public static bool CanStartSecondBayIntroduction(bool atSecondBay,
        bool activeScene, bool anotherDialogueOpen, bool alreadyPlayed)
    {
        return atSecondBay && activeScene && !anotherDialogueOpen && !alreadyPlayed;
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
                    return "senior_chemist_d_room5_arrival";
                case PurificationOutcome.NoCrystalsAtFilter:
                    stem = "senior_d_room5_aspirin_filter_first"; break;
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

    private void OnFirstResultShown(PurificationOutcome outcome, int repeatCount)
    {
        if (!atSecond)
            chemist?.SetDialogueKnot(DialogueKnotFor(
                PurificationChainStage.AspirinIsolation, outcome, repeatCount));
    }

    private void OnSecondResultShown(PurificationOutcome outcome, int repeatCount)
    {
        secondManualKnot = DialogueKnotFor(
            PurificationChainStage.Extraction, outcome, repeatCount);
        if (atSecond) chemist?.SetDialogueKnot(secondManualKnot);
    }

    private void TryBeginSecondBayIntroduction()
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue == null || chemist == null || DialogueBoxUI.Instance == null) return;
        const string key = "senior_chemist_d_room5_level2_once";
        bool inSecondBay = atSecond && LevelProgressionManager.Instance?.State != null &&
            LevelProgressionManager.Instance.State.currentLevelId == "room5_level2";
        bool activeScene = SceneManager.GetActiveScene().handle == gameObject.scene.handle;
        bool open = dialogue.IsDialogueActive || DialogueBoxUI.Instance.IsOpen;
        if (!CanStartSecondBayIntroduction(inSecondBay, activeScene, open,
            dialogue.HasPlayedAutomaticDialogue(key))) return;
        chemist.SetDialogueKnot("senior_chemist_d_room5_level2");
        if (chemist.BeginConversation(key))
            chemist.SetDialogueKnot(secondManualKnot ?? "senior_chemist_d_room5_level2");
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
        chemist?.SetDialogueKnot("senior_chemist_d_room5_level2");
        return true;
    }
}
