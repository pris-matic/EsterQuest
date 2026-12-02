using System;
using UnityEngine;

public enum ReactionSetupTaskMode { AspirinSynthesis = 0, GuidedEsterSynthesis = 1, ConditionAudit = GuidedEsterSynthesis }
// Legacy serialized type retained so old scene data and tests load safely.
public enum ReactionSetupSite { None, CarboxylOH, PhenolicOH }

[CreateAssetMenu(menuName = "EsterQuest/Reaction Setup/Station Definition")]
public sealed class ReactionSetupDefinition : ScriptableObject
{
    public string levelId;
    public ReactionSetupTaskMode taskMode;
    [TextArea] public string objective;
    [TextArea] public string completionObjective;
    public string targetStartingMaterialId;
    public string targetSecondReactantId;
    public string targetAcetylDonorId { get => targetSecondReactantId; set => targetSecondReactantId = value; }
    public string targetCatalystId;
    public string[] acceptedCatalystIds;
    // Bottles the player can try. Water is a runnable decoy, not an acid catalyst.
    public string[] catalystSourceIds;
    public string[] startingMaterialOptions;
    public string[] secondReactantOptions;
    public string[] acetylDonorOptions { get => secondReactantOptions; set => secondReactantOptions = value; }
    public string initialStartingMaterialId;
    public bool startingMaterialLocked;
    public string initialSecondReactantId;
    public bool initialBathPlaced;
    public bool initialVesselPrepared;
    // Short gameplay animation, not a laboratory procedure.
    public float runDurationSeconds = 6f;
}

[Serializable]
public struct ReactionSetupConfiguration
{
    public string startingMaterialId;
    public string secondReactantId;
    public string acetylDonorId { get => secondReactantId; set => secondReactantId = value; }
    public string catalystId;
    public bool bathPlaced;
    public bool vesselPrepared;
    public bool heaterDocked;
    public ReactionSetupSite markedSite;
}
