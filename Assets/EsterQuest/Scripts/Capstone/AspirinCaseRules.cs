using System.Collections.Generic;

public enum AspirinEvidenceStation
{
    Structure,
    Reaction,
    Isolation,
    Application
}

public enum AspirinReviewStatus
{
    Incomplete,
    Wrong,
    Accepted
}

public enum AspirinEvidenceChoice
{
    None,
    StructureIsolatedAspirin,
    StructureCrudeAspirin,
    StructureSalicylicAcid,
    StructureMethylSalicylate,
    ReactionAnhydrideCatalystWarm,
    ReactionFischerWater,
    ReactionWrongDonor,
    ReactionMissingConditions,
    IsolationCoolFilterSolid,
    IsolationFilterFirst,
    IsolationFiltrate,
    IsolationAppearanceMeansPure,
    ApplicationResearchCandidate,
    ApplicationSameAsSalicylic,
    ApplicationScentProof,
    ApplicationReadyForPatients
}

public readonly struct AspirinCaseReview
{
    public AspirinReviewStatus Status { get; }
    public AspirinEvidenceStation Station { get; }
    public AspirinEvidenceChoice Choice { get; }

    public AspirinCaseReview(AspirinReviewStatus status, AspirinEvidenceStation station,
        AspirinEvidenceChoice choice)
    {
        Status = status;
        Station = station;
        Choice = choice;
    }
}

public static class AspirinCaseRules
{
    private static readonly AspirinEvidenceStation[] StationOrder =
    {
        AspirinEvidenceStation.Structure,
        AspirinEvidenceStation.Reaction,
        AspirinEvidenceStation.Isolation,
        AspirinEvidenceStation.Application
    };

    public static bool IsChoiceForStation(AspirinEvidenceStation station, AspirinEvidenceChoice choice)
    {
        switch (station)
        {
            case AspirinEvidenceStation.Structure:
                return choice >= AspirinEvidenceChoice.StructureIsolatedAspirin &&
                    choice <= AspirinEvidenceChoice.StructureMethylSalicylate;
            case AspirinEvidenceStation.Reaction:
                return choice >= AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm &&
                    choice <= AspirinEvidenceChoice.ReactionMissingConditions;
            case AspirinEvidenceStation.Isolation:
                return choice >= AspirinEvidenceChoice.IsolationCoolFilterSolid &&
                    choice <= AspirinEvidenceChoice.IsolationAppearanceMeansPure;
            case AspirinEvidenceStation.Application:
                return choice >= AspirinEvidenceChoice.ApplicationResearchCandidate &&
                    choice <= AspirinEvidenceChoice.ApplicationReadyForPatients;
            default:
                return false;
        }
    }

    public static AspirinCaseReview Evaluate(
        IReadOnlyDictionary<AspirinEvidenceStation, AspirinEvidenceChoice> selected)
    {
        foreach (AspirinEvidenceStation station in StationOrder)
        {
            AspirinEvidenceChoice choice;
            if (selected == null || !selected.TryGetValue(station, out choice) ||
                choice == AspirinEvidenceChoice.None)
                return new AspirinCaseReview(AspirinReviewStatus.Incomplete, station,
                    AspirinEvidenceChoice.None);
        }

        foreach (AspirinEvidenceStation station in StationOrder)
        {
            AspirinEvidenceChoice choice = selected[station];
            if (!IsChoiceForStation(station, choice) || choice != CorrectChoice(station))
                return new AspirinCaseReview(AspirinReviewStatus.Wrong, station, choice);
        }

        return new AspirinCaseReview(AspirinReviewStatus.Accepted,
            AspirinEvidenceStation.Application, AspirinEvidenceChoice.ApplicationResearchCandidate);
    }

    private static AspirinEvidenceChoice CorrectChoice(AspirinEvidenceStation station)
    {
        switch (station)
        {
            case AspirinEvidenceStation.Structure:
                return AspirinEvidenceChoice.StructureIsolatedAspirin;
            case AspirinEvidenceStation.Reaction:
                return AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm;
            case AspirinEvidenceStation.Isolation:
                return AspirinEvidenceChoice.IsolationCoolFilterSolid;
            default:
                return AspirinEvidenceChoice.ApplicationResearchCandidate;
        }
    }
}
