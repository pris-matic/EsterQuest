using TMPro;
using UnityEngine;

public sealed class AspirinTrialCarryVisual2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private Transform player;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private TMP_Text label;
    private PlayerSpriteAnimator2D carryAnimator;
    private bool carryRequested;

    public string VisibleItem { get; private set; } = string.Empty;

    public void Configure(AspirinTrialController2D controller, Transform playerTransform,
        SpriteRenderer visual, TMP_Text worldLabel)
    {
        owner = controller; player = playerTransform;
        art = visual; label = worldLabel;
        Refresh();
    }

    private void LateUpdate()
    {
        if (player == null && Application.isPlaying)
            player = FindAnyObjectByType<PlayerController>()?.transform;
        if (player != null)
            transform.position = player.position + new Vector3(0.6f, 1.15f, 0f);
        Refresh();
    }

    private void OnEnable() { Refresh(); }
    private void OnDisable()
    {
        ReleaseCarryPose();
        if (art != null) art.enabled = false;
        if (label != null) label.enabled = false;
    }
    private void OnDestroy() { ReleaseCarryPose(); }

    private void ReleaseCarryPose()
    {
        if (carryAnimator != null && carryRequested)
            carryAnimator.SetCarryPose(this, false);
        carryRequested = false;
        carryAnimator = null;
    }

    public void Refresh()
    {
        AspirinTrialState s = owner?.State;
        VisibleItem = s == null ? string.Empty :
            s.HeldStarterCandidate != AspirinTrialStarter.None
                ? CandidateLabel(s.HeldStarterCandidate) :
            s.HeldPolishedSample != null
                ? s.HeldPolishedSample.Outcome == AspirinTrialPolishOutcome.NoCrystals
                    ? "EMPTY COLLECTOR" :
                    s.HeldPolishedSample.IsDry ? "DRY SAMPLE" : "WET SAMPLE" :
            s.IsWorkupCarried ?
                s.WorkupStage == AspirinTrialWorkupStage.Dissolved ||
                s.WorkupStage == AspirinTrialWorkupStage.RemovedEarly
                    ? "WARM SOLUTION" :
                s.WorkupStage == AspirinTrialWorkupStage.Cooled
                    ? "COOLED VESSEL" :
                s.WorkupStage == AspirinTrialWorkupStage.WashedWet
                    ? "FINAL-WASHED SOLID" :
                s.WorkupStage == AspirinTrialWorkupStage.Rinsed
                    ? "RINSED SOLID" : "CRUDE SOLID" :
            s.HeldResult != null ? s.HeldResult.HasRetainedCrystals
                ? "CRUDE SOLID" : "DIAGNOSTIC JAR" :
            s.HeldReaction != null ? s.HeldReaction.ContainsAspirin
                ? "CRUDE VIAL" : "TRIAL VIAL" :
            s.HeldPreparedCharge != null ? "PREPARED FLASK" :
            s.HeldStarterCarrier != null ? "STARTER" : string.Empty;
        bool visible = VisibleItem.Length != 0 && isActiveAndEnabled;
        PlayerSpriteAnimator2D currentAnimator = player != null
            ? player.GetComponent<PlayerSpriteAnimator2D>() : null;
        if (carryAnimator != currentAnimator)
        {
            ReleaseCarryPose();
            carryAnimator = currentAnimator;
        }
        bool poseVisible = visible;
        if (carryAnimator != null && carryRequested != poseVisible)
        {
            carryAnimator.SetCarryPose(this, poseVisible);
            carryRequested = poseVisible;
        }
        if (art != null)
        {
            art.enabled = visible;
            art.color = s?.HeldReaction != null ? new Color(0.92f, 0.66f, 0.42f) :
                s?.HeldResult != null ? new Color(0.56f, 0.84f, 0.77f) :
                s?.IsWorkupCarried == true ? new Color(0.79f, 0.62f, 0.85f) :
                s?.HeldPolishedSample != null ? new Color(0.94f, 0.88f, 0.61f) :
                new Color(0.55f, 0.74f, 0.88f);
        }
        if (label != null)
        {
            label.enabled = visible;
            if (label.text != VisibleItem) label.text = VisibleItem;
        }
    }

    private static string CandidateLabel(AspirinTrialStarter starter)
    {
        switch (starter)
        {
            case AspirinTrialStarter.SalicylicAcid: return "SALICYLIC ACID";
            case AspirinTrialStarter.BenzoicAcid: return "BENZOIC ACID";
            case AspirinTrialStarter.MethylSalicylate: return "METHYL SALICYLATE";
            case AspirinTrialStarter.Phenol: return "PHENOL";
            default: return string.Empty;
        }
    }
}
