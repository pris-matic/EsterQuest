using TMPro;
using UnityEngine;

// One specimen is followed from the incoming crude jar to the filter output.
// The changing material is an observation; only Mentor judges its quality.
public sealed class AspirinTrialWorkupVisual2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private SpriteRenderer specimen;
    [SerializeField] private SpriteRenderer visibleGrains;
    [SerializeField] private SpriteRenderer reformedCrystals;
    [SerializeField] private SpriteRenderer filledWashBottle;
    [SerializeField] private TMP_Text phaseLabel;
    [SerializeField] private Vector2 feedPosition;
    [SerializeField] private Vector2 warmPosition;
    [SerializeField] private Vector2 coolingPosition;
    [SerializeField] private Vector2 filterPosition;
    private string lastCue = string.Empty;

    public string CurrentCue => lastCue;

    public void Configure(AspirinTrialController2D controller,
        SpriteRenderer sampleArt, SpriteRenderer grainsArt,
        SpriteRenderer crystalsArt, SpriteRenderer bottleArt,
        TMP_Text status, Vector2 feed, Vector2 warm,
        Vector2 cooling, Vector2 filter)
    {
        owner = controller;
        specimen = sampleArt;
        visibleGrains = grainsArt;
        reformedCrystals = crystalsArt;
        filledWashBottle = bottleArt;
        phaseLabel = status;
        feedPosition = feed;
        warmPosition = warm;
        coolingPosition = cooling;
        filterPosition = filter;
        Refresh();
    }

    private void Update() { Refresh(); }

    public void Refresh()
    {
        if (owner == null) return;
        AspirinTrialState state = owner.State;
        bool loaded = state.FedPolishingJar != null &&
            ReferenceEquals(state.FedPolishingJar, state.CurrentJar);
        AspirinTrialWorkupStage stage = state.WorkupStage;
        bool finished = stage == AspirinTrialWorkupStage.Dry;
        bool filtered = stage == AspirinTrialWorkupStage.Filtered ||
            stage == AspirinTrialWorkupStage.WashedWet;
        bool cooling = stage == AspirinTrialWorkupStage.Cooling ||
            stage == AspirinTrialWorkupStage.Cooled ||
            stage == AspirinTrialWorkupStage.RemovedEarly;
        bool dissolved = stage == AspirinTrialWorkupStage.Dissolved;
        bool firstClearSolutionReached = state.EthanolPortions >= 2;
        bool hasSolid = state.CurrentPolishedSample == null ||
            state.CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals;

        if (specimen != null)
        {
            specimen.enabled = loaded && !finished;
            specimen.transform.position = filtered ? filterPosition :
                cooling ? coolingPosition : dissolved ? warmPosition : feedPosition;
            specimen.color = filtered ? hasSolid
                    ? new Color(0.58f, 0.79f, 0.73f)
                    : new Color(0.64f, 0.69f, 0.71f) :
                cooling && !firstClearSolutionReached
                    ? new Color(0.87f, 0.75f, 0.54f) :
                cooling ? stage == AspirinTrialWorkupStage.Cooled
                    ? new Color(0.68f, 0.81f, 0.91f)
                    : new Color(0.52f, 0.76f, 0.91f) :
                dissolved && state.EthanolPortions >= 2
                    ? new Color(0.65f, 0.84f, 0.87f, 0.8f)
                    : new Color(0.88f, 0.78f, 0.56f);
        }
        if (visibleGrains != null)
        {
            visibleGrains.enabled = loaded && !finished &&
                (stage == AspirinTrialWorkupStage.FirstPass ||
                 !firstClearSolutionReached &&
                 (dissolved || cooling || filtered && hasSolid));
            visibleGrains.transform.position = specimen != null
                ? specimen.transform.position + Vector3.up * 0.1f : feedPosition;
        }
        if (reformedCrystals != null)
        {
            reformedCrystals.enabled = loaded && !finished && hasSolid &&
                firstClearSolutionReached && state.CrystalsVisible;
            reformedCrystals.transform.position = specimen != null
                ? specimen.transform.position + Vector3.up * 0.13f : filterPosition;
        }
        if (filledWashBottle != null)
        {
            filledWashBottle.enabled = loaded && state.HasFilledWashBottle;
            filledWashBottle.color = state.SelectedRinseWater == AspirinTrialRinse.Hot
                ? new Color(0.94f, 0.48f, 0.29f)
                : new Color(0.3f, 0.72f, 0.94f);
        }

        string cue = !loaded ? "AWAIT CURRENT CRUDE JAR" :
            finished ? "DRY OUTPUT AT SHELF" :
            filtered ? !hasSolid ? "FILTER OUTLET: NO RETAINED CRYSTALS" :
                !firstClearSolutionReached
                    ? "UNDISSOLVED GRAINS RETAINED ON FILTER" :
                stage == AspirinTrialWorkupStage.WashedWet
                    ? "WET WASHED CRYSTALS ON FILTER" :
                state.HasFilledWashBottle
                    ? "WET CRYSTALS · FILLED WASH BOTTLE READY" :
                    "WET CRYSTALS ON FILTER" :
            stage == AspirinTrialWorkupStage.Cooled ?
                firstClearSolutionReached
                    ? "CRYSTALS RE-FORMED IN COOLING TRAY"
                    : "UNDISSOLVED GRAINS REMAIN AFTER COOLING" :
            stage == AspirinTrialWorkupStage.Cooling ?
                !firstClearSolutionReached
                    ? "UNDISSOLVED GRAINS IN COOLING TRAY" :
                state.WorkupCoolingFraction < 0.55f
                    ? "WATER ADDED · COOLING TOWARD ROOM TEMPERATURE"
                    : "ICE TRAY · WATCH FOR CRYSTALS" :
            stage == AspirinTrialWorkupStage.RemovedEarly ?
                firstClearSolutionReached
                    ? "CLEAR SOLUTION · RETURN TO COOLING OR FILTER"
                    : "UNDISSOLVED GRAINS · RETURN OR FILTER" :
            dissolved ? state.EthanolPortions < 2
                    ? "VISIBLE GRAINS REMAIN IN WARM SOLVENT"
                    : state.EthanolPortions == 2
                        ? "FIRST CLEAR SOLUTION · MOVE TO COOLING"
                        : "CLEAR SOLUTION · EXTRA SOLVENT ADDED" :
            "CRUDE SOLID · WARM ETHANOL NEXT";
        if (cue == lastCue) return;
        lastCue = cue;
        if (phaseLabel != null) phaseLabel.text = cue;
    }
}
